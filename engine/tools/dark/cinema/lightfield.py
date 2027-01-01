"""Hemispherical visibility and one diffuse return from real triangle hits.

Ground and buildings share one acceleration tree. A moving rigid group only
bakes its permanent neighbors. Cross-group occluders use the camera depth
and dynamic key shadows in the HDRP pass. Outputs are disposable light data,
never visible photos. Positions, normals, hit distances and offsets use metres.
"""
from pathlib import Path
import argparse,hashlib,math,os,sys,time
import numpy as np
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from scipy.ndimage import gaussian_filter
sys.path.insert(0,str(Path(__file__).resolve().parent))
from take import sha,write,disk

SURVEY=tuple(range(14))+tuple(range(34,39))
GROUPS=[SURVEY,(18,19,20),(22,23)]
for i in range(44):
    if not any(i in g for g in GROUPS):GROUPS.append((i,))
class Geometry:
    def __init__(self,p):
        with p.open('rb') as f:
            nv,ni=np.fromfile(f,'<i4',2)
            v=np.fromfile(f,'<f4',nv*9).reshape(-1,9)
            self.tri=np.fromfile(f,'<i4',ni).reshape(-1,3)
            assert not f.read(1)
        self.p=v[:,:3].copy()
        self.n=v[:,3:6].copy()
        self.tint=v[:,6:7].copy().view('u1')
        self.id=int(p.name[:2])
        self.name=p.stem
        self.digest=sha(p)
        self.out=p.with_suffix('.lit')

def norm(a):
    return a/np.maximum(1.e-14,np.sqrt((a*a).sum(axis=1,keepdims=True)))

def hammersley(count):
    # Equal radiance per sample for cosine-weighted diffuse reflection.
    d=np.arange(count,dtype='f')
    r2=(d+.5)/count
    a=2.39996323*d
    return np.stack([np.cos(a)*np.sqrt(r2),np.sin(a)*np.sqrt(r2),np.sqrt(1-r2)],-1)

class Tracer:
    def __init__(self,bodies):
        t=[];col=[]
        for m in bodies:
            faces=m.tri
            opaque=m.tint[faces[:,0],3]!=24
            faces=faces[opaque]
            t.append(m.p[faces])
            c=m.tint[faces[:,0],:3].astype('f')/255
            col.append(c*(.01252287+c*(.68217111+.30530601*c)))
        self.scene=EmbreeScene()
        verts=np.concatenate(t)
        self.mesh=TriangleMesh(self.scene,verts)
        self.albedo=np.vstack((np.concatenate(col),np.zeros((1,3),dtype='f')))
        self.surf=verts

    def probe(self,p,n,reach,samples):
        env=np.zeros((len(p),4),dtype='f')
        if not len(p):return env
        diskset=hammersley(samples)
        block=max(256,215000//samples)
        for l in range(0,len(p),block):
            sl=slice(l,l+block)
            normal=norm(n[sl])
            guide=np.zeros_like(normal)
            guide[:,0]=1
            guide[np.abs(normal[:,0])>.87]=[0,0,1]
            side=norm(np.cross(guide,normal))
            up=np.cross(normal,side)
            axes=np.stack((side,up,normal),1)
            rays=(diskset[None]@axes).reshape(-1,3)
            org=np.repeat(p[sl],samples,axis=0)
            hit=self.scene.run(org,rays,output=1)
            dist=np.minimum(reach*3,hit['tfar'])
            colour=self.albedo[hit['primID']]
            vis=np.minimum(1,dist/reach)
            obscured=(1-vis*vis)**2
            obscured[hit['primID']<0]=0
            env[sl,0]=1-obscured.reshape(-1,samples).mean(axis=1)
            env[sl,1:]=(colour*obscured[:,None]).reshape(-1,samples,3).mean(axis=1)
        return env

    def bake(self,m,samples,ground):
        p,n,tri=m.p,m.n,m.tri
        eps=.0081 if ground else .00083
        reach=(11.2 if m.id in (0,1,2,3,4,5,6,7,8,9) else 3.2) if ground else (1.39 if m.id!=27 else .52)
        # Inset along the incident faces to avoid firing from a coincident
        # seam or across the opposite side of a thin open truss.
        target=(p[tri].mean(axis=1))[:,None,:]
        inside=np.zeros_like(p)
        count=np.zeros(len(p),dtype='f')
        for j in range(3):
            np.add.at(inside,tri[:,j],target[:,0,:]-p[tri[:,j]])
            np.add.at(count,tri[:,j],1.)
        move=inside/np.maximum(1,count[:,None])
        lengths=np.sqrt((move*move).sum(axis=1))
        origin=p+move*np.minimum(.19,eps*3/np.maximum(.00001,lengths))[:,None]
        front=self.probe(origin+eps*n,n,reach,samples)
        back=self.probe(origin-eps*n,-n,reach,samples)
        env=np.column_stack([front[:,0],back[:,0],(front[:,1:].sum(axis=1)+back[:,1:].sum(axis=1))/4.2,
            .5+1.315*(front[:,1]-front[:,3]+back[:,1]-back[:,3])])
        assert np.isfinite(env).all()
        with m.out.open('xb') as f:
            f.write(np.rint(np.clip(env,0,1)*255).astype('u1').tobytes())
        return dict(name=m.name,vertices=len(p),triangles=len(tri),sha256=m.digest,ambient=sha(m.out),
            mean=round(float(front[:,0].mean()),5),rays=2*samples*len(p))

    def footprint(self,path,width,samples):
        # One metre per texel at 1024, half or quarter metre for final use.
        # Orthographic rays build the outer roofline and its hemispherical
        # visibility. A height test in the shader rejects unrelated levels.
        h=width*3//4
        image=np.empty((h,width,4),'f')
        rays=0
        for row in range(0,h,32):
            end=min(h,row+32)
            v,u=np.mgrid[row:end,0:width].astype('f')
            xy=np.stack([(u+.5)*1024/width-512,np.full_like(u,210),(v+.5)*1024/width-384],-1)
            pts=xy.reshape(-1,3)
            down=np.zeros_like(pts)
            down[:,1]=-1
            hit=self.scene.run(pts,down,output=1)
            valid=(hit['primID']>=0)&(hit['tfar']<228)
            pts[:,1]=np.where(valid,210.032-hit['tfar'],0)
            out=np.zeros((len(pts),4),'f')
            out[:,0:2]=1
            # Short and long rays over the same surface for corner shadows
            # on drainage channels and broader partial sky occlusion at walls.
            out[valid,0]=self.probe(pts[valid],-down[valid],8.2,samples)[:,0]
            out[valid,1]=self.probe(pts[valid],-down[valid],67.4,samples)[:,0]
            out[:,2]=pts[:,1]
            out[:,3]=valid
            rays+=len(pts)+2*samples*int(valid.sum())
            image[row:end]=out.reshape(end-row,width,4)
            if row%(max(32,h//4))==0:print('Range environment',row,'/',h,flush=True)
        for idx in (0,1):
            image[...,idx]=gaussian_filter(image[...,idx],sigma=.52 if idx==0 else 1.11)
        assert np.isfinite(image).all()
        with path.open('xb') as f:f.write(image.astype('<f2').tobytes())
        return dict(width=width,height=h,sha256=sha(path),rays=rays)

def main(a):
    start=time.monotonic()
    models={int(f.name[:2]):Geometry(f) for f in a.folder.glob('*.mesh')}
    assert set(models)==set(range(44))
    report=dict(objects=[],directions=a.samples)
    if a.feature:
        report['directions']=dict(ground=96,vehicle=112,updated=128)
        report['rebuilt']=[22,23,26]
        a.width=3072
        a.sky=36
    for group in GROUPS:
        if a.skip_ground and group==SURVEY:continue
        if a.only_ground and group!=SURVEY:continue
        tracer=Tracer([models[i] for i in group])
        for i in group:
            m=models[i]
            samples=a.samples
            if a.feature:samples=96 if group==SURVEY else 128 if i in (22,23,26) else 112
            entry=tracer.bake(m,samples,group==SURVEY)
            report['objects'].append(entry)
            print(entry['name'],entry['mean'],round(time.monotonic()-start,1),'s',flush=True)
        if group==SURVEY:
            report['range']=tracer.footprint(a.folder/'horizon.bin',a.width,a.sky)
        del tracer
    report['seconds']=round(time.monotonic()-start,1)
    write(a.folder/('ground.json' if a.only_ground else 'elements.json' if a.skip_ground else 'transfer.json'),report)
    print('Transfer complete',report['seconds'],'s',flush=True)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('folder',type=Path)
    p.add_argument('--samples',default=64,type=int)
    p.add_argument('--sky',default=24,type=int)
    p.add_argument('--width',default=2048,type=int)
    p.add_argument('--feature',action='store_true',help='Recompute all of the final camera lighting')
    p.add_argument('--skip-ground',action='store_true')
    p.add_argument('--only-ground',action='store_true')
    main(p.parse_args())
