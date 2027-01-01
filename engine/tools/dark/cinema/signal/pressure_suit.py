"""SEVEN. Empty pressure garment still coupled to the service rack.
Film unit: metres, Z up, set front -Y. Every seam, knurled grip, hose convolute,
visor layer, retaining ring and fitting is an object in the Cycles scene.
The operator follows a programmed slider track with a focus pull.
"""
from pathlib import Path
import os,sys,math,time,argparse,hashlib,json,subprocess as sp
from math import cos,sin,pi,sqrt,radians,atan2,exp
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from instruments import font,P,rng
import bpy
from mathutils import Euler,Vector,Quaternion,Matrix

ap=argparse.ArgumentParser()
ap.add_argument('--width',type=int,default=2560)
ap.add_argument('--spp',type=int,default=8)
ap.add_argument('--test',type=int,nargs='+')
ap.add_argument('--device',choices=['CPU','CUDA','OPTIX'],default='CUDA')
ap.add_argument('--threads',type=int,default=4)
ap.add_argument('--tag',default='tailor02')
ap.add_argument('--first',type=int,default=0)
ap.add_argument('--end',type=int,default=186)
ap.add_argument('--stills',action='store_true')
ap.add_argument('--denoise',choices=['OPENIMAGEDENOISE','OPTIX'],default='OPENIMAGEDENOISE')
args=ap.parse_args()
work=P/'sewing'
work.mkdir(exist_ok=True)
T0=time.perf_counter()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene;coll=sc.collection
sc.render.engine='CYCLES'
sc.render.threads_mode='FIXED';sc.render.threads=args.threads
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
sc.cycles.transparent_max_bounces=3;sc.cycles.sample_clamp_indirect=5;sc.cycles.blur_glossy=.62
sc.cycles.seed=3347
sc.render.use_persistent_data=True
sc.render.resolution_x=args.width;sc.render.resolution_y=args.width*9//16
sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGB'
sc.render.image_settings.compression=8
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
    o=bpy.data.curves.new(name,'CURVE');o.dimensions='3D';o.resolution_u=6;o.bevel_depth=r;o.bevel_resolution=res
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
def boltpatch():
    path=work/'serial.png'
    im=Image.new('RGB',(1440,768),'#CFCDC3')
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((31,35,1408,728),38,outline='#3C3A35',width=17)
    d.rectangle((54,51,509,712),'#A33B1C')
    d.text((282,362),'07',font=font(451,'D'),fill='#ECE8D7',anchor='mm')
    d.text((284,629),'FLIGHT',font=font(89,'H'),fill='#F1E0D2',anchor='mm')
    d.text((598,205),'AresW',font=font(222,'H'),fill='#252724',anchor='lm')
    d.line((584,357,1348,357),'#393B34',9)
    d.text((592,457),'IVA  /  2069',font=font(104,'T'),fill='#252724',anchor='lm')
    d.text((593,611),'PRESSURE SUIT',font=font(88,'H'),fill='#242D2A',anchor='lm')
    im.save(path)
    return shade('Woven inventory patch','E5E3D8',.617,0,.751,3.661,path)
serial=boltpatch()

def peak(x):return exp(-x*x)
def smooth(v):return min(1.,max(v,0.))
def annular(name,profile,mat,segments=156,ctr=Vector((0,0,0))):
    def sample(t,v):
        r,z=profile[round(v*(len(profile)-1))]
        phi=2*pi*t
        return ctr+Vector((r*cos(phi),r*sin(phi),z))
    return surface(name,sample,mat,segments,len(profile)-1)
def garment():
    def shell(p,z):
        u=2*pi*p-pi
        y=.230-z
        fullness=.58+.42*rng(y/.081)
        radial=.154+.039*rng(y/.109)
        diagonal=sin(4*u+3*z)+.4*sin(17*u+26*z)
        h=.133+.024*rng(y/.135)+.004*cos(3*u+5*z)
        r=.141+.086*rng(y/.125)+.015*peak((z-.08)/.085)
        wrinkle=(.0103*sin(57*z-6*u+1.8*cos(4*u+12*z))+.006*cos(99*z+9*u+diagonal)+.0032*sin(152*z+33*u+2.4*diagonal)
                  +.00145*sin(297*z-4*u+4*cos(u*11+z*66))+.0025*cos(32*u+sin(z*35)))
        wrinkle*=fullness*(1.-.86*rng((z-.108)/.041))*(1-.812*peak((u-.217)/.53)*peak((z-.047)/.096))
        wrinkle-=.017*peak((u+.201)/.18)*peak((z-.007)/.158)
        return Vector(((r+wrinkle)*sin(u),-(h+wrinkle)*cos(u)-.003*peak((u-.24)/.488),z))
    surface('Slack pressure garment',lambda u,v:shell(u,-.423+.664*v),web,276,227)
    # Loose chest fabric, coded service patch sewn into it.
    def bib(u,v):
        pt=shell(.5+(.222+(u-.5)*.867)/(pi*2),.009+.092*v)
        pt.y-=.004+.0012*sin(4*u+v*5)
        return pt
    surface('Flight badge',bib,serial,78,44)
    for x in (.016,.985):
        pts=[bib(x,t)+F*.0005 for t in np.linspace(0,1,68)]
        cord('Bound edge',pts,.000981,thread)
    for x in (.017,.979):
        pts=[bib(t,x)+F*.00057 for t in np.linspace(.01,.99,77)]
        cord('Patch rim',pts,.000994,thread)
        for j in range(42):
            lo=(j+1)/44.;hi=lo+.014
            cord('Retaining stitch',[bib(u,x)+F*.00146 for u in [lo,hi]],.000256,cordage,res=1)
    # Permanent seat restraints passing over each shoulder.
    for side in [-1,1]:
        for j,mat in enumerate([night,amber]):
            def strap(u,v):
                z=-.328+.533*v
                phi=side*(.778+.167*cos(v*4.5)+.238*(u-.5)+.134*v)
                pos=shell(.5+phi/(2*pi),z)
                pos.y-=.0057+j*.00173
                pos.x+=side*(.0051+j*.00147)
                pos.y-=.002*cos(u*5)
                return pos
            surface('Shoulder restraint',strap,mat,21,86)
        for r in [.07,.106,.87,.911]:
            cord('Taped seam',[strap(r,v)+F*.0005 for v in np.linspace(0,1,96)],.00043,thread)
        # Collapsed sleeve bellows, bias-cut panels and aluminised retainers.
        def sleeve(u,t,extra=0):
            phi=u*2*pi
            r=.081+.029*peak((t-.732)/.179)-.037*rng((t-.922)/.078)
            r+=.0081*cos(t*67+3.54*sin(t*4+phi*2)+1.34*cos(phi*5))+.0034*sin(t*152-phi*5+2*sin(66*t+phi))
            r+=.004*cos(11*phi+15*t)+.0026*cos(t*299+phi*4)
            r+=extra
            d=.287-.076*t**3+.026*cos(t*6.4)
            return Vector((side*d+r*sin(phi),-.008+.053*t-.044*cos(2*t)-r*cos(phi),-.421+.577*t+.012*cos(phi)*side))
        surface('Unpressurised sleeve',sleeve,web,144,144)
        for t0,t1,mat in [(.491,.528,night),(.702,.729,canvas),(.811,.894,amber),(.866,.879,retro)]:
            surface('Arm keeper',lambda a,b:sleeve(a,t0+(t1-t0)*b,.005 if mat==retro else .002),mat,144,24)
            for u in [t0,t1]:
                cord('Keeper stitching',[sleeve(t,u,.0031) for t in np.linspace(0,1,166)],.00113,thread)
        # Fold over the sleeve opening near the empty bayonet.
        cord('Liner pleat',[sleeve(t,.935,.009) for t in np.linspace(0,1,166)],.0087,night)
    for p,m,side in [(Vector((-.106,-.143,.061)),blue,-1),(Vector((.065,-.161,-.065)),orange,1)]:
        d=Vector((.147*side,-1,.066)).normalized()
        for start,end,r,mat in [(0,.009,.051,night),(.009,.016,.044,gun),(.016,.023,.042,steel),(.023,.027,.041,m),
                                (.027,.038,.034,m),(.038,.041,.032,alloy),(.041,.047,.028,gun),(.047,.048,.024,silicone),
                                (.048,.049,.019,gun)]:
            tube('Umbilical valve',p+start*d,p+end*d,r,mat,56,bevel=.00065)
        for j in range(26):
            phi=j*2*pi/26
            e=d.orthogonal().normalized();u=d.cross(e)
            off=(e*cos(phi)+u*sin(phi))*.034
            tube('Grip spline',p+off+.027*d,p+off+.037*d,.00154,alloy,8)
        for j in range(7):
            theta=j*pi/3;off=(e*cos(theta)+u*sin(theta))*(.011 if j else 0.)
            ring('Hermetic insert',p+off+.0491*d,d,.00277,.00057,ochre,20,6)
            tube('Ceramic feedthrough',p+off+.049*d,p+off+.04925*d,.00238,silicone,16)
            tube('Recessed contact',p+off+.04925*d,p+off+.051*d,.00121,ochre,18,r2=.00084)
            tube('Contact face',p+off+.051*d,p+off+.05112*d,.00083,alloy,10)
        for j in range(8):
            theta=(j+.5)*pi/4
            screw(p+(.0391)*(e*cos(theta)+u*sin(theta))+.0161*d,d,.00194,alloy)
    # An open-circuit breathing hose alongside the rack.
    def hose(t):
        return Vector((-.196-.073*sin(3.5*t)+.032*cos(5.8*t),-.139-.089*sin(3.68*t),.213-.524*t))
    cord('Hose body',[hose(t) for t in np.linspace(0,1,81)],.022,night)
    for j in range(91):
        t=j/90
        ring('Hose convolute',hose(t),hose(t+.0001)-hose(t),.0227,.00218,canvas if j>15 else carbon,32,7)
    p=hose(.0)
    tube('Hose keeper',p,p+.039*Z,.029,alloy,48,bevel=.002)
    ring('Supply seal',p+.031*Z,Z,.03,.003,blue)
    # Cut visor heater leads and clip on the ribs.
    for j in range(3):
        points=[(.159+.069*sin(t*3.72)+.004*j,-.075-.067*sin(t*4.28+.18)-.004*j,.206-.381*t) for t in np.linspace(0,1,86)]
        cord('Heater cable',points,.0036,orange if j==1 else silicone)
    annular('Neck dam',[(.159,.151),(.164,.161),(.161,.179),(.158,.208),(.153,.214),(.151,.221),(.147,.235)],night)
    ring('Cloth retaining flange',(0,0,.156),Z,.1635,.0076,canvas)
    ring('Retainer welt',(0,0,.154),Z,.169,.0027,web)
    for i in range(6):
        ring('Pressure bellows',(0,0,.164+.0087*i),Z,.161-.001*i,.0042,silicone)
    # The neck ring is a stack of actual concentric locking components.
    for z,h,r,mat in [(.209,.010,.172,web),(.219,.009,.174,steel),(.228,.004,.173,gun),(.232,.017,.177,alloy),
                      (.249,.004,.176,ochre),(.253,.009,.173,silicone),(.262,.014,.175,oyster),(.276,.005,.172,gun)]:
        annular('Neck ring',[(r-.014,z),(r-.001,z),(r,z+.001),(r,z+h-.001),(r-.001,z+h),(r-.021,z+h)],mat)
    for i in range(48):
        a=i*2*pi/48
        d=Vector((sin(a),-cos(a),0))
        if i in [0,1,3,45,47]:continue
        if i%3==0:
            block('Bayonet lug',.178*d+Z*.242,(.029,.008,.027),gun,.0013,(0,0,a))
            screw(.182*d+Z*.242,d,.0046)
        else:
            screw(.177*d+Z*.241,d,.00263,steel)
    for a in (-.44,.44):
        d=Vector((sin(a),-cos(a),0));q=Vector((cos(a),sin(a),0))
        block('Latch saddle',d*.187+Z*.244,(.049,.023,.039),carbon,.005,(0,0,a))
        block('Redundant interlock',d*.197+Z*.243,(.035,.011,.025),orange,.003,(.029,0,a))
        block('Pull lip',d*.204+Z*.248,(.022,.005,.004),alloy,.0012,(0,0,a))
        for j in (-1,1):screw(d*.199+Z*.259+j*.018*q,d,.0027)
    textplate('Ring witness',(.0,-.17762,.243),'07    //    LOCK',.0099,silicone)
    for a in np.arange(-.135,.149,.029):
        d=Vector((sin(a),-cos(a),0))
        block('Index marks',d*.1772+Z*.236,(.00114,.00019,.0033),orange if abs(a)<.011 else gun,rot=(0,0,a))

def helmet():
    # Blank, closed gold outer visor. No occupant or human model in the shell.
    z0=.406
    def dome(u,v):
        h=(u-.5)*2*pi
        g=-.916+v*2.486
        x=.193*cos(g)*sin(h)
        y=-.184*cos(g)*cos(h)+.022
        z=z0+.208*sin(g)
        return Vector((x,y,z))
    surface('Glass fibre shell',dome,oyster,168,88)
    def glasspoint(a,b,scale=1.):
        # A facepiece cut from a double-curved pressure dome, with steep heel.
        phi=a*1.307
        theta=.079+b*.741
        return Vector((scale*.183*cos(theta)*sin(phi),-.018-scale*.207*cos(theta)*cos(phi),z0+scale*.176*sin(theta)))
    # Rounded rectangular cutout via square-to-superellipse mapping.
    def rounded(a,b,scale=1.):
        return glasspoint(a*sqrt(1-.213*b**6),b*sqrt(1-.168*a**6),scale)
    def bound(t,f,scale):
        if t<.25:x,y=4*t*2-1,-1.
        elif t<.50:x,y=1.,(4*t-1)*2-1
        elif t<.75:x,y=1.-(4*t-2)*2,1.
        else:x,y=-1.,1.-(4*t-3)*2
        return rounded(x*f,y*f,scale)
    surface('Smoked gold sunshield',lambda a,b:rounded(2*a-1,2*b-1,1.),visor,156,94)
    contour=[(.986,1.001,1.018,1.034,gun),(1.018,1.032,1.042,1.041,alloy),(1.042,1.041,1.071,1.048,silicone),
             (1.071,1.048,1.091,1.054,gun),(1.091,1.054,1.178,1.062,oyster),(1.178,1.062,1.207,.817,carbon)]
    for offset,height,t1,h1,mat in contour:
        surface('Visor carrier',lambda u,v:bound(u,offset*(1-v)+t1*v,height*(1-v)+h1*v),mat,272,3)
    for f,r,scale,mat in [(.994,.00149,1.009,ochre),(1.027,.0014,1.037,steel),(1.058,.0027,1.046,silicone),
                           (1.085,.0025,1.058,steel),(1.172,.0021,1.062,alloy)]:
        cord('Seal line',[bound(t,f,scale) for t in np.linspace(0,1,391)],r,mat)
    for j in range(56):
        u=(j+.51)/56
        p=bound(u,1.127,1.063)
        d=p-Vector((0,-.018,z0));screw(p,d.normalized(),.00365,gun)
    # Front reinforcement and release studs.
    for side in [-1,1]:
        d=X*side
        mount=Vector((side*.164,-.021,z0-.008))
        for dd,h,r,mat in [(0,.016,.081,carbon),(.016,.013,.077,oyster),(.029,.006,.071,gun),(.035,.011,.068,oyster),
                           (.046,.007,.053,alloy),(.053,.004,.048,carbon),(.057,.005,.039,ochre),(.062,.003,.033,gun),
                           (.065,.006,.017,steel)]:
            tube('Visor pivot',mount+d*dd,mount+d*(dd+h),r,mat,72,bevel=.0015)
        for j in range(18):
            a=j*pi/9
            h=(Z*sin(a)+F*cos(a))*.0597
            screw(mount+d*.046+h,d,.00303,gun)
        block('Horizontal side latch',mount+d*.036+v3(0,-.048,-.072),(.041,.099,.031),oyster,.005,(.181,0,0))
        block('Uplink processor',mount+d*.029+v3(0,.018,-.089),(.046,.107,.063),gun,.007)
        for j in range(8):
            block('Amplifier fins',mount+.054*d+(.016-.005*j)*Z-.095*Z+Y*.012,(.006,.082,.00191),steel,.00044)
        for j in range(6):
            block('Ear vent',mount+d*.032+v3(0,-.106,-.048+.0058*j),(.024,.014,.002),carbon,.0007)
        p=mount+d*.01-Y*.093-Z*.079
        tube('Front light housing',p,p+F*.022,.0175,gun,36,bevel=.002)
        tube('Lamp glass',p+F*.022,p+F*.023,.0113,silicone,44)
        ring('Polished lamp bezel',p+.023*F,F,.0127,.00163,alloy,44,10)
        tube('Lamp core',p+F*.023,p+F*.0232,.0068,steel,24)
        cord('Communication band',[mount+d*.026+Vector((0,.048+.038*sin(u*pi),-.087-.091*u)) for u in np.linspace(0,1,50)],.0074,carbon)
    # Crown band, amber stripe, catches and lower mechanical seal.
    for h0,h1,mat in [(.841,.856,gun),(.857,.975,oyster),(.966,.995,orange),(.995,1.023,steel)]:
        surface('Crown tape',lambda u,v:dome(u,.928*.001+(h0*(1-v)+h1*v+.916)/2.486)+Z*.001,mat,155,5)
    annular('Pressure shell heel',[(.157,.278),(.167,.282),(.175,.307),(.17,.333),(.153,.346)],oyster)
    for h in (.281,.29,.298):
        ring('Lower seam',(0,0,h),Z,.164+(h-.281)*.415,.002,alloy)
    # Thin scratches in the gold coating, in a few handling zones at the rim.
    r=np.random.default_rng(932)
    for i in range(66):
        a0=r.choice([-1.,1.])*r.uniform(.629,.967);b0=r.uniform(-.763,.813)
        da,db=r.normal(0,.021),r.normal(.056,.041)
        path=[rounded(a0+da*t,b0+db*t+.001*sin(t*4),1.00008) for t in np.linspace(0,1,11)]
        cord('Coating hairline',path,r.uniform(.000019,.000063),gun,res=0)
def v3(x,y,z):return Vector((x,y,z))

def area(name,pos,look,energy,rgb,width,height=None):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=energy;data.color=rgb;data.shape='RECTANGLE'
    data.size=width;data.size_y=height if height is not None else width
    return place(bpy.data.objects.new(name,data),pos,(Vector(look)-Vector(pos)).to_track_quat('-Z','Y'))
def bay():
    # Space on either side is open, backed by inspection lockers.
    block('Bay',(0,.479,.39),(3,.055,2.44),back,.013)
    for j in range(-8,9):
        x=j*.217
        block('Cabinet trim',(x,.424,.34),(.016,.023,1.84),steel,.002)
        for k in range(8):
            block('Baffled vent',(x+.106,.426,.317+k*.027),(.147,.018,.009),carbon,.002)
        block('Door slot',(x+.077,.422,.64),(.089,.011,.05),gun,.004)
        block('Bay telltale',(x+.071,.403,.642),(.061,.017,.008),alight if j%3==1 else cblue,.001)
    for side in [-1,1]:
        block('Locker stile',(.384*side,.107,.327),(.042,.46,1.817),gun,.007)
        block('Task bar',(.374*side,.135,.41),(.025,.087,1.041),lamp if side==1 else cblue,.009)
        for j in range(6):
            block('Roll shutter',(.43*side,.235,.601-.113*j),(.43,.204,.108),carbon,.007)
            block('Pull',(.48*side,.097,.594-.113*j),(.124,.038,.011),alloy,.004)
        block('Side jamb',(.806*side,-.291,.492),(.048,1.849,2.46),gun,.014)
    # Reflected set, built around the front of the visor. Repeated bulkhead
    # ribs, worklights and a second row of empty equipment bays.
    for j in range(8):
        y=-1.194-j*.739
        for side in [-1.,1.]:
            block('Bulkhead return',(side*.984,y,.109),(.136,.163,2.567),gun,.017)
            block('Closed bay',(side*1.128,y,.006),(.067,.75,2.198),back,.017)
            block('Luminous rail',(side*.895,y,.54),(.019,.042,.873),lamp if side==1. else cblue,.009)
            block('Running light',(side*.837,y,-.524),(.022,.58,.016),alight,.003)
            for k in range(5):
                block('Enunciator',(side*.916,y-.286,.04+k*.093),(.025,.124,.031),alight if k==3 else green,.002)
        block('Inspection bay',(0,y,1.103),(2.108,.113,.124),gun,.017)
        block('Spent overhead',(0,y,1.026),(1.314,.066,.012),lamp if j%3==0 else cblue,.004)
        block('Threshold bar',(0,y,-.781),(1.943,.061,.035),alloy,.004)
    block('Sealed door',(0,-7.674,.084),(2.321,.117,2.316),silicone)
    block('Door top',(0,-7.535,.891),(1.913,.021,.049),alight,.004)
    block('Sill',(0,-3.403,-.827),(2.241,8.614,.041),back,.012)
    block('Ceiling panel',(0,-3.403,1.17),(2.241,8.614,.041),carbon,.012)
    block('Cabinet rib',(-.644,-.861,.243),(.036,.044,1.151),cblue,.004)
    for i in range(7):
        block('Charger',(.643,-1.024,.036*i-.033),(.231,.027,.016),alight if i%4==1 else green,.006)
    for x in (-.061,.061):block('Bracket',(x,.227,.27),(.032,.28,.045),gun,.006)
    area('Cabinet light',(-.417,-.227,.692),(0,0,.28),4.88,(.51,.764,1.),.052,.633)
    area('Spill',(.475,.014,.528),(0,-.12,.25),3.292,(1.,.501,.256),.028,.519)
    area('Left shoulder',(-.279,.214,.313),(0,0,.25),4.869,(.406,.762,1.),.042,.779)
    table=area('Work table',(.09,-.702,.047),(0,0,.36),.271,(1.,.749,.537),.433,.184)
    table.visible_glossy=False
    area('Practical strip',(.169,-.196,.887),(0,0,.3),2.19,(.758,.933,.992),.32,.017)
    area('Floor bounce',(-.016,-1.184,-.441),(0,-.14,.32),.711,(.24,.48,.68),.014,.12)
    area('End of hall',(0,-2.273,.665),(0,-.18,.32),1.68,(.653,.81,.955),.835,.026)
    area('Route lamp',(-.079,-1.442,.51),(-.11,-.122,.274),.129,(1.,.076,.021),.119,.126)
def lens(i,camera):
    k=(i+.5)/186.
    # A continuous dolly and physical dioptre pull, from the 2069 badge to
    # the reflection of the empty service corridor on the spherical visor.
    p=rng((k-.038)/.939)
    pos=Vector((.217-.656*k,-.822-.425*p,.126+.347*p))
    aim=Vector((.024-.038*p,-.157-.009*p,.066+.358*p))
    camera.location=pos
    camera.rotation_quaternion=(aim-pos).to_track_quat('-Z','Y')@Quaternion(Z,radians(-3.71+4.62*k))
    camera.data.lens=67.-6.4*p
    camera.data.dof.aperture_fstop=4.28
    focus=Vector((.036,-.161,.071)).lerp(Vector((-.073,-.192,.408)),rng((k-.032)/.907))
    camera.data.dof.focus_distance=(focus-pos).length+.002+.056*rng((k-.792)/.190)
    # Steady practicals; one physically mounted charger status lamp dims.
    bpy.data.lights['Route lamp'].energy=.104+.27*peak((k-.583)/.128)
def run():
    garment();helmet();bay()
    data=bpy.data.cameras.new('Macro');data.sensor_width=36.;data.dof.use_dof=True
    data.dof.aperture_blades=9;data.clip_start=.012;data.clip_end=49
    cam=place(bpy.data.objects.new('Macro',data));sc.camera=cam;cam.rotation_mode='QUATERNION'
    # Project the moving camera through a centred 144-degree shutter.
    # Pre-normalise quaternion signs so F-curve interpolation follows the short arc.
    sc.render.use_motion_blur=True
    sc.render.motion_blur_shutter=144./360.
    sc.render.motion_blur_position='CENTER'
    prev=None
    for idx in range(-1,187):
        lens(idx,cam)
        q=cam.rotation_quaternion.copy()
        if prev is not None and q.dot(prev)<0:
            q.negate()
            cam.rotation_quaternion=q
        prev=q
        for key in ['location','rotation_quaternion']:
            cam.keyframe_insert(data_path=key,frame=idx+1)
    print('Ready',len(sc.objects),'props',round(time.perf_counter()-T0,2),'s',flush=True)
    if args.test:
        target=P/'tests';order=args.test;thermal=None
    else:
        target=P/'capture'/args.tag/'suit';target.mkdir(exist_ok=True,parents=True)
        order=range(args.first,args.end)
        sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
        from cooling import Pacing
        thermal=Pacing(args.width)
    begin=time.perf_counter()
    for i in order:
        path=target/f'suit-{i:04d}.png'
        if not args.test and path.exists():
            with Image.open(path) as im:im.verify()
            continue
        if (target/'HOLD').is_file():return
        if thermal:
            if i>args.first:time.sleep(.24)
            thermal.gate(start=True)
        if shutil_disk_free(target)<31*1024**3:raise OSError('disk margin')
        sc.render.filepath=str(path)
        lens(i,cam)
        sc.frame_set(i+1)
        ts=time.perf_counter()
        bpy.ops.render.render(write_still=True)
        print('EXPOSE',i,round(time.perf_counter()-ts,3),'s',round(time.perf_counter()-begin,2),'s',flush=True)
        if args.stills:
            with Image.open(path) as frame:
                frame.thumbnail((1088,612));frame.save(P/'tests'/f'fit-{i}.jpg',quality=95)
    if thermal:
        (target/('pacing-%d.json'%args.first)).write_text(json.dumps(thermal.report()),'utf8')
def shutil_disk_free(p):
    from shutil import disk_usage
    return disk_usage(p).free
if __name__=='__main__':run()
