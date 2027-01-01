"""Derive film-only small body geometry from the packed mission shape models.
Coordinates on Arrokoth use kilometres and x,z,y DSK axes. Nothing here
overwrites a surveyed vertex in the source archive. Unresolved relief,
the shallow neck bridge and all broken fragments are modelled inferences.
"""
from pathlib import Path
import numpy as np, sys, struct, json, math, argparse
from scipy.spatial.transform import Rotation
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
def read(i):
    with Path("Assets/Solar/Resources/SolRocks.bytes").open('rb') as f:
        assert f.read(8)==b'SOLROCK3'
        for j in range(5):
            nv,nt,r=struct.unpack('<iif',f.read(12))
            if i==j:
                p=np.frombuffer(f.read(6*nv),'<i2').reshape(nv,3).astype('f')*(r/32760)
                t=np.frombuffer(f.read(6*nt),'<u2').reshape(nt,3).astype('i')
                return p,t,r
            f.seek((nv+nt)*6,1)
def unit(a):
    return a/np.maximum(1e-13,np.linalg.norm(a,axis=-1,keepdims=True))
def norm(p,t):
    n=np.zeros_like(p)
    cr=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]])
    for j in range(3):
        np.add.at(n,t[:,j],cr)
    return unit(n)

sys.path.insert(0,str(Path(__file__).resolve().parent))
import trimesh
from lightfield import hammersley
from take import sha
def fade(a,b,x):
    y=np.clip((x-a)/(b-a),0.,1.)
    return y*y*(3.-2*y)

COLLAR_STEPS,COLLAR_BANDS=264,48
def collar():
    # This is a fitting surface between two separately closed DSK blocks.
    # Keep a shoulder underneath both lobes and taper only the hidden ends.
    steps=COLLAR_STEPS;bands=COLLAR_BANDS
    i,j=np.mgrid[0:bands+1,0:steps]; u=i*(2/bands)-1
    a=2*np.pi*j/steps;c=np.cos(a);s=np.sin(a)
    r=3.116+.69*u*u+.115*np.cos(3*a+.22)+.052*np.sin(5*a+3*u)
    r+=.060*np.cos(7*a-.32-4*u)+.036*np.sin(13*a+.55+3*u)+.018*np.cos(22*a+u)
    r*=np.minimum(1,5*(1.-np.abs(u))+.49)
    p=np.stack([-4.76+.19*c-.26*s+1.86*u,-.21+.16*u+c*r*.973,-.07+.36*u+s*r*1.027],-1)
    k=(i*steps+j)[:-1].reshape(-1)
    h=(i*steps+(j+1)%steps)[:-1].reshape(-1)
    t=np.vstack([np.stack([k,h,k+steps],1),np.stack([h,h+steps,k+steps],1)])
    return p.reshape(-1,3).astype('f'),t.astype('i')

class Field:
    def __init__(self,rng):
        self.lut=rng.standard_normal((96,96,96),dtype='f')
        self.matrix=Rotation.random(random_state=rng).as_matrix().astype('f')
        self.offset=(rng.random(3)*88).astype('f')
    def __call__(self,p,w,seed=0.):
        # C1 cubic interpolation of uncorrelated lattice values. A distinct
        # orthogonal basis for every octave avoids axis-aligned terraces.
        coord=p@(self.matrix/w)+seed*4.3251+self.offset
        return map_coordinates(self.lut,coord.T,order=3,prefilter=False,mode='grid-wrap')*2.89

def split(p,t,levels):
    for step in range(levels):
        p,t=trimesh.remesh.subdivide(p,t)
        p=p.astype('f');t=t.astype('i')
    return p,t

def saddle_normals(p,n):
    # Both DSK blocks stay intact. Close to the unresolved contact, estimate
    # a second tangent plane with compact radial weights in body space. Share
    # the illumination normal across the skim of sediment at the intersection.
    # This affects normals only; no screen space repair or silhouette warp.
    cut=len(p)-COLLAR_STEPS*(COLLAR_BANDS+1)
    x,y,z=p[:cut].T
    near=np.where((np.abs(x+4.76)<2.66)&(np.hypot(y,z)<4.73))[0]
    bridge=np.arange(cut,len(p))
    combined=n.copy()
    for lhs,rhs in [(near,bridge),(bridge,near)]:
        d,ix=cKDTree(p[rhs]).query(p[lhs],k=14)
        touch=d[:,0]<.44
        main=lhs[touch]
        ns=rhs[ix[touch]]
        w=np.exp(-.5*np.square(d[touch]/.117))
        w/=np.maximum(1.e-12,w.sum(axis=1,keepdims=True))
        b=unit(np.sum(n[ns]*w[:,:,None],axis=1))
        a=n[main]
        factor=.498*fade(.42,.042,d[touch,0])*fade(-.63,.18,np.sum(a*b,1))
        combined[main]=unit(a+(b-a)*factor[:,None])
    return combined

def arrokoth(rng,levels):
    p,t,r=read(0)
    p,t=split(p,t,levels)
    a,b=collar()
    t=np.vstack([t,b+len(p)])
    p=np.vstack([p,a]);n=norm(p,t)
    x,y,z=p.T
    fields=[Field(rng) for _ in range(6)]
    f0,f1,f2,f3,f4,f5=fields
    warp=np.stack([f0(p,1.45),f1(p,1.18),f2(p,1.26)],1)
    bpos=p+.127*warp
    radial=np.hypot(y+.21,z+.07)
    throat=np.abs(x+4.76-(.19*y-.26*z)/np.maximum(.06,radial))
    white=fade(1.08,.21,throat+.117*f3(p,.32))*fade(4.92,3.84,radial)
    # Maryland is already resolved in Porter 2024. Centre the photometric
    # variations on the *measured* deepest point of the small component.
    # Do not cut a second crater into this bowl.
    rho=np.linalg.norm(p-(-16.015,-3.808,-2.081),axis=1).astype('f')
    rim=np.exp(-((rho+.155*f0(p,.88)-3.18)/.47)**2)
    mary=fade(3.16,1.82,rho)
    boundary=np.zeros(len(p),'f')
    # Segmented mounds on Wenu. Trace a soft fitted trough along a few
    # weighted Voronoi watersheds, never carve an outline around each cell.
    knots=np.array([[-1.08,-4.8,-4.4],[3.82,-6.11,-5.84],[8.35,-5.08,-4.1],
        [12.89,-3.95,-1.16],[2.1,-6.1,-.74],[8.11,-6.34,1.69],[-1.4,-4.51,4.42],
        [4.11,-4.95,5.32],[9.4,-3.23,6.75],[2.2,-.11,9.55],[4.6,.11,-9.1],
        [13.6,2.67,2.16]],dtype='f')
    large=(x> -4.25)&(y<1.)
    dd=cKDTree(knots).query(bpos[large],k=2)[0]
    boundary[large]=np.exp(-np.square((dd[:,1]-dd[:,0])/.48))*fade(1,-2,y[large])
    boundary*=fade(-4.,-.4,x)*fade(-1.2,.24,f0(p,2.731))
    co=f3(bpos,2.57);med=f4(bpos,.69);fine=f5(p,.227)
    mask=fade(-1.5,1.34,f1(bpos,2.07))*(1.-.61*white)
    # Unresolved relief decays towards the smooth sediment in the saddle.
    relief=(.032*co+.021*med+.0081*fine+.0047*f2(p,.114))*(.51+.96*mask)
    relief+=-.056*boundary+.021*rim
    relief*=1-.395*white
    albedo=1+.098*co-.066*med+.026*fine+.16*boundary+.34*mary
    albedo+=rim*(-.17+.091*med)+.069*warp[:,1]+.046*warp[:,0]
    albedo+=.585*white+.347*fade(.37,.85,white)
    # A sparse set of unresolved pits below the 1 km diameter break.
    # Their locations are synthetic. No periodic screen-space crater field.
    tree=cKDTree(p)
    for i in range(143):
        pos=p[rng.integers(0,len(p))]
        if abs(pos[0]+4.7)<1.5 or np.linalg.norm(pos-(-16.,-3.8,-2.1))<3.66:continue
        rad=rng.uniform(.25,.49) if i<16 else rng.uniform(.082,.249)
        sl=tree.query_ball_point(pos,rad*1.57)
        d=np.linalg.norm(p[sl]-pos,axis=1)/rad+.026*med[sl]
        lip=np.exp(-((d-1.02)/.169)**2)
        bowl=np.square(np.maximum(0,1-d*d))
        relief[sl]+=rad*(.059*lip-.214*bowl)
        albedo[sl]+=.09*lip-.126*bowl
    moved=p+n*relief[:,None]
    print('Shape correction percentiles km',np.round(np.percentile(abs(relief),[50,90,99,100]),5))
    params=np.column_stack([albedo,white,.31*mask+.69*fade(-1.6,1.24,co)])
    return (moved/r).astype('f'),t,params.astype('f')

def stone(rng,kind,levels):
    if kind in (2,4):
        p,t,r=read(kind)
        # Some plate archives retain unreferenced points at prior seams.
        # Prune only vertices without a plate before computing tangents.
        used,indices=np.unique(t.reshape(-1),return_inverse=True)
        p,t=split(p[used]/r,indices.reshape(t.shape),1 if kind==2 else levels)
    else:
        ico=trimesh.creation.icosphere(subdivisions=kind-1)
        p=np.array(ico.vertices,dtype='f'); t=np.array(ico.faces,dtype='i')
        planes=unit(rng.standard_normal((13,3))).astype('f')
        d=rng.uniform(.62,1.24,13).astype('f')
        d[:5]=[.56,.5,.61,.63,.7]
        p=p*np.minimum(.987,(d[None,:]/np.maximum(.05,p@planes.T)).min(1,keepdims=True))
    n=norm(p,t)
    f0,f1,f2,f3,f4,f5=[Field(rng) for _ in range(6)]
    rough=kind>=5
    p0=p+.022*np.stack([f0(p,.188),f1(p,.153),f2(p,.135)],1)
    a=f3(p0,.163); b=f4(p0,.054); c=f5(p,.0236)
    d=f2(p,.0093);e=f0(p,.0041)
    ridges=np.abs(f0(p0,.117)-.16*b)
    scar=np.exp(-np.square(ridges/.146))*fade(-1.38,-.1,a)
    field=fade(-1.43,.88,f0(p0,.265))
    if rough:
        # Break up the planar faces with shallow steps, not a repeating grid.
        relief=.029*a+.013*b+.008*c-.019*scar
    else:
        relief=(.0029*a+.0027*b+.0026*c+.00152*d+.00099*e)*(.31+field)
        relief-=.0025*scar
    material=1+.11*a+.094*b+.09*c+.05*d-.15*scar
    p+=relief[:,None]*n
    value=np.column_stack([material,scar,field]).astype('f')
    if kind==4:p,t,value=blocks(p,t,value,rng)
    return p,t,value

def blocks(p,t,m,rng):
    # Sunk rubble. Use actual isolated hulls so their silhouettes, terminators,
    # interreflection and shadows follow the rotating parent rock.
    n=norm(p,t)
    k=4751;pick=rng.integers(0,len(p),size=k)
    base=p[pick]
    scale=.0021+.022*rng.random(k)**5
    scale*=.43+.74*m[pick,2]
    height=rng.uniform(.43,1.03,k)
    sizes=np.stack([scale,scale*rng.uniform(.59,1.03,k),scale*height],1)
    up=n[pick]
    side=unit(np.cross(up,rng.standard_normal(up.shape)))
    mat=np.stack([side,np.cross(up,side),up],1)
    ico=trimesh.creation.icosphere(subdivisions=0)
    xy=ico.vertices[None]*sizes[:,None,:]*rng.uniform(.62,1.23,(k,12,1))
    pos=base[:,None,:]+xy@mat-up[:,None,:]*sizes[:,None,2:]*.24
    tris=len(p)+np.arange(k)[:,None,None]*12+ico.faces[None]
    tint=m[pick].copy(); tint[:,0]*=rng.uniform(.61,1.38,k)
    return np.vstack([p,pos.reshape(-1,3).astype('f')]),np.vstack([t,tris.reshape(-1,3).astype('i')]),np.vstack([m,np.repeat(tint,12,0)])

def proximity(p,n,t,samples):
    scene=EmbreeScene()
    mesh=TriangleMesh(scene,p[t])
    pattern=hammersley(samples)
    amb=np.empty(len(p),'f')
    for start in range(0,len(p),8192):
        sl=slice(start,start+8192)
        zz=n[sl]
        yy=np.zeros_like(zz);yy[:,0]=1.
        yy[np.abs(zz[:,0])>.855]=[0,0,1]
        xx=unit(np.cross(yy,zz))
        basis=np.stack([xx,np.cross(zz,xx),zz],1)
        v=(pattern[None]@basis).reshape(-1,3)
        o=np.repeat(p[sl]+zz*.00021,samples,axis=0)
        q=scene.run(o,v,output=1)
        d=np.maximum(0.,1.-q['tfar']/.225)**1.35
        d[q['primID']<0]=0.
        amb[sl]=1.-d.reshape(-1,samples).mean(1)
    return amb

def bake(dst,k,samples=42,levels=2):
    rng=np.random.default_rng(52479+k*177)
    if k==0:p,t,v=arrokoth(rng,levels)
    else:p,t,v=stone(rng,k,levels)
    n=norm(p,t)
    if k==0:n=saddle_normals(p*read(0)[2],n)
    amb=proximity(p,n,t,samples)
    assert np.isfinite(amb).all()
    maximum=float(np.linalg.norm(p,axis=1).max())
    if k>=5:assert maximum<=1.116
    assert maximum<1.24 and t.min()>=0 and t.max()<len(p)
    data=np.column_stack([p,n,np.clip(v[:,0],.19,2.69),v[:,1],amb]).astype('<f')
    assert np.isfinite(data).all() and np.min(np.linalg.norm(n,axis=1))>.89
    file=dst/('relief-%d.bin'%k)
    with file.open('xb') as f:
        f.write(struct.pack('<8siii','SOLSOIL1'.encode(),k,len(p),len(t)))
        data.tofile(f)
        t.astype('<i').tofile(f)
    stat=dict(shape=k,points=len(p),triangles=len(t),maxRadius=maximum,visibility=float(amb.mean()),
              rays=len(p)*samples,sha256=sha(file))
    print(stat)
    return stat

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('dir',type=Path)
    parser.add_argument('--levels',type=int,default=2)
    parser.add_argument('--samples',type=int,default=48)
    parser.add_argument('--bodies',type=int,nargs='+',default=[0,4,2,5,6])
    args=parser.parse_args()
    args.dir.mkdir(exist_ok=True,parents=True)
    result=[bake(args.dir,k,args.samples,args.levels) for k in args.bodies]
    (args.dir/'terrain.json').write_text(json.dumps(result,indent=2),encoding='utf8')
if __name__=='__main__':main()
