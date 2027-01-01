"""Forward propagation of a geocentric hyperbola and the six-second cabin environment.
Positions are km. The B-plane roll, camera attitude and 2099 weather are choices
for the picture. The solution is not a targeting reconstruction of a real launch.
"""
import sys,os,math,json,hashlib,zlib,time
from pathlib import Path
import numpy as np
import cv2 as cv
import moderngl as gl
from scipy.integrate import solve_ivp
from scipy.spatial.transform import Rotation
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE.parent/'signal'),str(HERE.parent)]
from route import tables
from cooling import Pacing
from instruments import P
from PIL import Image
cv.setNumThreads(2)
R=6371.0;GM=398600.4418
FOVTAN=.317
def unit(v):return v/np.linalg.norm(v)
def arc():
    source=np.load(P/'nav'/'transfer.npz')['launch'][0]
    earth=tables(P/'nav'/'h2099')[399]
    t0=source[0]
    pole=np.array([0.,0.,1.])
    out=source[4:]-earth(t0,1)/86400.
    inf=np.linalg.norm(out)
    check=json.loads((P/'nav'/'assist2099.json').read_text('utf8'))
    assert abs(inf-check['earth_v_infinity_kms'])<1e-6
    A=unit(out);B=unit(np.cross(pole,A));C=np.cross(A,B)
    beta=np.radians(32.41)
    side=B*np.cos(beta)+C*np.sin(beta)
    q=R+207.
    e=1+q*inf**2/GM
    nu=math.acos(-1/e)
    # At r -> infinity cos(nu) P + sin(nu) Q points along A.
    rp=q*(math.cos(nu)*A+math.sin(nu)*side)
    vp=math.sqrt(inf**2+2*GM/q)*(math.sin(nu)*A-math.cos(nu)*side)
    def rhs(_,state):
        p=state[:3]
        return np.r_[state[3:],-GM*p/np.linalg.norm(p)**3]
    def mark(_,v):return np.linalg.norm(v[:3])-R-20645.
    mark.terminal=True
    shoot=solve_ivp(rhs,(0.,6000.),np.r_[rp,vp],events=mark,method='DOP853',rtol=1.e-12,atol=2.e-11)
    assert shoot.success and shoot.t_events[0].size
    t=float(shoot.t_events[0][0])
    instants=t+(np.arange(144)+.5)/24
    points=solve_ivp(rhs,(t,t+6),shoot.y[:,-1],t_eval=instants,method='DOP853',rtol=1.e-12,atol=1.e-11)
    assert points.success
    w=points.y.T;radius=np.linalg.norm(w[:,:3],axis=1);c3=np.sum(w[:,3:]**2,axis=1)-2*GM/radius
    h=np.cross(w[:,:3],w[:,3:]);err=float(np.max(abs(c3-inf*inf)))
    assert err<.0000001 and np.max(np.linalg.norm(h-h[0],axis=1))<1.e-6
    observation=unit(w[72,:3]);x=unit(np.cross(pole,observation))
    axes=np.stack((x,-observation,np.cross(observation,x)),1)
    # Local axes: +X right, +Y outboard, +Z up. The tracking platform
    # remains nearly inertial with small steady body rates.
    result=[]
    for k,z in enumerate(instants):
        d=t0+z/86400.
        sun=unit(-earth(d))
        gmst=math.radians((280.46061837+360.98564736629*(d-69.184/86400))%360)
        terrestrial=Rotation.from_rotvec(-gmst*pole).as_matrix()
        T=k/24.-3.
        pose=axes@Rotation.from_euler('xyz',[.105-.132*T,8.034+.241*T,-.326+.144*T],degrees=True).as_matrix()
        assert abs(np.linalg.det(pose)-1.)<1.e-8
        result.append(dict(frame=k,t=float(z),vessel=terrestrial@w[k,:3],velocity_inertial=w[k,3:],sun=terrestrial@sun,basis=terrestrial@pose))
    return result,dict(unit='km, s',angle_B_deg=math.degrees(beta),epoch_tdb_days=float(t0),periapsis_km=q,
          outgoing_vinf=out.tolist(),radius_km=R,gm_km3_s2=GM,rng=[radius[0]-R,radius[-1]-R],
          angular_radius_deg=list(np.rad2deg(np.arcsin(R/radius[[0,-1]]))),c3_km2_s2=inf**2,max_c3_error=err,
          projection_half_tangent=FOVTAN,clock='1/24 s',assumptions='Spherical Earth, mean sidereal rotation, fixed pole, design B-plane, single scattering and procedural weather detail.')
def globe(ctx):
    data=Path(os.environ['SOL_MAPS'])/'Earth.orb'
    c=np.memmap(data,'u1','r',offset=32,shape=(2,2700,5400,4))
    with data.open('rb') as f:head=f.read(32)
    assert head[:8]==b'SOLORB03' and zlib.crc32(c[1])==int.from_bytes(head[-4:],'little')
    clouds=HERE.parents[3]/'Assets/Solar/Resources/SolAstroClouds.jpg'
    cloud=cv.imread(str(clouds),cv.IMREAD_GRAYSCALE)
    assert cloud.shape==(1024,2048)
    rng=np.random.default_rng(4563)
    n=rng.integers(0,256,(1024,1024),dtype=np.uint8)
    data=[(c[1],4),(cloud,1),(np.stack((n,np.roll(n,(37,97),axis=(0,1))),-1),2)]
    textures=[]
    for j,(im,channels) in enumerate(data):
        tex=ctx.texture((im.shape[1],im.shape[0]),channels,im.tobytes(),alignment=1)
        tex.build_mipmaps()
        tex.filter=gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR;tex.repeat_x=True;tex.repeat_y=(j==2)
        tex.anisotropy=2;tex.use(location=j)
        textures.append(tex)
    return textures,dict(earth_sha256=hashlib.sha256(c[1].tobytes()).hexdigest(),cirrus_sha256=hashlib.sha256(clouds.read_bytes()).hexdigest())
def draw(n,one=False,tag='earth'):
    steps,model=arc()
    ctx=gl.create_standalone_context(require=430)
    print('EARTH',ctx.info['GL_RENDERER'],model,flush=True)
    maps,source=globe(ctx);model.update(source)
    vert='''#version 430
    out vec2 plane;
    void main(){
        vec2 p=vec2(gl_VertexID==2?3.:-1.,gl_VertexID==1?3.:-1.);
        gl_Position=vec4(p,0.,1.);plane=p;
    }'''
    prog=ctx.program(vertex_shader=vert,fragment_shader=(HERE/'planet.frag').read_text('utf8'))
    for j,ident in enumerate(('earth','cloud','noiseRG')):prog[ident].value=j
    geom=ctx.vertex_array(prog,[])
    dst=ctx.simple_framebuffer((n,n),components=3,dtype='f1')
    dst.use();prog['unitPlane'].value=FOVTAN
    target=P/'stores'/tag
    target.mkdir(exist_ok=True,parents=True)
    t0=time.monotonic();thermal=Pacing(0 if one else n)
    for cmd in steps:
        i=cmd['frame']
        if one and i!=72:continue
        thermal.gate(start=False)
        for k in ('vessel','sun'):prog[k].value=tuple(cmd[k])
        prog['basis'].write(cmd['basis'].T.astype('f4').tobytes())
        geom.render(vertices=3)
        rgb=np.frombuffer(dst.read(alignment=1,components=3),np.uint8).reshape(n,n,3)
        result=rgb[::-1,:,::-1].copy()
        if one or i in (0,72,143):
            im=np.uint8(np.clip(result.astype('f')*1.473,0.,255.))
            cv.imwrite(str(P/'tests'/f'{tag}{i}.jpg'),cv.resize(im,(820,820),interpolation=cv.INTER_AREA),[1,97])
        out=target/f'map-{i+1:04d}.png'
        assert cv.imwrite(str(out),result,[cv.IMWRITE_PNG_COMPRESSION,1])
        if i%16==0:print('EARTH SKY',i,round(time.monotonic()-t0,2),thermal.latest,flush=True)
        if not one:time.sleep(.122)
    model.update(size=n,poses=steps,pacing=thermal.report())
    (target/'timeline.json').write_text(json.dumps(model,indent=1,default=lambda x:x.tolist()),'utf8')
    print('Ended',round(time.monotonic()-t0,2),flush=True)
if __name__=='__main__':
    draw(int(sys.argv[1]),sys.argv[2]=='test',sys.argv[3])
