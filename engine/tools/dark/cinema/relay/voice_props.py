"""Editable line station props. Same millimetre geometry as the hero desk.
Run with the Blender interpreter, --device CPU --shot voice --test 0.
Rigged speech equipment uses only elementary arithmetic drivers.
"""
from desk_props import section,node,param,attach,stats,base,points
from comms import *
from hashlib import sha256
import json
dest=base/'AresW-Voice.blend'
def graph(fc,p,prop,e):
    d=fc.driver
    d.type='SCRIPTED'
    v=d.variables.new();v.name='q';v.type='SINGLE_PROP'
    v.targets[0].id=p;v.targets[0].data_path='["'+prop+'"]'
    d.expression=e;stats['drivers']+=1
def check_drivers():
    count=0
    for own in tuple(bpy.data.objects)+tuple(bpy.data.shape_keys):
        if not own.animation_data:continue
        for fc in own.animation_data.drivers:
            assert fc.driver.is_simple_expression and fc.driver.is_valid,(own.name,fc.data_path)
            count+=1
    return count
def line():
    g=section('04  /  L4     ·     direct line')
    g['model']='L4'
    origin=node(g,'L4   /   hook switch')
    param(origin,'lift_mm',0,0,36,'Lift the handset from the cradle in millimetres.')
    h=node(g,'L4   /   handset',parent=origin)
    s=node(g,'L4   /   roller',parent=origin)
    graph(h.driver_add('location',2),origin,'lift_mm','.001*min(36,max(q,0))')
    graph(s.driver_add('location',2),origin,'lift_mm','.001*min(5.3,max(q,0))')
    rig={name:Parts('L4 / '+name) for name in ('handle','switch','lead')}
    b=Parts('L4 / cradle');labels=Print()
    basephone(b,(0,0,0),0,labels,rig)
    labels.finish()
    attach(b.finish(False),g,origin)
    for p,name in ((h,'handle'),(s,'switch'),(origin,'lead')):attach(rig[name].finish(False),g,p)
    lead=rig['lead'].objects[0]
    assert len(lead.data.splines)==1 and len(lead.data.splines[0].points)>600
    lead.name='L4   /   coiled cord'
    lead.shape_key_add(name='Docked',from_mix=False)
    openkey=lead.shape_key_add(name='Pickup',from_mix=False)
    for i in range(30):
        u=i/30
        openkey.data[i].co.z+=.036*(1.-u)**2*(1.+2*u)
    graph(openkey.driver_add('value'),origin,'lift_mm','min(36,max(q,0))/36')
    return origin
def monitor():
    g=section('05  /  V1     ·     voice loop')
    g['model']='V1'
    origin=node(g,'V1   /   microphone',(-.302,.012,.369))
    origin.rotation_euler[2]=.7854
    param(origin,'angle_deg',0,-15,32,'Raise the microphone about its side pivot in degrees.')
    b=Parts('V1 / earphone')
    pivot=(0.,-.12,-.137)
    h=node(g,'V1   /   hinge',pivot,origin)
    a=Parts('V1 / gooseneck')
    commset(b,True,a.local(-np.asarray(pivot,dtype=np.float32)))
    attach(b.finish(False),g,origin)
    attach(a.finish(False),g,h)
    graph(h.driver_add('rotation_euler',1),origin,'angle_deg','.017453292519943295*max(-15,min(32,q))')
    return origin
def mike():
    g=section('06  /  P1     ·     push to talk');g['model']='P1'
    origin=node(g,'P1   /   table stand',(.169,.077,0))
    b=Parts('P1 / floor microphone');labels=Print()
    deskmic(b,(0,0,0))
    labels.rub.ink_on(b,'PTT',(0,-.0221,.02872),.011,.0059,X,Y)
    for s in (-1,1):
        for w in (-1,1):b.nut((s*.02641,w*.038,.022367),Z,.001692,steel,.000608,True,16)
    b.cable(bezier4((.0,.039,.012),(.0,.097,.006),(-.02,.173,.0024),(.032,.259,.016)),.001974,silicone)
    labels.finish()
    attach(b.finish(False),g,origin)
    return origin
def pack():
    sc.name='AresW   /   voice loop'
    sc.unit_settings.system='METRIC';sc.unit_settings.length_unit='MILLIMETERS'
    sc.unit_settings.scale_length=1.
    origin=line();monitor();mike()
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
    bpy.context.view_layer.objects.active=origin
    origin.select_set(True)
    for win in bpy.data.screens:
        for a in win.areas:
            if a.type=='VIEW_3D':
                q=a.spaces.active
                q.clip_start=.00009;q.clip_end=130.
                q.region_3d.view_location=(-.064,.022,.198)
                q.region_3d.view_distance=1.028
                q.region_3d.view_rotation=Euler((1.14,0,.341),'XYZ').to_quaternion()
                q.overlay.show_floor=False;q.overlay.show_extras=False
                q.shading.color_type='MATERIAL'
    readme=bpy.data.texts.new('README')
    readme.write('ARES W    /    voice line station\n\n'
        'Append the L4, V1 and P1 collections separately into your set.\n'
        'Select L4 / hook switch and adjust lift_mm from 0 to 36.\n'
        'The suspended lead follows the receiver. The switch opens at 5.3 mm.\n'
        'V1 / microphone carries angle_deg (-15 to 32 degrees). The center of\n'
        'rotation is the port on the outside of the moving earpiece.\n'
        'P1 is the static desk microphone. No scripts or external paths needed.\n'
        'These are virtual props in a loose cable pose. No electronics are emulated.\n')
    sc.cycles.samples=96;sc.cycles.device='CPU';sc.cycles.denoiser='OPENIMAGEDENOISE'
    sc.render.use_motion_blur=False
    bpy.context.view_layer.update()
    bpy.context.scene.frame_set(1)
    assert check_drivers()==stats['drivers']==4
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,check_existing=False,relative_remap=False)
def test():
    bpy.ops.wm.open_mainfile(filepath=str(dest),load_ui=False,use_scripts=False)
    lookup=bpy.data.objects
    a=lookup['L4   /   hook switch'];h=lookup['L4   /   handset'];s=lookup['L4   /   roller']
    switch=lookup['V1   /   microphone'];boom=lookup['V1   /   hinge']
    cord=lookup['L4   /   coiled cord']
    bpy.context.view_layer.update()
    measurements=[]
    for i,(value,angle) in enumerate([(0.,0.),(1.,-15.),(5.3,12.),(8.,29.),(36.,32.),(0.,0.)]):
        a['lift_mm']=value;switch['angle_deg']=angle
        a.update_tag();switch.update_tag()
        bpy.context.scene.frame_set(i+1)
        bpy.context.view_layer.update()
        movement=cord.data.shape_keys.key_blocks['Pickup'].value*36
        # Evaluated Curve.data still exposes the control cage in Blender 4.3.
        # Inspect the actual ring of vertices of the rendered bevel instead.
        evaluated=cord.evaluated_get(bpy.context.evaluated_depsgraph_get())
        body=evaluated.to_mesh()
        coords=np.empty((len(body.vertices),3),dtype=np.float32)
        body.vertices.foreach_get('co',coords.ravel())
        evaluated.to_mesh_clear()
        ring=4+2*cord.data.bevel_resolution
        if not i:
            rest=points(cord)
            def find_end(p):
                ids=np.where(np.abs(np.linalg.norm(coords-p,axis=1)-cord.data.bevel_depth)<.0000004)[0]
                # Include the cap duplicate when checking a split end.
                assert len(ids)>=ring and len(ids)%ring==0,(len(ids),ring)
                return ids
            first_ids=find_end(rest[0])
            last_ids=find_end(rest[-1])
        first=coords[first_ids].astype(float).mean(axis=0)
        end=coords[last_ids].astype(float).mean(axis=0)
        delta=float(first[2]*1000)
        if not i:start=delta;stop=float(end[2])
        vals=[value,h.location.z*1000,s.location.z*1000,movement,delta-start,float(end[2]-stop)*1000,angle,math.degrees(boom.rotation_euler.y)]
        assert np.allclose(vals,[value,value,min(value,5.3),value,value,0.,angle,angle],atol=.000053),vals
        measurements.append([round(x,5) for x in vals])
    count=check_drivers()
    assert count==4
    packs=0
    for im in bpy.data.images:
        if im.users and im.type=='IMAGE' and im.source=='FILE':
            assert im.packed_file and im.filepath.replace(chr(92),'/').startswith('//maps/'),(im.name,im.filepath)
            packs+=1
    assert packs>4 and len([g for g in bpy.data.collections if g.asset_data])==3
    info={'sha256':sha256(dest.read_bytes()).hexdigest(),'bytes':dest.stat().st_size,'assets':3,
          'scripts':False,'nodes':len(bpy.data.objects),'simpleDrivers':count,'packed':packs,
          'columns':['input_mm','receiver_mm','roller_mm','cord_key_mm','cord_first_mm','cord_end_mm','input_deg','boom_deg'],
          'positions':measurements}
    print('REOPEN',info,flush=True)
    (base/'voice.json').write_text(json.dumps(info,indent=1),'utf-8')
if __name__=='__main__':
    pack()
    test()
    bpy.ops.wm.read_factory_settings(use_empty=True)
