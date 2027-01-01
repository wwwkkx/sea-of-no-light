"""Check selected clearance pairs in the actual camera geometry with modifiers applied.
Contacts which form one assembly are deliberately outside each clearance set.
"""
from filmset import *
from mathutils.bvhtree import BVHTree
from collections import Counter
import itertools
def verify(groups, pairs, view, length, label):
    bpy.context.view_layer.update()
    graph=bpy.context.evaluated_depsgraph_get()
    solids={};els={};warnings=[]
    for key,prefixes in groups.items():
        solids[key]=[]
        for o in sc.objects:
            if o.name.split('.')[0] not in prefixes:continue
            ev=o.evaluated_get(graph)
            mesh=ev.to_mesh()
            if not mesh:continue
            mesh.calc_loop_triangles()
            a=np.empty((len(mesh.vertices),3),np.float32)
            mesh.vertices.foreach_get("co",a.ravel())
            q=np.array(ev.matrix_world,dtype='f')
            a=a@q[:3,:3].T+q[:3,3]
            ix=np.empty((len(mesh.loop_triangles),3),np.int32)
            mesh.loop_triangles.foreach_get("vertices",ix.ravel())
            lo=a.min(axis=0);hi=a.max(axis=0)
            ev.to_mesh_clear()
            solids[key].append((o.name,lo,hi,a,ix))
        assert solids[key],key
    def bvh(s):
        nm,_,_,a,ix=s
        if nm not in els:els[nm]=BVHTree.FromPolygons(a.tolist(),ix.tolist(),all_triangles=True)
        return els[nm]
    summary=dict(label=label,meshes={k:len(v) for k,v in solids.items()},tested={},clashes=[])
    print('Meshes',summary['meshes'])
    for l,r in pairs:
        hits=[];n=0
        for a in solids[l]:
            for b in solids[r]:
                n+=1
                if (a[1]>b[2]).any() or (b[1]>a[2]).any():continue
                collision=bvh(a).overlap(bvh(b))
                if collision:hits.append((a[0],b[0],len(collision)))
        summary['tested'][l+' vs '+r]=n;summary['clashes']+=hits
        if hits:print('Review',l,r,hits[:9],len(hits),flush=True)
    camdata=bpy.data.cameras.new('Lens check')
    cam=place(bpy.data.objects.new('Lens check',camdata));cam.rotation_mode='QUATERNION'
    dist=1e4
    for idx in range(length):
        view(idx,cam)
        for k in solids:
            for name,lo,hi,a,ix in solids[k]:
                box=np.maximum(0.,np.maximum(cam.location[:]-hi,lo-cam.location[:]))
                dist=min(dist,float(np.linalg.norm(box)))
    summary['frames']=length;summary['nearestCameraToBoxMetres']=dist
    print('Total',sum(summary['tested'].values()),'clearance candidates,',len(summary['clashes']),'overlaps, closest camera to bounds',round(dist,4))
    (P/'validation'/(label+'.json')).write_text(json.dumps(summary,indent=2),'utf8')
    if summary['clashes'] or dist<.016:raise RuntimeError('Clearance review needed')
if __name__=='__main__' and args.shot=='suit':
    import flightgear as f
    f.chest();f.life_support();f.neck();f.helmet();f.locker()
    groups={
        'visor':['Optical dome'],'ear':['Foam earpad','Earcup cushion','Rolled occipital liner','Downlead','Helmet bay'],
        'shell':['Aft moulding','Front quarter','Dome','Chin yoke'],
        'neck':['Bayonet ring','Lock saddle','Cam release lever','Formed gasket','Neck dam'],
        'harness':['Integrated recovery harness','Extraction handhold'],'bib':['Flight inventory','Badge binding'],
        'slider':['Slider','Bail','Pull bar','Slider rocker','Braided zip leash','Zip stitching','Piping'],
        'port':['Clamped seal','Service coupling','Sealed boot'],'vent':['Vent hose','Convoluted fabric hose'],
        'arm':['Sleeve pressure cover','Shaped shoulder reinforcement'],
        'restraint':['Integrated recovery harness','Band keeper','Friction roller','Pull ring shank','Bar tack','Harness stitching'],
        'store':['Sleeve stowage bellows','Pocket facing','Zip runner','Sleeve loop field','Tool pouch','Crew identification band','Zip chain'],
        'bay':['Partition','C channel','Lamp guard','Service light housing','Accessory rail','Maintenance strip'],
        'jacket':['Pressure garment outer cover'],'cable':['Cable loom'],
        'cam':['Pivot axle','Capstan','Latch foot','Latch','Release cam','Hook return','Safety latch lock','Striker pin','Striker back','Striker guide']}
    pairs=[('visor',k) for k in ['ear','shell','arm','cam','cable','neck']]+[('cable',k) for k in ['shell','arm','neck','harness','vent']]+[
      ('neck','harness'),('neck','jacket'),('neck','slider'),('neck','arm'),('neck','port'),
      ('vent','bib'),('vent','harness'),('vent','jacket'),('vent','arm'),('vent','slider'),
      ('port','bib'),('port','harness'),('port','slider'),('bib','jacket'),('slider','bib'),
      ('slider','jacket'),('harness','bib'),('arm','port'),('arm','shell'),('arm','bay'),('store','bay'),
      ('arm','restraint'),('store','restraint'),('restraint','port'),('restraint','bib'),('store','vent'),('store','harness'),('store','cam'),('store','port'),('store','jacket'),('store','cable')]
    # Probe the overlap at the hidden return of the sleeve, all the way
    # around the shoulder. The two materials should overlap here. No hole
    # should remain at the rear even when photographed from the other side.
    cover=next(o for o in sc.objects if o.name=='Pressure garment outer cover')
    torso=BVHTree.FromPolygons([tuple(v.co) for v in cover.data.vertices],
        [tuple(p.vertices) for p in cover.data.polygons])
    inside={}
    for ob in sc.objects:
        if not ob.name.startswith(('Sleeve pressure cover','Shaped shoulder reinforcement')):continue
        points=213 if ob.name.startswith('Sleeve pressure') else 187
        overlap=[]
        for x in list(ob.data.vertices)[-points:]:
            p=x.co;d=Vector((p.x,p.y,0.))
            hit,normal,index,dist=torso.ray_cast(Vector((0,0,p.z)),d.normalized(),.65)
            assert hit is not None
            overlap.append(round(1000.*(dist-d.length),4))
        inside[ob.name]=[points,min(overlap),max(overlap)]
    print('Crown returns mm',inside,flush=True)
    verify(groups,pairs,f.lens,186,args.tag)
    assert len(inside)==4
    record=P/'validation'/(args.tag+'.json')
    data=json.loads(record.read_text('utf8'))
    data['crownReturnCountMinMaxMM']=inside
    record.write_text(json.dumps(data,indent=2),'utf8')
    assert min(v[1] for v in inside.values())>.25,inside
