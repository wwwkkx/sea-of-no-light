"""Bake downstream mixture to time-indexed *3D* optical fields on a local GPU.
Input is the 80 Hz feed/energy table emitted by SteamInlet, not art keyframes.
A separate offline integration permits repeatable shutter samples and random
access at a launch cut, even with only a short TAA pre-roll.
"""
import argparse,hashlib,json,sys,time,struct
from pathlib import Path
import numpy as np
import moderngl as gl
sys.path.insert(0,str(Path(__file__).resolve().parent))
from cooling import Pacing
from take import disk,write,sha

class Plume:
    def __init__(self,shape,step,iterations,weather,*,fine=False):
        self.dims=shape
        self.step=step
        self.fine=fine
        self.origin=(0,0,0)
        self.extent=shape
        self.it=iterations
        self.wx=weather
        self.groups=groups=tuple(n//s for n,s in zip(shape,(8,4,4)))
        assert tuple(a*b for a,b in zip(groups,(8,4,4)))==shape
        self.ctx=c=gl.create_standalone_context(require=430)
        src=Path(__file__).with_name('Jet.comp').read_text('utf-8')
        def tex(channels=4,dtype='f2'):
            t=c.texture3d(shape,channels,dtype=dtype)
            t.filter=gl.LINEAR,gl.LINEAR
            t.repeat_x=t.repeat_y=t.repeat_z=False
            return t
        self.v,self.q,self.vp,self.qp,self.u,self.r=[tex() for _ in range(6)]
        self.div,self.p,self.p2=[tex(1) for _ in range(3)]
        self.raw=c.buffer(reserve=4*int(np.prod(shape)))
        self.raw.bind_to_storage_buffer(1)
        if fine:src=src.replace('#version 430','#version 430\n#define FINE 1')
        self.stat=c.buffer(reserve=4*int(np.prod(groups)))
        self.stat.bind_to_storage_buffer(0)
        self.k={k:c.compute_shader(src.replace('KERNEL();',k+'();')) for k in
          ('reset','predictor','correct','divergence','project','subtractGradient','sumGroups','storeCell')}
        self.dt=1/(72 if fine else 48)
        self.source=(0.,0.,0.,0.)
        for v,q,p in [(self.v,self.q,self.p),(self.u,self.r,self.p2),(self.vp,self.qp,self.p2)]:
            self.dispatch('reset',v=v,q=q,d=self.div,p=p)
        self.ctx.finish()

    def window(self,t):
        # A growing domain speeds up the early part of the integration.
        # All three buffers are initialised to the same ambient state across
        # the full domain. Newly admitted cells start from this ambient state.
        if not self.fine:return
        u=max(0.,t+1.74)
        space=(2*(108+37*u),61+5.89*u,2*(66+7.84*u))
        self.extent=tuple(min(n,b*int(np.ceil(w/(b*self.step))))
                          for n,w,b in zip(self.dims,space,(16,4,8)))
        self.origin=tuple((n-m)//2 if a!=1 else 0
                          for a,(n,m) in enumerate(zip(self.dims,self.extent)))
        self.groups=tuple(n//k for n,k in zip(self.extent,(8,4,4)))
    def dispatch(self,name,t=0,norm=1.,v=None,q=None,d=None,p=None):
        x=self.k[name]
        for key,val in [('timeStep',(t,self.dt,self.step,norm)),('source',self.source),
                         ('phase',(1,1,1,1)),('meteo',self.wx),('origin',self.origin)]:
            if key in x:x[key].value=val
        for i,u in enumerate((self.v,self.q,self.vp,self.qp,self.div,self.p)):
            u.use(i)
        for i,u in enumerate((v,q,d,p)):
            if u is not None:u.bind_to_image(i,read=False,write=True)
        x.run(*self.groups)
        self.ctx.memory_barrier()
    def advance(self,t,row):
        self.window(t)
        self.source=tuple(row)
        self.dispatch('predictor',t,v=self.vp,q=self.qp)
        self.dispatch('correct',t,v=self.u,q=self.r)
        self.v,self.u=self.u,self.v
        self.q,self.r=self.r,self.q
        self.dispatch('divergence',t,d=self.div)
        for _ in range(self.it):
            self.dispatch('project',t,p=self.p2)
            self.p,self.p2=self.p2,self.p
        self.dispatch('subtractGradient',t,v=self.u)
        self.v,self.u=self.u,self.v
    def convert(self,t,budget):
        self.dispatch('sumGroups',t)
        mass=float(np.frombuffer(self.stat.read(4*int(np.prod(self.groups))),'<f4').sum(dtype=np.float64)*self.step**3/1000)
        if not np.isfinite(mass) or mass<0:raise ValueError(('Invalid liquid',t,mass))
        norm=budget/mass if mass>.0001 else 0.
        self.dispatch('storeCell',t,min(6.,norm))
        return self.raw.read(4*int(np.prod(self.extent))),mass,norm

def diagnose(dims,f,t,output,spacing):
    from PIL import Image
    v=np.frombuffer(f,'u1').reshape((*dims[::-1],4))
    data=v[:,:,:,0].astype('f')/255.
    extinction=.16*data**2/np.maximum(.014,1.-data**2)
    lum=np.clip(.31+.69*v[:,:,:,1].astype('f')/255.,0,1)
    def view(a,sky):
        tr=np.exp(-a*spacing)
        before=np.cumprod(tr,axis=0)
        visible=((1.-tr)*sky*np.concatenate([np.ones_like(tr[:1]),before[:-1]])).sum(axis=0)
        return np.clip(255*visible,0,255).astype('u1')
    profile=view(extinction,lum)[::-1]
    plan=view(extinction[:,::-1].transpose(1,0,2),lum[:,::-1].transpose(1,0,2))
    dual=np.vstack((profile,plan))
    Image.fromarray(dual).resize((dims[0]*3,len(dual)*3)).save(output/f'{t+3:02d}-optics.png')
    interior=np.nonzero(extinction>.002)
    if len(interior[0]):
        box=[(int(a.min()),int(a.max())) for a in interior]
        return dict(active=len(interior[0]),bounds=box,opacity_peak=float(extinction.max()))
    return {}

def bake(args):
    output=args.output
    output.mkdir(parents=True,exist_ok=False)
    dims=(640,128,304) if args.fine else (400,80,192)
    spacing=1.25 if args.fine else 2.
    hz=72 if args.fine else 48
    dt=1/hz
    x=np.loadtxt(args.source,delimiter=',',skiprows=1)
    assert x.shape==(1921,10) and np.isfinite(x).all()
    frameTime=lambda t:[float(np.interp(t,x[:,0],x[:,k])) for k in (1,2,4,5)]
    inlet=sha(args.source)
    start=-3.5
    sensor=Pacing(1900 if args.fine else 1344)
    # Metadata for native volume readers. Rigid grid bounds are in metres.
    write(output/'lattice.json',dict(nx=dims[0],ny=dims[1],nz=dims[2],spacing=spacing))
    sensor.gate(True)
    b=Plume(dims,spacing,args.jacobi,(2.73,0.,-1.81,290.),fine=args.fine)
    print('Fluid device',b.ctx.info['GL_RENDERER'],dims,flush=True)
    t0=time.monotonic()
    stats=[]
    rec=hashlib.sha256()
    for tick in range(round(start*hz),round(args.end*hz)+1):
        t=tick*dt
        sensor.gate()
        if tick>start*hz:b.advance(t-.5*dt,frameTime(t-.5*dt))
        else:b.window(t)
        if tick%(hz//24):continue
        target=float(np.interp(t,x[:,0],x[:,3]))
        table,mass,gain=b.convert(t,target)
        disk(output)
        if not args.review:
            name=output/f'{tick//(hz//24)-round(start*24):04d}.vol'
            # Sparse cuboid in an otherwise empty volume. Keep one layer of
            # neighbors so trilinear interpolation at a cloud edge is exact.
            grid=np.frombuffer(table,'u1').reshape((*b.extent[::-1],4))
            occupied=grid[...,0]>0
            bounds=[]
            for axis in range(3):
                used=np.flatnonzero(np.any(occupied,axis=tuple(i for i in range(3) if i!=axis)))
                bounds.append((max(0,int(used[0])-2),min(occupied.shape[axis],int(used[-1])+3)) if used.size else (0,1))
            buf=grid[tuple(slice(a,z) for a,z in bounds)].tobytes()
            coords=[(a+o,z+o) for (a,z),o in zip(bounds[::-1],b.origin)]
            header=struct.pack('<6i',*(j for a,z in coords for j in (a,z)))
            with name.open('xb') as f:f.write(header);f.write(buf)
            rec.update(header);rec.update(buf)
        event={'t':t,'target_kg':target,'unscaled_kg':mass,'normalization':min(6.,gain)}
        if tick%hz==0:
            event.update(diagnose(b.extent,table,tick//hz,output,spacing))
            event.update(extent=b.extent,origin=b.origin)
            print('t',round(t,2),'target',round(target,1),'kg, gain',round(gain,3),event.get('bounds',''),
                round(time.monotonic()-t0,2),'s',flush=True)
        stats.append(event)
    b.ctx.finish()
    report=dict(voxels=dims,spacing=spacing,dt=dt,storage_hz=24,start=start,stop=args.end,
        iterations=args.jacobi,driver=inlet,hash=rec.hexdigest(),samples=stats,
        temperature=sensor.report(),seconds=round(time.monotonic()-t0,3))
    write(output/'solution.json',report)
    print('Done',len(stats),flush=True)

if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('source',type=Path)
    ap.add_argument('output',type=Path)
    ap.add_argument('--end',type=float,default=16.5)
    ap.add_argument('--jacobi',type=int,default=18)
    ap.add_argument('--review',action='store_true')
    ap.add_argument('--fine',action='store_true')
    bake(ap.parse_args())
