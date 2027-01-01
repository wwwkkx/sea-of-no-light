"""Editable, packed set-props file. Dimensions and the visual models are shared
with the static film instances. Plain Blender drivers, no script auto-run."""
from switchgear import *
from mathutils import Matrix,Euler
from collections import Counter
import json
from pathlib import Path
import os
from console_controls import BREAK,TOTAL
base=P/'props'
base.mkdir(exist_ok=True,parents=True)
stats=Counter()
def section(label):
    c=bpy.data.collections.new(label)
    sc.collection.children.link(c)
    return c
def node(group,name,pos=(0,0,0),parent=None):
    ob=bpy.data.objects.new(name,None)
    group.objects.link(ob)
    ob.parent=parent
    ob.location=pos
    ob.empty_display_type='CIRCLE';ob.empty_display_size=.007
    ob.show_in_front=True
    return ob
def param(ob,key,default,low,high,note):
    ob[key]=float(default)
    ob.id_properties_ui(key).update(min=float(low),max=float(high),default=float(default),description=note)
    ob.property_overridable_library_set('["'+key+'"]',True)
def drive(d,key,ob,prop,text):
    f=d.driver_add(key)
    dr=f.driver;dr.type='SCRIPTED'
    v=dr.variables.new();v.name='u';v.type='SINGLE_PROP'
    v.targets[0].id=ob;v.targets[0].data_path='["'+prop+'"]'
    if 'return_phase' in text:
        q=dr.variables.new();q.name='return_phase';q.type='SINGLE_PROP'
        q.targets[0].id=ob;q.targets[0].data_path='["returning"]'
    dr.expression=text
    stats['drivers']+=1
def attach(part,group,parent):
    for o in part.objects:
        group.objects.link(o);o.parent=parent
        stats[o.type]+=1
        if o.type=='MESH':stats['vertices']+=len(o.data.vertices)
def points(o):
    if o.type=='MESH':
        v=np.empty(len(o.data.vertices)*3,dtype='f4')
        o.data.vertices.foreach_get('co',v)
        return v.reshape(-1,3)
    return np.array([p.co[:3] for spline in o.data.splines for p in spline.points],dtype='f4')
def mimic(a,b,prop,target,fn,driveonly=None):
    assert len(a.objects)==len(b.objects)
    for o,q in zip(a.objects,b.objects):
        assert o.type==q.type and o.data.materials[0]==q.data.materials[0]
        v=points(o);w=points(q)
        assert v.shape==w.shape,(o.name,v.shape,w.shape)
        use=w-v
        if np.max(np.abs(use))>1.e-7:
            if not o.data.shape_keys:o.shape_key_add(name='Rest',from_mix=False)
            key=o.shape_key_add(name=prop,from_mix=False)
            assert len(key.data)==len(v),(o.name,len(key.data),len(v))
            if o.type=='MESH':key.data.foreach_set('co',w.ravel())
            else:
                for p,t in zip(key.data,w):p.co=t
            expression=fn
            if prop=='travel_mm' and o.data.materials[0]==brass:
                expression='min(1,max(0,(u-1.14+0.38*return_phase)/0.86))'
                stats['crosspoints']+=1
            if prop=='travel_mm' and o.type=='CURVE' and o.data.materials[0]==springSteel:
                stats['springs']+=1
            drive(key,'value',target,prop,expression)
            stats['shape_keys']+=1
        data=q.data
        bpy.data.objects.remove(q,do_unlink=True)
        if not data.users:(bpy.data.meshes if o.type=='MESH' else bpy.data.curves).remove(data)
def keyboard():
    group=section('01  /  D-104     ·     19.05 mm')
    origin=node(group,'D-104   /   board origin');origin.empty_display_size=.018
    origin['key_pitch_mm']=float(PITCH);origin['switches']=104
    group['model']='D-104'
    board=Board(True);uv,material,wall=letters(True,True)
    slope=math.atan(2.071/55.)
    b=Parts('D-104 / base')
    t=b.local(M(0,0,2.642),rx(slope))
    outline(t,board,True,True,False)
    # A short replaceable service lead with two overmoulded plugs.
    initial=t.pt(M(25.4,96.7,12.18))
    path=bezier4(initial,M(25.4,204,22),M(-114,148,2.43),M(-150,190,2.43),45)
    path+=bezier4(path[-1],M(-241,300,2.44),M(50.7,310,2.5),M(171.41,276,3.662),84)[1:]
    b.cable(path,.001926,wire)
    tip=b.local(path[-1],rz(-.276))
    pad(tip,(11,0,0),(23,16.28,7.12),polymer,1.133,n=3)
    pad(tip,(28.44,0,0),(12.3,11.997,4.535),rail,.487,n=3)
    for s in (-1,1):pad(tip,(28.553,2.803*s,2.281),(2.477,1.874,.079),hole,.063)
    attach(b.finish(False),group,origin)
    for k in board.keys:
        tag='K%03d   •   '%k.hid+(k.label.replace('\n',' ') or 'Space')
        loc=M(0,0,2.642)+rx(slope)@M(k.x,k.y,0)
        root=node(group,tag,loc,origin);root.rotation_euler[0]=slope
        root.empty_display_size=.0057
        root['HID_Page_07']=k.hid;root['make_mm']=MAKE;root['release_mm']=BREAK
        root['span_mm']=list(k.span)
        param(root,'travel_mm',0.,0.,4.,'Physical switch travel, closes at 2 mm')
        param(root,'returning',0.,0.,1.,'0 = downstroke, 1 = spring return after closure. Break at 1.62 mm')
        def build(depth):
            g=Parts(tag)
            switch(g,g,k,depth,True)
            cap(g,k,material,wall[k.color],uv[k.hid],depth)
            return g.finish(False)
        state=build(0)
        mimic(state,build(4),'travel_mm',root,'0.25*u')
        attach(state,group,root)
        stats['keys']+=1
    assert stats['keys']==stats['crosspoints']==stats['springs']==104,stats
    return origin
def mouse():
    group=section('02  /  M3     ·     cabled optical mouse')
    group['model']='M3'
    anchor=node(group,'M3   /   buttons, encoder',(.331,0,0))
    def build(p=(0.,0.,0.),w=0.):
        g=Parts('M3')
        make_mouse(g,False,p,w)
        return g.finish(False)
    state=build()
    for j,prop in enumerate(['left','right','middle']):
        param(anchor,prop,0,0,1,'Proportional button position')
        mimic(state,build(tuple(float(k==j) for k in range(3))),prop,anchor,'u')
    # Short rotations between adjacent tread ridges. Half pitch / interval
    # keeps the radial chord error of the tread under 21 micrometres.
    param(anchor,'wheel_detents',0.,-240.,240.,'24 detents / revolution')
    mimic(state,build(w=pi/24),'wheel_detents',anchor,'(u*2)-floor(u*2)')
    attach(state,group,anchor)
    return anchor
def articulated_light():
    group=section('03  /  T4     ·     task light')
    group['model']='T4'
    origin=node(group,'T4   /   dimmer',(.352,.336,0))
    param(origin,'power',.77,0,1,'Calibrated relative intensity')
    b=Parts('T4');p,v=globe_lamp(b,True)
    lead=bezier4(M(-19.,175,2.89),M(-19.,324,2.67),M(-407,293,2.65),M(-414,123,5.42),105)
    b.cable(lead,.00263,wire,False,3)
    t=b.local(lead[-1],rz(-.042))
    for i in range(6):shaft(t,(0,-i*1.83,0),(0,-i*1.83-1.74,0),3.19+.117*i,polymer,24,.279)
    shaft(t,(0,-9,0),(0,-36,0),5.384,polymer,36,.966)
    for i in range(4):seal(t,(0,-19.-i*3.72,0),Y,5.233,.278,gun,34,8)
    shaft(t,(0,-36,0),(0,-47.9,0),2.751,rail,38,.162)
    shaft(t,(0,-47.79,0),(0,-47.96,0),1.169,hole,29,.047)
    attach(b.finish(False),group,origin)
    data=bpy.data.lights.new('T4 / source','AREA');data.shape='DISK';data.size=.114
    data.color=(1.,.655,.413);data.energy=3.3
    lamp=bpy.data.objects.new('T4   /   lamp',data)
    group.objects.link(lamp);lamp.location=p;lamp.parent=origin
    lamp.rotation_euler=Vector(v).to_track_quat('-Z','Y').to_euler()
    lamp.visible_glossy=False
    drive(data,'energy',origin,'power','u*4.4')
    drive(milk.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'],'default_value',origin,'power','u*5.3')
    return origin
def pack():
    sc.unit_settings.system='METRIC';sc.unit_settings.length_unit='MILLIMETERS'
    sc.unit_settings.scale_length=1.
    sc.world.color=(.231,.243,.269)
    sc.name='AresW   /   practicals'
    d=keyboard();m=mouse();l=articulated_light()
    # Prune unreferenced shader libraries before packing. Every image is
    # contained in this file and receives a portable relative source name.
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    for im in list(bpy.data.images):
        if im.type=='IMAGE' and im.source=='FILE' and im.users:
            disk=Path(im.filepath)
            raw=disk.read_bytes()
            im.filepath_raw='//maps/'+disk.name
            im.pack(data=raw,data_len=len(raw))
            assert im.packed_file and len(im.packed_file.data)==len(raw)
            for part in im.packed_files:
                if not part.is_property_readonly('filepath'):part.filepath=im.filepath_raw
            stats['images']+=1
    for n in bpy.data.collections:
        if 'model' in n:n.asset_mark()
    for o in sc.objects:o.select_set(False)
    bpy.context.view_layer.objects.active=m
    m.select_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                q=area.spaces.active
                q.clip_start=.00009;q.clip_end=230.
                q.region_3d.view_location=(.187,.051,.087)
                q.region_3d.view_distance=.997
                q.region_3d.view_rotation=Euler((.87,0,.421),'XYZ').to_quaternion()
                q.overlay.show_floor=False;q.overlay.show_extras=False
                q.shading.color_type='MATERIAL'
    text=bpy.data.texts.new('README')
    text.write('AresW   |   practicals from The Far Shore\n\n'
        'Native metric scene. No external scripts or fonts are required to open the assembly.\n'
        'Append one collection at a time: 01 / D-104, 02 / M3, or 03 / T4.\n'
        'Select a Kxxx control in the Outliner. Under Object > Custom Properties,\n'
        'animate travel_mm between 0 and 4. xxx is the decimal USB HID Page 07 usage.\n'
        'At 2 mm the contacts meet. Set returning to 1 at bottom-out for the 1.62 mm release.\n'
        'At rest reset returning to 0. The two tracks match at both ends.\n'
        'M3 exposes left, middle, right and wheel_detents. T4 exposes power.\n'
        'The cables are in a loose prop pose. Import paths may be changed for a new desk.\n'
        'The scene is for film and visualisation, not fabrication or live computer input.\n')
    sc.cycles.samples=128;sc.cycles.device='CPU'
    sc.cycles.denoiser='OPENIMAGEDENOISE'
    sc.render.use_motion_blur=False
    bpy.context.view_layer.update()
    target=base/'AresW-Console.blend'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(target),compress=True,check_existing=False,relative_remap=False)
    stats['size']=target.stat().st_size
    print('ASSETS',stats,flush=True)
    (base/'props.json').write_text(json.dumps(stats,indent=1),'utf-8')
if __name__=='__main__':
    pack()
    bpy.ops.wm.read_factory_settings(use_empty=True)
