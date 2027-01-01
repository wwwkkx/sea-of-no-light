"""Publish a portable metric M3 prop from the tested, packed Blender collection.
Y is up. The encoder shaft is a separate local-X pivot and the two button
motions are relative morphs; leave the mark and USB lead independently editable.
"""
import json,hashlib,os,struct,sys
from pathlib import Path
from collections import defaultdict
import numpy as np
import bpy
P=Path(os.environ['SOL_FEATURE'])/'props'
src=P/'AresW-Console.blend'
dst=P/'AresW-M3.glb'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
report=json.loads((P/'mechanical.json').read_text('utf-8'))
assert sha(src)==report['hash'] and report['mouse']==['left','right','middle','wheel_detents']
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
sc=bpy.context.scene
mouse=next(o for o in sc.objects if 'wheel_detents'in o)
assert all(not float(mouse[k]) for k in report['mouse'])
graph=bpy.context.evaluated_depsgraph_get()
def array(seq,attr,n,k='f'):
    v=np.empty((len(seq),n),dtype=k)
    seq.foreach_get(attr,v.ravel())
    return v
def xyz(a):return a[:,[0,2,1]]*np.float32((1,1,-1))
hub=np.float32([0,.02671,-.02465])
g=dict(asset=dict(version='2.0',generator='AresW / The Far Shore'),scene=0,
 scenes=[dict(name='AresW M3',nodes=[0])],
 nodes=[dict(name='M3',children=[],extras=dict(units='metres',switch_travel_mm=.783,
      wheel_travel_mm=.74,detents=24,counts_per_inch=1000))],
 meshes=[],materials=[],bufferViews=[],accessors=[])
storage=bytearray()
def put(seq,x=False,extent=False):
    a=np.ascontiguousarray(seq,dtype='<u4' if x else '<f4')
    assert len(a) and np.isfinite(a).all()
    v=dict(buffer=0,byteOffset=len(storage),byteLength=a.nbytes,target=34963 if x else 34962)
    item=dict(bufferView=len(g['bufferViews']),componentType=5125 if x else 5126,count=len(a),type='SCALAR' if x else 'VEC3')
    if extent:item.update(min=a.min(0).tolist(),max=a.max(0).tolist())
    g['accessors'].append(item);g['bufferViews'].append(v);storage.extend(a.tobytes())
    return len(g['accessors'])-1
materials={}
def pbr(m):
    if m.name in materials:return materials[m.name]
    b=m.node_tree.nodes.get('Principled BSDF')
    color=list(b.inputs['Base Color'].default_value)
    rough=float(b.inputs['Roughness'].default_value)
    metal=float(b.inputs['Metallic'].default_value)
    spec=dict(baseColorFactor=color,metallicFactor=metal,roughnessFactor=rough)
    j=len(g['materials'])
    g['materials'].append(dict(name=m.name, doubleSided=True,pbrMetallicRoughness=spec))
    materials[m.name]=j
    return j
# Transform into local glTF coordinates. Keep the actual split normals where
# rounded shoulder, split line and flats meet. Only weld equal attribute tuples.
prims=defaultdict(list);bounds=[];counts=defaultdict(int)
for o in sorted(mouse.children,key=lambda x:x.name):
    z=o.evaluated_get(graph)
    assert np.max(np.abs(np.array(z.matrix_local)-np.eye(4)))<1e-7
    m=z.to_mesh()
    m.calc_loop_triangles()
    mtl=m.materials[0]
    pos=xyz(array(m.vertices,'co',3))
    loop=array(m.loop_triangles,'loops',3,'i')
    v=array(m.loop_triangles,'vertices',3,'i')
    nml=xyz(array(m.corner_normals,'vector',3))
    d=pos[v]
    normal=np.cross(d[:,1]-d[:,0],d[:,2]-d[:,0])
    keep=np.linalg.norm(normal,axis=1)>2e-15
    v=v[keep];loop=loop[keep]
    mix={}
    for prop in ('left','right','middle'):
        ap=o.data.shape_keys
        mix[prop]=(xyz(array(ap.key_blocks[prop].data,'co',3))-pos if ap and prop in ap.key_blocks else np.zeros_like(pos))
    groups=np.zeros(len(v),np.int32)
    mov=lambda k:np.max(np.abs(mix[k][v]),axis=(1,2))>2e-9
    groups[mov('left')|mov('right')]=1
    groups[mov('middle')]=2
    groups[pos[v][:,:,0].min(axis=1)>.18]=3
    if mtl.name=='Patch cord':groups[:]=3
    if mtl.name=='Rack rails' and o.type=='CURVE':groups[:]=4
    for k in sorted(set(groups)):
        key=['Body','Buttons','Wheel','USB','Emblem'][int(k)]
        pick=groups==k
        ix=v[pick].ravel()
        a=pos[ix]
        if key!='USB':bounds.append(a)
        if k==2:
            assert np.max(np.abs(mix['middle'][ix]-np.float32((0.,-.00074,0.))))<1e-7
            a=a-hub
        nn=nml[loop[pick].ravel()]
        tiny=np.linalg.norm(nn,axis=1)<.5
        if np.any(tiny):nn[tiny]=np.repeat(normal[keep][pick],3,axis=0)[tiny]
        nn/=np.linalg.norm(nn,axis=1)[:,None]
        data=[a,nn]
        if k==1:data.extend((mix['left'][ix],mix['right'][ix]))
        table,ind=np.unique(np.column_stack(data),axis=0,return_inverse=True)
        ind=ind.ravel()
        prim=dict(attributes=dict(POSITION=put(table[:,:3],extent=True),NORMAL=put(table[:,3:6])),
                  indices=put(ind,True),material=pbr(mtl))
        if k==1:prim['targets']=[dict(POSITION=put(table[:,i:i+3],extent=True)) for i in (6,9)]
        prims[key].append(prim);counts[key]+=int(len(ind)//3)
    z.to_mesh_clear()
for key in ('Body','Buttons','Wheel','USB','Emblem'):
    name='M3_'+key
    m=dict(name=name,primitives=prims[key]);node=dict(name=name,mesh=len(g['meshes']))
    assert prims[key]
    if key=='Buttons':m.update(weights=[0.,0.],extras=dict(targetNames=['Left','Right']))
    if key=='Wheel':
        node.update(translation=hub.tolist(),extras=dict(local_axis='X',degrees_per_detent=15,press_y=-.00074))
    g['meshes'].append(m);g['nodes'][0]['children'].append(len(g['nodes']));g['nodes'].append(node)
g['buffers']=[dict(byteLength=len(storage))]
raw=json.dumps(g,ensure_ascii=False,separators=(',',':'),allow_nan=False).encode('utf8')
raw+=b' '*(-len(raw)%4)
assert len(storage)%4==0
with dst.open('wb') as f:
    f.write(struct.pack('<4sII',b'glTF',2,28+len(raw)+len(storage)))
    for tag,s in [(b'JSON',raw),(b'BIN\0',storage)]:f.write(struct.pack('<I4s',len(s),tag));f.write(s)
B=np.concatenate(bounds)*1e3
lo=B.min(0);hi=B.max(0)
assert 61.5<hi[0]-lo[0]<64 and 37.8<hi[1]<39.2 and lo[1]>-.1 and 119.<hi[2]-lo[2]<121.0
meta=dict(filename=dst.name,bytes=dst.stat().st_size,sha256=sha(dst),source=sha(src),bounds_without_cable_mm=[lo.tolist(),hi.tolist()],
          triangles=counts,materials=len(g['materials']),nodes=[n['name']for n in g['nodes']])
(P/'mouse.json').write_text(json.dumps(meta,indent=1),'utf8')
print('Portable mouse',meta,flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
