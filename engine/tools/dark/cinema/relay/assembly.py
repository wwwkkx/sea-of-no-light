"""Atelier for the receiving room, operations floor and optical port.
Small hardware is batched by surface. Distances are in metres, angles in radians.
All texture coordinates on the instruments are fixed to their respective housings.
"""
from filmset import *
from functools import lru_cache
TAU=2*pi
I=np.identity(3,dtype='f')
def sxyz(x,y,z):return np.array((x,y,z),np.float32)
def rx(a):
    c,s=cos(a),sin(a);return np.array([[1,0,0],[0,c,-s],[0,s,c]],'f')
def ry(a):
    c,s=cos(a),sin(a);return np.array([[c,0,s],[0,1,0],[-s,0,c]],'f')
def rz(a):
    c,s=cos(a),sin(a);return np.array([[c,-s,0],[s,c,0],[0,0,1]],'f')
def ortho(axis):
    n=np.array(axis,dtype='f')
    n/=np.linalg.norm(n)
    x=np.cross((1,0,0) if abs(n[0])<.8 else (0,1,0),n)
    x/=np.linalg.norm(x)
    return np.array([x,np.cross(n,x),n],'f').T
def normal(v):
    q=np.array(v,dtype='f')
    return q/np.maximum(1.e-15,np.linalg.norm(q,axis=-1,keepdims=True))
@lru_cache(48)
def mold(n):
    # Six sheets with shared analytical radii across edges and corners.
    cr=[];faces=[];nr=[]
    grid=list(range(-n-1,0))+list(range(1,n+2))
    def basis(k):return (1 if k>0 else -1)
    def theta(k):return basis(k)*(abs(k)-1)/max(n,1)
    for j in range(3):
        for side in [-1,1]:
            first=len(cr);l=len(grid)
            for v in grid:
                for u in grid:
                    p=[0]*3;p[j]=side;p[(j+1)%3]=basis(u);p[(j+2)%3]=basis(v)
                    d=[0]*3;d[j]=side;d[(j+1)%3]=theta(u);d[(j+2)%3]=theta(v)
                    cr.append(p);nr.append(d)
            for v in range(l-1):
                for u in range(l-1):
                    s=first+u+v*l
                    quad=[s,s+1,s+l+1,s+l]
                    faces.append(quad if side>0 else quad[::-1])
    return np.array(cr,'f'),normal(nr),np.array(faces,np.int32)
@lru_cache(128)
def revolution(n,count,loop,radial):
    a=np.arange(n,dtype='f')*TAU/n
    k=np.arange(n*count,dtype='i')
    if not loop:k=k[:-n]
    nxt=np.where(k%n==n-1,k-n+1,k+1)
    fs=np.stack([k,nxt,(nxt+n)%(n*count),(k+n)%(n*count)],1)
    if radial:fs=fs[:,::-1]
    return np.stack([np.cos(a),np.sin(a)],1),fs
@lru_cache(128)
def strip(n,m):
    a=np.arange((n-1)*(m-1),dtype='i');a+=a//(n-1)
    return np.stack([a,a+1,a+n+1,a+n],1)
def mesh4(name,vs,ns,quads,mat,uv=None):
    mesh=bpy.data.meshes.new(name)
    mesh.vertices.add(len(vs));mesh.vertices.foreach_set('co',vs.ravel())
    mesh.loops.add(quads.size);mesh.loops.foreach_set('vertex_index',quads.ravel())
    mesh.polygons.add(len(quads));mesh.polygons.foreach_set('loop_start',np.arange(0,quads.size,4,dtype='i'))
    mesh.polygons.foreach_set('use_smooth',np.ones(len(quads),dtype=bool))
    mesh.materials.append(mat);mesh.update(calc_edges=True)
    if ns is not None:mesh.normals_split_custom_set_from_vertices(ns.tolist())
    if uv is not None:
        l=mesh.uv_layers.new(name='Mapped');l.data.foreach_set('uv',uv[quads].ravel())
    return mesh
class Parts:
    def __init__(self,name='Set'):
        self.name=name;self.books={};self.strands={};self.objects=[];self.counters={}
    def add(self,m,v,n,faces,uv=None):
        g=self.books.setdefault((m,uv is not None),[0,[],[],[],[]])
        g[1].append(v);g[2].append(n);g[3].append(faces+g[0]);g[0]+=len(v)
        if uv is not None:g[4].append(uv)
        self.counters[m.name]=1+self.counters.get(m.name,0)
    def cube(self,c,s,m,b=0,orient=None,n=1):
        c=np.array(c,'f');ss=np.array(s,'f')*.5
        assert np.all(ss>0) and b>=0,(self.name,c,s)
        b=min(b,.986*np.min(ss))
        p,w,f=mold(n if b else 0)
        v=p*(ss-b)+b*w
        if orient is not None:v=v@orient.T;w=w@orient.T
        self.add(m,v+c,w,f)
    def spin(self,c,axis,profile,m,sides=24,closed=False,inv=False,rot=None):
        # Profile: radius, distance along the axis. The radius can come down
        # to zero at either end. Optional explicit normal in the r,z plane.
        r=np.asarray(profile,'f');count=len(r);xy,faces=revolution(sides,count,closed,inv)
        vs=np.zeros((count,sides,3),np.float32);ns=np.zeros_like(vs)
        vs[:,:,:2]=r[:,0,None,None]*xy[None];vs[:,:,2]=r[:,1,None]
        if r.shape[1]==2:
            d=np.roll(r,-1,axis=0)-np.roll(r,1,axis=0)
            if not closed:d[0]=r[1]-r[0];d[-1]=r[-1]-r[-2]
            t=normal(np.stack([d[:,1],-d[:,0]],1))
        else:t=normal(r[:,2:])
        ns[:,:,:2]=t[:,0,None,None]*xy[None];ns[:,:,2]=t[:,1,None]
        if inv:ns=-ns
        M=ortho(axis) if rot is None else rot
        self.add(m,vs.reshape(-1,3)@M.T+np.asarray(c,'f'),ns.reshape(-1,3)@M.T,faces)
    def cylinder(self,a,b,r,m,n=22,bv=0,r2=None):
        p=np.array(a,dtype='f');v=np.array(b,'f')-p;l=np.linalg.norm(v)
        assert min(l,r)>1.e-7,(a,b,r)
        if r2 is None:r2=r
        bv=min(.33*l,.49*min(r,r2),bv)
        profile=[(0.,0.,0.,-1.)]
        if bv:
            profile.extend([(r-bv,0.,0.,-1.),(r-bv*.25,bv*.29,.703,-.705),(r,bv,1.,0.),
                (r2,l-bv,1.,0.),(r2-bv*.25,l-bv*.29,.702,.704),(r2-bv,l,0.,1.)])
        else:profile.extend([(r,0.,1.,0.),(r2,l,1.,0.)])
        profile.append((0.,l,0.,1.))
        self.spin(p,v,profile,m,n)
    def hoop(self,c,axis,r,t,m,n=36,k=8):
        self.spin(c,axis,[(r+t*cos(a*TAU/k),t*sin(a*TAU/k),cos(a*TAU/k),sin(a*TAU/k))for a in range(k)],m,n,True)
    def nut(self,c,axis,r,m,h=None,socket=True,n=16):
        v=np.asarray(axis,'f');v=v/np.linalg.norm(v);c=np.asarray(c,'f')
        if h is None:h=.386*r
        self.spin(c,v,[(0.,0.),(r,0.),(r,h*.66),(r*.85,h*.98),(r*.68,h),
            (r*.434,h),(r*.416,h*.76),(.418*r,h*.23),(0.,h*.23)],m,n)
        if socket:
            self.spin(c,v,[(.407*r,h*.229),(.408*r,h*.72),(.36*r,h*.754),(0.,h*.754)],silicone,6)
    def panel(self,c,x,y,m,uv=(0.,0.,1.,1.),reverse=False):
        c=np.asarray(c,'f');x=np.asarray(x,'f')*.5;y=np.asarray(y,'f')*.5
        a,b,d,e=uv
        v=np.stack([c-x-y,c+x-y,c+x+y,c-x+y]);q=normal(np.cross(x,y))
        u=np.array([[a,b],[d,b],[d,e],[a,e]],'f')
        self.add(m,v,np.tile(q,(4,1)),np.array([[0,1,2,3]],'i'),u)
    def grid(self,vs,m,reverse=False,uv=None):
        v=np.asarray(vs,'f');dy,dx=np.gradient(v,axis=(0,1))
        n=normal(np.cross(dx,dy)).reshape(-1,3)
        f=strip(v.shape[1],v.shape[0])
        if reverse:n=-n;f=f[:,::-1]
        self.add(m,v.reshape(-1,3),n,f,None if uv is None else np.asarray(uv,'f').reshape(-1,2))
    def cable(self,points,r,m,cyclic=False,res=2):
        self.strands.setdefault((m,r,res),[]).append((np.asarray(points,dtype='f'),cyclic))
    def finish(self,visible=True):
        for (mat,uv),(count,v,n,f,u) in self.books.items():
            key=self.name+' / '+mat.name
            mesh=mesh4(key,np.concatenate(v).astype('f'),np.concatenate(n).astype('f'),np.concatenate(f).astype('i'),mat,
                    np.concatenate(u).astype('f') if uv else None)
            obj=bpy.data.objects.new(key,mesh)
            if visible:place(obj)
            self.objects.append(obj)
        self.books.clear()
        for (m,r,res),curves in self.strands.items():
            key=self.name+' / '+m.name
            mesh=bpy.data.curves.new(key,'CURVE');mesh.dimensions='3D';mesh.resolution_u=2
            mesh.bevel_depth=r;mesh.bevel_resolution=res;mesh.use_fill_caps=True
            for pts,close in curves:
                s=mesh.splines.new('POLY');s.points.add(len(pts)-1);s.use_cyclic_u=close
                s.points.foreach_set('co',np.column_stack((pts,np.ones(len(pts)))).astype('f').ravel())
            mesh.materials.append(m)
            obj=bpy.data.objects.new(key,mesh)
            if visible:place(obj)
            self.objects.append(obj)
        self.strands.clear()
        print('BUILT',self.name,'items',sum(self.counters.values()),'surfaces',len(self.objects),flush=True)
        return self
    def copy_at(self,loc,transform=None):
        if transform is None:transform=I
        q=Matrix(transform.tolist()).to_quaternion()
        batch=[]
        for o in self.objects:
            it=bpy.data.objects.new(o.name,o.data)
            place(it,loc,q);batch.append(it)
        return batch
    def local(self,loc,transform=None):
        return Local(self,loc,transform)
class Local:
    def __init__(self,book,loc,transform):
        self.base=book;self.p=np.asarray(loc,'f');self.M=I if transform is None else transform
    def pt(self,c):return self.p+self.M@np.asarray(c,'f')
    def dr(self,v):return self.M@np.asarray(v,'f')
    def cube(self,c,s,m,b=0,orient=None,n=1):
        self.base.cube(self.pt(c),s,m,b,self.M if orient is None else self.M@orient,n)
    def cylinder(self,a,b,*x,**k):self.base.cylinder(self.pt(a),self.pt(b),*x,**k)
    def hoop(self,c,n,*x,**k):self.base.hoop(self.pt(c),self.dr(n),*x,**k)
    def spin(self,c,n,*x,**k):self.base.spin(self.pt(c),self.dr(n),*x,**k)
    def nut(self,c,n,*x,**k):self.base.nut(self.pt(c),self.dr(n),*x,**k)
    def cable(self,pts,*x,**k):self.base.cable(np.array(pts,'f')@self.M.T+self.p,*x,**k)
    def panel(self,c,x,y,*a,**k):self.base.panel(self.pt(c),self.dr(x),self.dr(y),*a,**k)
    def local(self,c,m=None):return Local(self.base,self.pt(c),self.M if m is None else self.M@m)
    def grid(self,v,m,reverse=False,uv=None):self.base.grid(np.asarray(v,'f')@self.M.T+self.p,m,reverse,uv)
