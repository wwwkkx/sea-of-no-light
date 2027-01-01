"""Sun and bounce at the Arrokoth encounter, in the coordinates of the DSK.
A static light solve is sufficient for the 0.86 s represented by this shot.
Only the camera and ship move appreciably during the shutter intervals.
"""
from pathlib import Path
import sys,struct,json,shutil,argparse,math
import numpy as np
from scipy.spatial.transform import Rotation
sys.path.insert(0,str(Path(__file__).resolve().parent))
from granular import unit,EmbreeScene,TriangleMesh
from lightfield import hammersley

def camera(direction,up=(0,1,0)):
    z=unit(np.asarray(direction,dtype=np.float64))
    x=unit(np.cross(up,z))
    return np.stack((x,np.cross(z,x),z),axis=1)
def axes(angles):
    x,y,z=angles
    return camera([-13.9,24.,29.2])@Rotation.from_euler('zxy',[z,x,y],degrees=True).as_matrix()
def encounter():
    import re
    text=(Path(__file__).resolve().parents[3]/'Assets/Solar/Deep/AssistData.cs').read_text('utf-8-sig')
    def sky(name):
        data=re.search(name+r' = new D3\(([^)]+)\)',text)[1]
        x,y,z=map(float,data.split(','))
        return np.array((x,z,y))
    vel=sky('DebrisSpeed')
    sun=camera(vel,[0,.917482,-.397777]).T@(-unit(sky('Ice')))
    return sun,np.linalg.norm(vel)
def rock(folder):
    with (folder/'relief-0.bin').open('rb') as f:
        magic,key,n,m=struct.unpack('<8siii',f.read(20))
        assert magic==b'SOLSOIL1' and key==0
        v=np.fromfile(f,'<f4',n*9).reshape((n,9))
        t=np.fromfile(f,'<i4',m*3).reshape((m,3))
    mesh=EmbreeScene()
    handle=TriangleMesh(mesh,np.ascontiguousarray(v[:,:3][t]))
    return v,t,mesh,handle

def preview(folder,sample,u=.5,width=448,num=4):
    from PIL import Image,ImageDraw
    v,t,mesh,handle=rock(folder)
    sun,speed=encounter()
    L=np.array((-13.9,24,15.07+speed*(1.48-.86*u)))
    height=width*9//16
    canvas=Image.new('RGB',(num*width,math.ceil(len(sample)/num)*(height+20)))
    S=np.tan(np.deg2rad(35.7*.5))
    q,p=np.mgrid[:height,:width]
    rays=unit(np.stack((S*((p+.5)*2-width)/height,S*(1-(q+.5)*2/height),np.ones_like(p)),2).reshape(-1,3))
    rays=rays@camera(L).T
    for j,ang in enumerate(sample):
        B=axes(ang)
        z=(B.T@sun).astype('f')
        C=(-L@B/19.48636).astype('f')
        out=mesh.run(np.broadcast_to(C,rays.shape).copy(),np.ascontiguousarray(rays@B,dtype='f'),output=1)
        ok=out['primID']>=0
        tri=t[out['primID'][ok]]
        bary=np.stack([1.-out['u'][ok]-out['v'][ok],out['u'][ok],out['v'][ok]],axis=-1)
        f=(v[tri]*bary[:,:,None]).sum(1)
        n=unit(f[:,3:6])
        hit=(mesh.run(np.ascontiguousarray(f[:,:3]+.00012*n),np.broadcast_to(z,n.shape).copy())<0)
        light=np.maximum(0,n@z)*hit
        lum=(.005+.013*(1-f[:,8])+.48*light)*f[:,6]
        pixels=np.zeros((rays.shape[0],3),dtype='u1')
        pixels[ok]=np.minimum(255,(lum[:,None]*[1.46,.81,.52])**.4545*234)
        x=(j%num)*width;y=(j//num)*(height+20)
        canvas.paste(Image.fromarray(pixels.reshape(height,width,3)),(x,y))
        neck=int(np.sum((f[:,7]>.49)&hit))
        ImageDraw.Draw(canvas).text((x,y+height),str(ang)+'   '+str(neck))
    return canvas

# The solve uses red channel diffuse reflectance as the scalar transport
# coefficient. A second, redder lobe is thus favoured over an empty cavity.
# Store the diffuse return separately from the renderer's shadow map.
def solve(folder,dest,angles=(46,9,16),samples=176,bounces=3):
    from take import sha
    v,t,mesh,handle=rock(folder)
    sun,speed=encounter()
    d=np.asarray(axes(angles).T@sun,dtype='f')
    z=np.ascontiguousarray(v[:,3:6])
    p=np.ascontiguousarray(v[:,:3]+z*.000093)
    a=np.clip((.214+.033*v[:,7])*v[:,6],.069,.608)
    lit=np.maximum(0,z@d)*(mesh.run(p,np.broadcast_to(d,p.shape).copy())<0)
    import scipy.sparse as sparse
    # Store only non-zero form factors. The remaining rays escape to space.
    # Vertex indices are sorted inside each bin, so the same pattern can be
    # iterated without retracing diffuse paths.
    blocks=[]
    pattern=hammersley(samples)
    chunk=2048
    for j in range(0,len(v),chunk):
        sl=slice(j,j+chunk)
        normal=z[sl]
        xx=np.zeros_like(normal);xx[:,1]=1
        xx[np.abs(normal[:,1])>.84]=[1,0,0]
        x=unit(np.cross(xx,normal))
        y=np.cross(normal,x)
        turn=(np.arange(len(x),dtype='f')[:,None]+j)*.79812911
        c,s=np.cos(turn),np.sin(turn)
        basis=np.stack([x*c+y*s,y*c-x*s,normal],axis=1)
        out=mesh.run(np.repeat(p[sl],samples,axis=0),
            np.ascontiguousarray((pattern[None]@basis).reshape(-1,3)),output=1)
        mask=out['primID']>=0
        rows=np.flatnonzero(mask)//samples
        tri=t[out['primID'][mask]]
        u,w=out['u'][mask],out['v'][mask]
        data=np.stack([1.-u-w,u,w],axis=-1).clip(0.,1.)
        factor=sparse.csr_matrix((data.ravel()/samples,(np.repeat(rows,3),tri.ravel())),
                        shape=(len(x),len(v)),dtype=np.float32)
        blocks.append(factor)
    F=sparse.vstack(blocks,format='csr')
    assert F.sum(axis=1).max()<=1.0001
    rv=lit
    total=np.zeros_like(rv)
    passes=[]
    for i in range(bounces):
        rv=F@(a*rv)
        total+=rv
        passes.append([float(np.max(rv)),float(rv.mean())])
    assert np.isfinite(total).all() and total.max()<.75
    # Binary32 holds every integer through 2**24. Decode on the vertex
    # shader, before perspective interpolation. Retain the original AO.
    ao=np.rint(2047*v[:,8]).clip(0,2047).astype(np.int32)
    returned=np.rint(np.sqrt(total)*4095.).clip(0,4095).astype(np.int32)
    v[:,8]=2+ao*4096+returned
    dest.mkdir(exist_ok=True,parents=True)
    filename=dest/'relief-0.bin'
    with filename.open('xb') as f:
        f.write(struct.pack('<8siii',b'SOLSOIL1',0,len(v),len(t)))
        v.astype('<f').tofile(f)
        t.astype('<i').tofile(f)
    for k in [2,4,5,6]:
        name='relief-%d.bin'%k
        if not (dest/name).exists():shutil.copyfile(folder/name,dest/name)
        assert sha(dest/name)==sha(folder/name)
    record=dict(incident=d.tolist(),orientation=angles,transportRays=len(v)*(samples+1),
        factors=F.nnz,passes=passes,maximum=float(np.max(total)),sha256=sha(filename))
    (dest/'bounce.json').write_text(json.dumps(record,indent=2),encoding='utf8')
    print(json.dumps(record),flush=True)

if __name__=='__main__':
    a=argparse.ArgumentParser()
    a.add_argument('folder',type=Path)
    a.add_argument('dest',type=Path)
    a.add_argument('--samples',type=int,default=176)
    o=a.parse_args()
    solve(o.folder,o.dest,samples=o.samples)
