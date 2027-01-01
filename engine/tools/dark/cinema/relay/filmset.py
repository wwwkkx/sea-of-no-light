"""AresW insert photography. Common optical stage and metre-based construction tools.
Cycles, +Z up. Static sets with lens, focus, shutter and instrument animation.
"""
from pathlib import Path
import os,sys,math,time,argparse,hashlib,json,subprocess as sp
from math import cos,sin,pi,sqrt,radians,atan2,exp
import numpy as np
from PIL import Image,ImageDraw,ImageFont
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE.parent/'signal'),str(HERE.parent)]
from instruments import font,P,rng
from cooling import Pacing
from shutil import disk_usage

import bpy
from mathutils import Euler,Vector,Quaternion,Matrix

ap=argparse.ArgumentParser()
ap.add_argument('--width',type=int,default=3840)
ap.add_argument('--spp',type=int,default=8)
ap.add_argument('--test',type=int,nargs='+')
ap.add_argument('--device',choices=['CPU','CUDA','OPTIX'],default='OPTIX')
ap.add_argument('--threads',type=int,default=6)
ap.add_argument('--tag',default='tailor02')
ap.add_argument('--first',type=int,default=0)
ap.add_argument('--end',type=int,default=8000)
ap.add_argument('--stills',action='store_true')
ap.add_argument('--denoise',choices=['OPENIMAGEDENOISE','OPTIX'],default='OPTIX')
ap.add_argument('--shot',required=True)
ap.add_argument('--pause',type=float,default=.24)
ap.add_argument('--suffix',default='')
ap.add_argument('--still',action="store_true")
ap.add_argument('--floor',type=float,default=37.)
ap.add_argument('--no-blur',action='store_true')
args=ap.parse_args()
if not args.test and args.width!=3840:raise ValueError('Only native UHD exposures can be put on the negative')
work=P/'stores'/args.shot
work.mkdir(exist_ok=True,parents=True)
if args.shot=='window' and not args.test:
    sphere=P/'stores'/'earth'
    assert (sphere/'timeline.json').is_file()
    assert all((sphere/f'map-{k:04d}.png').is_file() for k in range(1,145))
T0=time.perf_counter()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene;coll=sc.collection
sc.render.engine='CYCLES'
sc.render.threads_mode='FIXED';sc.render.threads=args.threads
sc.cycles.use_animated_seed=False
sc.render.dither_intensity=.85

if args.device!='CPU':
    cp=bpy.context.preferences.addons['cycles'].preferences
    cp.compute_device_type=args.device
    cp.refresh_devices()
    devices=0
    for d in cp.devices:
        d.use=d.type==args.device
        if d.use:devices+=1
    assert devices>0
    sc.cycles.device='GPU'
    import _cycles
    print('Render device',sc.cycles.device,[(d.name,d.type,d.use) for d in cp.devices],flush=True)
    assert _cycles.set_device_override(args.device)
    if hasattr(sc.cycles,'denoising_use_gpu'):sc.cycles.denoising_use_gpu=True
sc.cycles.samples=args.spp
sc.cycles.use_adaptive_sampling=False
sc.cycles.use_denoising=True
sc.cycles.denoiser=args.denoise
sc.cycles.max_bounces=4;sc.cycles.diffuse_bounces=2;sc.cycles.glossy_bounces=3;sc.cycles.transmission_bounces=2
sc.cycles.transparent_max_bounces=16;sc.cycles.sample_clamp_indirect=5;sc.cycles.blur_glossy=.44
sc.cycles.seed=3347
sc.render.use_persistent_data=True
# A single camera gate avoids the internal 2048 tile boundary and the
# extra denoising passes required to join the four overlapping patches.
sc.cycles.use_auto_tile=False
sc.cycles.tile_size=4096
sc.render.resolution_x=args.width;sc.render.resolution_y=args.width*9//16
sc.render.resolution_percentage=100
sc.render.use_border=False
sc.render.use_compositing=False
sc.render.use_sequencer=False
sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGB'
# Lossless PNG at the native gate. Spare the CPU when there is ample
# local storage. Encoding does not affect the image contents.
sc.render.image_settings.compression=0 if not args.test and disk_usage(P).free>47*1024**3 else 8
sc.render.fps=24
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.view_settings.exposure=-.36
sc.render.film_transparent=False
sc.world=bpy.data.worlds.new("Changing bay")
sc.world.color=(.018,.029,.042)
col=lambda s:tuple((int(s[i:i+2],16)/255.)**2.2 for i in (0,2,4)) if isinstance(s,str) else s
def plus(a,b):return Vector(a)+Vector(b)
def place(obj,pos=(0,0,0),orientation=None):
    coll.objects.link(obj)
    obj.location=pos
    if orientation is not None:
        obj.rotation_mode='QUATERNION'
        obj.rotation_quaternion=orientation if isinstance(orientation,Quaternion) else Euler(orientation).to_quaternion()
    return obj
Z=Vector((0,0,1));X=Vector((1,0,0));Y=Vector((0,1,0));F=-Y
def link(m,out,outs,node,socket):m.links.new(out.outputs[outs],node.inputs[socket])
def shade(name,tint,r,m=0,wear=0,cloth=0,photo=None,emit=None,var=None,coat=0):
    material=bpy.data.materials.new(name)
    material.use_nodes=True
    nt=material.node_tree
    b=nt.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*col(tint),1.)
    b.inputs['Metallic'].default_value=m;b.inputs['Roughness'].default_value=r
    if cloth:
        b.inputs['Sheen Weight'].default_value=.224;b.inputs['Sheen Roughness'].default_value=.65
    if coat:
        b.inputs['Coat Weight'].default_value=coat;b.inputs['Coat Roughness'].default_value=.089 if name.startswith('Vacuum') else .14
    if emit:
        b.inputs["Emission Color"].default_value=(*col(tint),1.)
        b.inputs["Emission Strength"].default_value=emit
        if hasattr(material,'cycles') and hasattr(material.cycles,'emission_sampling'):
            material.cycles.emission_sampling='NONE'
    new=nt.nodes.new
    if wear or cloth or photo:
        co=new('ShaderNodeTexCoord')
        def noise(k,l,detail=5):
            n=new('ShaderNodeTexNoise')
            n.inputs['Scale'].default_value=k;n.inputs['Detail'].default_value=detail;n.inputs['Roughness'].default_value=.695
            n.inputs['Distortion'].default_value=l
            link(nt,co,'Object',n,'Vector')
            return n
        def variation(n,s,off):
            q=new('ShaderNodeMath');q.operation='MULTIPLY_ADD'
            q.inputs[1].default_value=s;q.inputs[2].default_value=off
            link(nt,n,0,q,0)
            return q
        def mult(main,tex,k=1.):
            q=new('ShaderNodeMixRGB');q.blend_type='MULTIPLY';q.inputs[0].default_value=k
            if type(main)==tuple:q.inputs[1].default_value=(*main,1.)
            else:link(nt,main,0,q,1)
            link(nt,tex,0,q,2)
            return q
        broad=noise(19 if not cloth else 14,.284 if not cloth else .126,4)
        micro=noise(1721 if not cloth else 712,.37,3)
        rough=variation(broad,.14+.158*wear,max(.014,r-.077-.063*wear))
        primary=variation(broad,wear*.667,1.-wear*.38)
        main=mult(col(tint),primary)
        surface=micro
        if cloth:
            scan=new('ShaderNodeTexImage');scan.image=bpy.data.images.load(str(P/'scans/terlenka_Diffuse.jpg'),check_existing=True)
            scan.projection='BOX';scan.projection_blend=.15
            mapping=new('ShaderNodeVectorMath');mapping.operation='SCALE'
            mapping.inputs[3].default_value=cloth*.302
            link(nt,co,'Object',mapping,0);link(nt,mapping,0,scan,0)
            main=mult(main,scan,.681)
            scan2=new('ShaderNodeTexImage');scan2.image=bpy.data.images.load(str(P/'scans/terlenka_Rough.jpg'),check_existing=True)
            scan2.image.colorspace_settings.name='Non-Color';scan2.projection='BOX';scan2.projection_blend=.144
            link(nt,mapping,0,scan2,0);surface=scan2
        if photo:
            logo=new('ShaderNodeTexImage')
            logo.image=bpy.data.images.load(str(photo),check_existing=True)
            logo.extension='EXTEND'
            main=mult(main,logo)
        if var:
            u=new('ShaderNodeValToRGB');u.color_ramp.elements[0].position=var[0];u.color_ramp.elements[1].position=var[1]
            u.color_ramp.elements[0].color=(*col(var[2]),1.)
            link(nt,broad,'Fac',u,'Fac');main=mult(main,u)
        bump=new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=.494 if cloth else .27*wear
        bump.inputs['Distance'].default_value=.00057 if cloth else .000071
        link(nt,surface,0,bump,'Height');link(nt,bump,'Normal',b,'Normal')
        link(nt,rough,0,b,'Roughness');link(nt,main,0,b,'Base Color')
    return material

def object3(name,verts,faces,mat,smooth=True,uv=None,bevel=None,pos=(0,0,0),orientation=None):
    geo=bpy.data.meshes.new(name)
    geo.from_pydata(verts,[],faces);geo.update()
    geo.materials.append(mat)
    o=place(bpy.data.objects.new(name,geo),pos,orientation)
    if smooth:geo.polygons.foreach_set("use_smooth",np.ones(len(faces),dtype=bool))
    if uv is not None:
        layer=geo.uv_layers.new(name="Cut");
        ix=np.empty(len(geo.loops),dtype='i')
        geo.loops.foreach_get("vertex_index",ix)
        layer.data.foreach_set('uv',np.asarray(uv,dtype='f4')[ix].ravel())
    if bevel:
        b=o.modifiers.new('Milled edge','BEVEL');b.width=bevel;b.segments=3 if bevel>.0011 else 2;b.limit_method='ANGLE'
        b.harden_normals=True
        w=o.modifiers.new('Machined normals','WEIGHTED_NORMAL')
    return o
def surface(name,fn,mat,nu,nv,flip=False):
    p=[];tex=[];faces=[]
    for j in range(nv+1):
        t=j/nv
        for i in range(nu+1):
            u=i/nu
            p.append(tuple(fn(u,t)));tex.append((u,t))
            if j>0 and i>0:
                k=j*(nu+1)+i
                face=(k-nu-2,k-nu-1,k,k-1)
                faces.append(face[::-1] if flip else face)
    return object3(name,p,faces,mat,uv=tex)
def block(name,loc,dims,mat,b=0,rot=None):
    x,y,z=np.array(dims)*.5
    pts=[(i*x,j*y,k*z) for i in (-1,1) for j in (-1,1) for k in (-1,1)]
    faces=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    return object3(name,pts,faces,mat,False,bevel=b,pos=loc,orientation=rot)
def tube(name,a,b,r,mat,n=48,r2=None,bevel=0):
    line=Vector(b)-Vector(a);l=line.length*.5
    if r2 is None:r2=r
    pts=[(rr*cos(i*2*pi/n),rr*sin(i*2*pi/n),z) for rr,z in [(r,-l),(r2,l)] for i in range(n)]
    faces=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]+[tuple(reversed(range(n))),tuple(range(n,2*n))]
    o=object3(name,pts,faces,mat,n>=12,bevel=bevel,pos=plus(a,b)*.5,orientation=line.to_track_quat('Z','Y'))
    if n>=12:
        o.data.polygons[-1].use_smooth=o.data.polygons[-2].use_smooth=False
    return o
def ring(name,centre,axis,r,t,mat,n=96,l=10):
    axis=Vector(axis).normalized()
    x=axis.orthogonal().normalized();y=axis.cross(x);centre=Vector(centre)
    def shape(u,v):
        d=x*cos(u*2*pi)+y*sin(u*2*pi)
        return centre+(r+t*cos(v*2*pi))*d+t*sin(v*2*pi)*axis
    return surface(name,shape,mat,n,l)
def cord(name,points,r,mat,cyclic=False,res=3):
    o=bpy.data.curves.new(name,'CURVE');o.dimensions='3D';o.resolution_u=6;o.use_fill_caps=True;o.bevel_depth=r;o.bevel_resolution=res
    s=o.splines.new('POLY');s.points.add(len(points)-1);s.use_cyclic_u=cyclic
    coords=np.column_stack((np.asarray(points),np.ones(len(points)))).astype('f4')
    s.points.foreach_set('co',coords.ravel());o.materials.append(mat)
    return place(bpy.data.objects.new(name,o))
def textplate(name,loc,text,h,mat,face=F,tilt=0,bold=True):
    f=bpy.data.curves.new(name,'FONT')
    f.body=text;f.align_x='CENTER';f.align_y='CENTER';f.size=h;f.extrude=.000042;f.bevel_depth=.000011
    f.font=bpy.data.fonts.load(str(Path(os.environ['WINDIR'])/'Fonts'/('ARIALNB.TTF' if bold else 'consola.ttf')),check_existing=True)
    f.materials.append(mat)
    return place(bpy.data.objects.new(name,f),loc,Vector(face).to_track_quat('Z','Y')@Quaternion(Z,tilt))
steel=shade('304L, worn satin','91999A',.32,.89,.68)
gun=shade('Bead blasted catch','4B5356',.31,.81,.63)
alloy=shade('Aluminium hard coat','BEB9AC',.275,.82,.41)
oyster=shade('Aluminium ceramic overcoat','D1CCBA',.312,.19,.74,coat=.26,var=(.18,.426,'8A7462'))
ochre=shade('Heat stained brass','A67342',.312,.74,.64)
silicone=shade('EPDM seal','1D1B1A',.55,.077,.429)
carbon=shade('Anthracite','34373B',.384,.16,.659)
orange=shade('International orange, faded','CD4826',.354,.31,.776,coat=.13,var=(.21,.414,'8C6F47'))
blue=shade('Anodised oxygen fitting','234D68',.298,.68,.431)
white=shade('Paint stamp','D5D0C3',.418,.16,.42)
visor=shade('Vacuum deposited gold over smoked polycarbonate','4E3720',.057,.895,.047,coat=.22)
web=shade('Twilled Nomex','DED9C8',.72,0,.994,3.83,var=(.238,.417,'C0AB8C'))
canvas=shade('Faded restraint canvas','B4A38F',.665,0,.83,4.71)
amber=shade('Orange harness','DE5C22',.61,0,.927,4.06)
night=shade('Dark pressurisation bladder','383834',.68,0,.77,3.6)
cordage=shade('Insulation topstitch','E7E2D4',.65,0,.46)
thread=shade('Used thread','A19681',.58,0,.5)
retro=shade('Reflective keeper','ADACA3',.301,.385,.412,1.4)
lamp=shade('Task light','FFF1D9',.42,0,emit=6.8)
alight=shade('Caution light','E35E29',.32,0,emit=6)
cblue=shade('Fluorescent stiffener','BDF4FF',.42,0,emit=8.7)
green=shade('Powered plug','67CBB7',.2,0,emit=2.4)
back=shade('Old service cabinet','505353',.412,.39,.847)
def screw(p,axis,r=.0041,mat=steel):
    p=Vector(p);a=Vector(axis)
    tube('Captive shoulder',p,p+a*(r*.29),r,mat,18,r*.91)
    tube('Hex socket',p+a*r*.288,p+a*r*.300,r*.461,silicone,6)
def peak(x):return exp(-x*x)
def smooth(v):return min(1.,max(v,0.))
def annular(name,profile,mat,segments=156,ctr=Vector((0,0,0))):
    def sample(t,v):
        r,z=profile[round(v*(len(profile)-1))]
        phi=2*pi*t
        return ctr+Vector((r*cos(phi),r*sin(phi),z))
    return surface(name,sample,mat,segments,len(profile)-1)
def v3(x,y,z):return Vector((x,y,z))

def area(name,pos,look,energy,rgb,width,height=None):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=energy;data.color=rgb;data.shape='RECTANGLE'
    data.size=width;data.size_y=height if height is not None else width
    return place(bpy.data.objects.new(name,data),pos,(Vector(look)-Vector(pos)).to_track_quat('-Z','Y'))

def ball(name,pos,scale,m,rot=None,n=24,lat=14):
    o=surface(name,lambda t,v:(scale[0]*cos(t*2*pi)*sin(pi*v),scale[1]*sin(t*2*pi)*sin(pi*v),-scale[2]*cos(pi*v)),m,n,lat)
    o.location=pos
    if rot is not None:o.rotation_euler=rot
    return o
def bezier4(a,b,c,d,nums=30):
    p,q,r,s=map(Vector,(a,b,c,d))
    return [(1-t)**3*p+3*(1-t)**2*t*q+3*(1-t)*t**2*r+t**3*s for t in np.linspace(0.,1.,nums)]
def pointlamp(name,pos,w,rgb,r=.018):
    l=bpy.data.lights.new(name,'POINT')
    l.energy=w;l.color=rgb;l.shadow_soft_size=r
    return place(bpy.data.objects.new(name,l),pos)
def socket(p,n,r=.003,h=.0018,m=steel):
    d=Vector(n).normalized();e=d.orthogonal().normalized();f=d.cross(e);p=Vector(p)
    vs=[];fs=[]
    for j,(rr,y) in enumerate([(r,.0),(r,h*.51),(.92*r,h*.91),(.71*r,h),(.44*r,h),(.35*r,h*.89),(.35*r,h*.41)]):
        for i in range(24):
            a=2*pi*i/24
            fac=(cos(pi/6)/cos((a%(pi/3))-pi/6)) if j>3 else 1
            vs.append(p+(e*cos(a)+f*sin(a))*rr*fac+d*y)
            if j:
                k=(j-1)*24+i;l=(j-1)*24+(i+1)%24
                fs.append((k,l,l+24,k+24))
    fs.append(tuple(range(144,168)))
    o=object3('Flush socket',vs,fs,m)
    o.data.materials.append(silicone)
    for t in o.data.polygons[-25:]:t.material_index=1;t.use_smooth=False
    return o
def mm(val):return .001*val
def shadowless(obj):
    obj.visible_shadow=False
    return obj
def camview(cam,src,target,mm=58.,fstop=5.6,focus=None,roll=0.,off=0.):
    src=Vector(src);target=Vector(target)
    cam.location=src
    cam.rotation_quaternion=(target-src).to_track_quat('-Z','Y')@Quaternion(Z,radians(roll))
    cam.data.lens=mm
    cam.data.dof.aperture_fstop=fstop
    cam.data.dof.focus_distance=(Vector(focus if focus is not None else target)-src).dot((target-src).normalized())+off
    assert cam.data.dof.focus_distance>.03
def run(length,view,hook=None,shutter=164,notes=None,expose=None):
    assert length>0 and 0<=args.first<length
    target=P/('tests' if args.test else 'capture')/args.tag/args.shot
    target.mkdir(exist_ok=True,parents=True)
    data=bpy.data.cameras.new('Anastigmat');data.sensor_width=36.;data.dof.use_dof=True
    data.dof.aperture_blades=9;data.clip_start=.009;data.clip_end=94.
    camera=place(bpy.data.objects.new('Film back',data));sc.camera=camera;camera.rotation_mode='QUATERNION'
    sc.render.use_motion_blur=not args.no_blur
    sc.render.motion_blur_shutter=shutter/360.
    sc.render.motion_blur_position='CENTER';sc.frame_start=1;sc.frame_end=length
    prev=None;tracks=[]
    for index in range(-1,length+1):
        view(index,camera)
        q=camera.rotation_quaternion.copy()
        if prev is not None and q.dot(prev)<0:
            q.negate()
            camera.rotation_quaternion=q
        prev=q
        for key in ('location','rotation_quaternion'):
            camera.keyframe_insert(data_path=key,frame=index+1)
        data.keyframe_insert(data_path='lens',frame=index+1)
        if 0<=index<length:
            tracks.append([index,*camera.location,*q,data.lens,data.dof.focus_distance,data.dof.aperture_fstop])
    counts={}
    for o in sc.objects:counts[o.type]=counts.get(o.type,0)+1
    assert (sc.render.resolution_x,sc.render.resolution_y,sc.render.resolution_percentage)==(args.width,args.width*9//16,100)
    info=dict(film_gate=[sc.render.resolution_x,sc.render.resolution_y],percentage=100,tiling=False,unit='m',shot=args.shot,size=[args.width,args.width*9//16],objects=counts,device=args.device,
        version=bpy.app.version_string,materials=len(bpy.data.materials),denoiser=args.denoise,spp=args.spp,
        shutter=shutter,length=length,track=tracks,notes=notes or {})
    if expose:
        info['exposure_per_frame']=[list(expose(i)) for i in range(length)]
        assert all(0<a<=360 and n>=args.spp for a,n in info['exposure_per_frame'])
    wall=None
    if args.shot=='gallery' and args.tag=='ops2' and not args.test:
        from proscenium import Wall
        wall=Wall(P,info)
    print('SET',args.shot,counts,info['size'],args.spp,round(time.perf_counter()-T0,3),flush=True)
    order=args.test if args.test else range(args.first,min(length,args.end))
    stage=target/'setup.json'
    if not args.test and stage.exists():
        assert info==json.loads(stage.read_text('utf8')),'Scene definition changed'
    stage.write_text(json.dumps(info,ensure_ascii=False),'utf8')
    thermal=Pacing(0);begin=time.perf_counter();times=[]
    extra=0.;post=[]
    for i in order:
        assert 0<=i<length
        path=target/f'{args.shot}-{i:04d}{args.suffix}.png'
        if not args.test and path.exists():
            with Image.open(path) as im:assert list(im.size)==info['size'];im.verify()
            continue
        if (target/'HOLD').is_file() or (P/'HOLD').is_file():break
        if times and args.pause:
            time.sleep(args.pause+extra)
        if args.device!='CPU' or not args.test:
            # Wait for cooling after each still before requesting a new one.
            # The full thermal interlock stays in force on the next request.
            if times and thermal.limit and not args.test:
                before=time.monotonic()
                while thermal.temperature()>=thermal.limit and time.monotonic()-before<3.2:
                    time.sleep(.213)
                thermal.rest+=time.monotonic()-before
            thermal.gate(start=not times)
        if disk_usage(target).free<args.floor*1024**3:raise OSError('disk margin')
        scratch=target/f'open-{i:04d}.png'
        sc.render.filepath=str(scratch)
        view(i,camera)
        sc.frame_set(i+1)
        if hook:hook(i)
        if expose:
            degrees,n=info['exposure_per_frame'][i]
            sc.cycles.samples=n
            sc.render.motion_blur_shutter=degrees/360.
        if wall:wall.expose(i,sc.render)
        t=time.perf_counter()
        bpy.ops.render.render(write_still=True)
        if wall and i>=91:
            wall.print(i,scratch,path)
        else:
            with Image.open(scratch) as im:assert list(im.size)==info['film_gate']
            scratch.replace(path)
        times.append([i,round(time.perf_counter()-t,4),round(time.perf_counter()-begin,3),thermal.latest])
        print('EXPOSE',*times[-1],'hold',round(thermal.rest,2),'s',flush=True)
        if thermal.limit and not args.test:
            # The main inter-frame gate is sampled after the rest. Also
            # check the end of a long GPU exposure before the rest begins.
            end_temperature=thermal.temperature()
            extra=min(.86,.218*max(0,end_temperature-thermal.limit-4))
            if wall:
                # Saving a complete native foreground and wall on the CPU
                # provides some of the rest. Still check the NVML reading
                # before every submission, with the full high limit intact.
                extra=max(0.,extra-(.346 if i>=91 else .128))
            post.append([i,end_temperature,round(extra,4)])
        if args.stills or args.test:
            with Image.open(path) as im:
                im.thumbnail((1192,671),Image.Resampling.LANCZOS)
                im.save(P/'tests'/f'{args.tag}-{args.shot}-{i}{args.suffix}.jpg',quality=96,subsampling=0)
    (target/f'run-{args.first}.json').write_text(json.dumps(dict(wall=round(time.perf_counter()-begin,4),times=times,after_exposure=post,pacing=thermal.report())),'utf8')
    print('STOP',args.tag,args.shot,len(times),thermal.report(),flush=True)
