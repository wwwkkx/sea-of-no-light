"""Clearance checks on the sets. Account for physical optics and camera trajectories,
plus independent desk, chair and equipment volumes. This is not a test of each fastener
against the contact faces it is designed to intersect.
"""
from filmset import *
from mathutils.bvhtree import BVHTree
from collections import Counter
import itertools
from functools import lru_cache
import assembly
assemblies=[]
basecopy=assembly.Parts.copy_at
def spawn(self,loc,transform=None):
    items=basecopy(self,loc,transform)
    assemblies.append((self.name,items))
    return items
assembly.Parts.copy_at=spawn
objects=[]
@lru_cache(maxsize=384)
def common(data,instance):
    v=np.empty((len(data.vertices),3),dtype=np.float32)
    data.vertices.foreach_get('co',v.ravel())
    data.calc_loop_triangles()
    f=np.empty((len(data.loop_triangles),3),dtype=np.int32)
    data.loop_triangles.foreach_get('vertices',f.ravel())
    return v,f
def lattice(o):
    if o.type=='MESH':
        a,f=common(o.data,None)
    elif o.type=='CURVE':
        p=o.evaluated_get(deps)
        body=p.to_mesh()
        a,f=common(body,o.name)
        p.to_mesh_clear()
    else:return None
    if not len(a) or not len(f):return None
    q=np.asarray(o.matrix_world,dtype=np.float32)
    v=a@q[:3,:3].T+q[:3,3]
    assert np.isfinite(v).all()
    return (v.min(axis=0),v.max(axis=0),v,f,o.name)
@lru_cache(maxsize=112)
def bvh(i):
    _,_,v,f,_=objects[i]
    return BVHTree.FromPolygons(v.tolist(),f.tolist(),all_triangles=True)
def bounds(ids):
    return np.min([objects[i][0] for i in ids],axis=0),np.max([objects[i][1] for i in ids],axis=0)
def separate(a,b):
    return bool(np.any(a[0]>b[1]) or np.any(b[0]>a[1]))
def capture():
    result={};warn=[]
    booked=[]
    for n,items in assemblies:
        if not (n.startswith(('Fabric chair','Palisander console','Telephone','Keypad','Lamp','Track','Desk microphone'))):continue
        ids=[lookup[o.name] for o in items if o.name in lookup]
        booked.append((n,ids,bounds(ids)))
    for j,(n,ids,box) in enumerate(booked):
        for k,(r,js,other) in enumerate(booked[j+1:],j+1):
            if not n.startswith('Fabric chair') and not r.startswith('Fabric chair'):continue
            key='chair vs '+('chair' if n.startswith('Fabric chair') and r.startswith('Fabric chair') else r if n.startswith('Fabric chair') else n)
            result[key]=result.get(key,0)+1
            if separate(box,other):continue
            for a in ids:
                for b in js:
                    if separate(objects[a],objects[b]):continue
                    hits=bvh(a).overlap(bvh(b))
                    if hits:warn.append([j,k,objects[a][-1],objects[b][-1],len(hits)])
    return dict(pairs=result,warnings=warn)
def lens_clear(view,length):
    d=bpy.data.cameras.new('Witness')
    c=place(bpy.data.objects.new('Test',d));c.rotation_mode='QUATERNION'
    lo=np.stack([o[0] for o in objects])
    hi=np.stack([o[1] for o in objects])
    minimum=1000.;where=0;what=None
    for i in range(length):
        view(i,c)
        p=np.array(c.location)
        off=np.maximum(0,np.maximum(lo-p,p-hi))
        dd=np.linalg.norm(off,axis=1)
        for j in np.argsort(dd):
            if dd[j]>=minimum:break
            v,normal,ix,dist=bvh(int(j)).find_nearest(p.tolist())
            if dist is not None and dist<minimum:minimum=dist;what=objects[j][-1];where=i
    return dict(cameraNearestM=minimum,surface=what,frame=where,frames=length)
if __name__=='__main__':
    if args.shot=='gallery':
        import operations as unit
        meta=unit.install()
        view=unit.view;frames=195
    elif args.shot=='window':
        import porthole as unit
        unit.build()
        view=unit.pos;frames=144;meta=dict(clearance_mm=[14.5,22,22])
    elif args.shot=='pulse':
        import receiving as unit
        unit.install()
        view=unit.optical;frames=174;meta={}
    else:raise ValueError(args.shot)
    bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
    lookup={}
    for item in sc.objects:
        entry=lattice(item)
        if entry is not None:
            lookup[item.name]=len(objects);objects.append(entry)
    report=dict(shot=args.shot,meshes=len(objects),triangles=sum(len(x[3])for x in objects))
    if args.shot=='gallery':
        report.update(capture())
        report.update(stations=meta['stations'],active_displays=meta['active_displays'])
    if args.shot=='window':report.update(meta)
    report['camera']={args.shot:lens_clear(view,frames)}
    if args.shot in ('gallery','pulse'):
        args.shot='solution' if args.shot=='gallery' else 'registry'
        report['camera'][args.shot]=lens_clear(view,153 if args.shot=='solution' else 156)
    print(json.dumps(report)[:1800],flush=True)
    (P/'validation'/(args.tag+'.json')).write_text(json.dumps(report,indent=1),'utf8')
