"""Small neutral-light proofs from the packed asset file. No external assets."""
from pathlib import Path
import os,sys,math,bpy
from mathutils import Vector
P=Path(os.environ['SOL_FEATURE'])
bpy.ops.wm.open_mainfile(filepath=str(P/'props'/'AresW-Console.blend'),load_ui=False,use_scripts=False)
sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.device='CPU'
sc.render.threads_mode='FIXED';sc.render.threads=2;sc.cycles.samples=6;sc.cycles.max_bounces=3
sc.world.color=(.161,.166,.179)
sc.render.resolution_x=1200;sc.render.resolution_y=700;sc.render.resolution_percentage=100
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=97
sc.view_settings.exposure=-.137
bpy.ops.mesh.primitive_plane_add(size=4,location=(0,0,-.00037))
o=bpy.context.active_object
m=bpy.data.materials.new('Solid gray');m.use_nodes=True
m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.23,.21,.18,1)
o.data.materials.append(m)
def obj(item,src,target):
    o=bpy.data.objects.new('Session',item)
    sc.collection.objects.link(o)
    view(o,src,target)
    return o
def view(o,src,target):
    o.location=src
    o.rotation_euler=(Vector(target)-Vector(src)).to_track_quat('-Z','Y').to_euler()
for src,pw,w,h,rgb in [((-.41,-.26,.66),9.,.31,.794,(1.,.926,.887)),((.485,.423,.73),12.,.56,.103,(.824,.873,1.)),((1.1,-.343,.41),5.2,.077,.739,(.945,.979,1.))]:
    lt=bpy.data.lights.new('Softbox','AREA');lt.energy=pw;lt.shape='RECTANGLE';lt.size=w;lt.size_y=h;lt.color=rgb
    obj(lt,src,(.073,.011,.112))
cam=bpy.data.cameras.new('QA');cam.lens=60;cam.clip_start=.0002
eye=obj(cam,(0.,-.551,.57),(0.,0.,.02));sc.camera=eye
for name,data in [('keyboard',((.177,-.429,.749),(0.,0.,.019))),('mouse',((.535,.167,.246),(.331,.003,.017))),('lamp',((.143,-1.083,.697),(.296,.341,.225)))]:
    if sys.argv[1:] and name not in sys.argv[1:]:continue
    view(eye,*data);sc.render.filepath=str(P/'tests'/('detail-'+name+'.jpg'))
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
