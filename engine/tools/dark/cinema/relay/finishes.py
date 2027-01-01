"""Surface library for the close sets. Finishes use world-scale grain.
The receiver has an emissive substrate bonded to a dark optical coating.
The coating is evaluated against the actual set and light field at each hit.
"""
from assembly import *
from PIL import Image, ImageDraw
from raster import STORES,DIALOG
def scalar(nt,src,gain,add,slot=0):
    m=nt.nodes.new('ShaderNodeMath')
    m.operation='MULTIPLY_ADD';m.inputs[1].default_value=gain;m.inputs[2].default_value=add
    link(nt,src,slot,m,0)
    return m
def mul(nt,a,b,w=1.):
    m=nt.nodes.new('ShaderNodeMixRGB');m.blend_type='MULTIPLY';m.inputs[0].default_value=w
    if isinstance(a,(str,tuple)):m.inputs[1].default_value=(*col(a),1.)
    else:link(nt,a,0,m,1)
    link(nt,b,0,m,2);return m
def loadpic(nt,f,channel=False):
    n=nt.nodes.new('ShaderNodeTexImage')
    n.image=bpy.data.images.load(str(f),check_existing=True)
    if channel:n.image.colorspace_settings.name='Non-Color'
    n.interpolation='Linear'
    return n
def matte(label,tint='313131',rough=.63,metal=.05,wear=.53,scan='metal_plate_02',scale=1.61,anisotropy=0.):
    m=shade(label,tint,rough,metal)
    n=m.node_tree;b=n.nodes['Principled BSDF']
    co=n.nodes.new('ShaderNodeTexCoord')
    mapping=n.nodes.new('ShaderNodeVectorMath');mapping.operation='SCALE';mapping.inputs[3].default_value=scale
    link(n,co,'Object',mapping,0)
    a=loadpic(n,P/'scans'/(scan+'_Diffuse.jpg'))
    u=loadpic(n,P/'scans'/(scan+'_Rough.jpg'),True)
    for it in a,u:
        it.projection='BOX';it.projection_blend=.219;link(n,mapping,0,it,0)
    d=mul(n,tint,a,wear)
    if metal>.22:
        # Polish over exposed convex edges and under handling grime.
        ng=n.nodes.new('ShaderNodeNewGeometry')
        s=scalar(n,ng,5.,-2.51,'Pointiness');s.use_clamp=True
        edge=n.nodes.new('ShaderNodeMixRGB')
        link(n,s,0,edge,0);link(n,d,0,edge,1)
        edge.inputs[2].default_value=(*[min(.77,x*1.315+.024)for x in col(tint)],1)
        d=edge
    contrast=scalar(n,u,.313*wear,rough-.156*wear)
    link(n,contrast,0,b,'Roughness')
    link(n,d,0,b,'Base Color')
    bump=n.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=wear*.421
    bump.inputs['Distance'].default_value=.00019 if metal>.1 else .00069
    link(n,u,0,bump,'Height');link(n,bump,0,b,'Normal')
    if anisotropy:b.inputs['Anisotropic'].default_value=anisotropy
    return m
def mottle_glass(nt,b,base=.145,gain=.236,kind='lcd',coat=True):
    dirt=loadpic(nt,P/'stores/surfaces'/(kind+'.png'),True)
    ch=nt.nodes.new('ShaderNodeSeparateColor');link(nt,dirt,'Color',ch,0)
    r=scalar(nt,ch,gain,base,'Green')
    link(nt,r,0,b,'Roughness')
    s=scalar(nt,ch,.0583,.00122,'Blue')
    link(nt,s,0,b,'Base Color')
    bumps=nt.nodes.new('ShaderNodeBump')
    bumps.inputs['Strength'].default_value=.489;bumps.inputs['Distance'].default_value=.000046
    link(nt,ch,'Blue',bumps,'Height');link(nt,bumps,0,b,'Normal')
    if coat:
        link(nt,bumps,0,b,'Coat Normal');link(nt,scalar(nt,ch,.243,.047,'Green'),0,b,'Coat Roughness')
    return ch
def picture(name,source,drive=0.,rough=.57,sequence=False,hero=False,amber=False):
    m=shade(name,'0D0E12' if drive else 'EFEFEF',rough)
    n=m.node_tree;b=n.nodes['Principled BSDF']
    im=loadpic(n,source)
    im.extension='EXTEND'
    if sequence:
        im.image.source='SEQUENCE'
        im.image_user.frame_start=1
        im.image_user.frame_duration=DIALOG[args.shot][1]
        im.image_user.frame_offset=0;im.image_user.use_cyclic=False;im.image_user.use_auto_refresh=True
    if drive:
        image=im
        b.inputs['IOR'].default_value=1.47
        b.inputs['Specular IOR Level'].default_value=.28 if not hero else (.298 if args.shot in ('pulse','registry') else .236)
        if hero:
            ch=mottle_glass(n,b,rough,.137,coat=True)
            b.inputs['Coat Weight'].default_value=.132 if args.shot in ('pulse','registry') else .0182
            # Receiver smudges absorb light and scatter specular reflections.
            k=scalar(n,ch,-.266,1.00,'Green')
            image=mul(n,image,k)
            fv=n.nodes.new('ShaderNodeLayerWeight')
            image=mul(n,image,scalar(n,fv,-.53,1.,'Facing'))
        link(n,image,0,b,'Emission Color')
        b.inputs['Emission Strength'].default_value=drive
        m.cycles.emission_sampling='NONE'
    else:
        link(n,im,0,b,'Base Color')
    return m
@lru_cache(maxsize=80)
def readout(label,gain=2.6):
    return picture(label,STORES/(label+'.png'),gain,.177)
@lru_cache(maxsize=5)
def hero_screen(gain):
    k=args.shot;source=STORES/k/'screen-0001.png'
    return picture(k,source,gain,.087 if k in ('pulse','registry') else .401,True,True)
def hue(n):
    if n==0:return unlit
    return (cblue,lamp,amberkey,green,standby,stoplamp)[(n-1)%6]
class Atlas:
    """Diegetic, small printed legends. Each text region rides the face of a part."""
    def __init__(self,name,fill,ink,power=0.,sz=1024,width=128):
        self.im=Image.new('RGB',(sz,sz),'#'+fill)
        self.labels={}
        self.q=ImageDraw.Draw(self.im)
        self.fill=fill;self.ink=ink;self.px=width
        self.size=sz;self.name=name;self.power=power
        self.m=shade('Lettering / '+name,'A79D91',.493,.07)
        self.x=8;self.y=8
    def rect(self,value):
        if value not in self.labels:
            n=self.px-18
            f=font(n,'T')
            L=max(4,int(f.getlength(value))+20)
            if L+self.x>self.size-6:self.x=8;self.y+=self.px+5
            assert self.y+self.px+3<self.size,(self.name,self.y,self.size,value)
            x=self.x;y=self.y
            self.q.text((x+L//2,y+self.px*.49),value,fill='#'+self.ink,font=f,anchor='mm')
            self.labels[value]=(x/self.size,1-(y+self.px)/self.size,(x+L)/self.size,1-y/self.size)
            self.x+=L+5
        return self.labels[value]
    def ink_on(self,b,value,centre,w,h=None,right=X,up=Z):
        uv=self.rect(value)
        if h is None:h=w*(uv[3]-uv[1])/(uv[2]-uv[0])
        b.panel(centre,np.array(right)*w,np.array(up)*h,self.m,uv)
    def finish(self):
        if not self.labels:return
        f=work/(self.name+'-'+args.tag+'.png')
        self.im.save(f)
        n=self.m.node_tree;b=n.nodes['Principled BSDF']
        im=loadpic(n,f)
        link(n,im,0,b,'Base Color')
        if self.power:
            link(n,im,0,b,'Emission Color');b.inputs['Emission Strength'].default_value=self.power
            self.m.cycles.emission_sampling='NONE'
class Print:
    def __init__(self):
        self.grave=Atlas('service','242929','D7D5C4',.137,3072,74)
        self.rub=Atlas('keys','212427','DCD8C9',.216,1536,58)
        self.id=Atlas('plate','B9AE94','252525',.075,2048,82)
        self.light=Atlas('ops','252829','FFE3B3',1.89,1536,64)
        self.lbl=Atlas('labels','424343','D2CCBC',.119,2048,76)
        self.warn=Atlas('warning','E5AD5D','1C2224',.12,1024,61)
    def finish(self):
        for a in vars(self).values():a.finish()
# Deliberately separated surfaces. The same worn steel scan is sampled in
# component coordinates on cast paint, rails and brushed metal.
lacquer=matte('Powder coat / graphite','404346',.51,.293,.632)
front=matte('Rack casting / warm grey','77766D',.431,.49,.519)
soot=matte('Brushed gunmetal','272D31',.361,.697,.574)
sides=matte('Oxidised blue-grey paint','455760',.487,.364,.664,'metal_plate_02',.72)
rail=matte('Rack rails','888883',.27,.844,.451,'metal_plate_02',1.629)
rubber=shade('Compliant bushing','1C1E20',.53,.018,.328)
paperwhite=shade('Laser print stock','D8D0AE',.724,.0,.189)
key=shade('ABS keycap','252729',.431,.016,.28)
ivory=shade('Aged PBT','B9B498',.421,.018,.412)
vitreous=shade('Pilot surface','28241F',.171,.476,.197,coat=.331)
amberkey=shade('Amber light pipe','FFA448',.18,.025,emit=3.37,coat=.127)
unlit=shade('Unpowered indicator','3A4340',.253,.076,.168,coat=.251)
standby=shade('Hold','F7D377',.24,.057,emit=1.92,coat=.151)
stoplamp=shade('Stop','FD4311',.18,.047,emit=3.89,coat=.194)
sage=shade('Jade pilot','6DEEB3',.211,.028,emit=4.21,coat=.167)
dustblue=shade('Blue handle','234965',.367,.334,.274)
heater=shade('Inconel spiral','9C7554',.32,.75,.366)
tan=shade('Amber finger cap','C87929',.341,.171,.163)
wire=shade('Patch cord','16222D',.387,.05,.115)
insul=shade('Signal orange','B35C34',.372,.09,.177)
sil=shade('Braided jacket','665946',.503,.091,.308)
absblack=shade('Carbon black','101114',.655,.025)
umber=shade('Anodic dye','512C14',.412,.58,.173)
hole=shade('Cable chase','070A0D',.704)
def screenlamp(pos,target,rgb,power,w,h=None):
    x=area('Luminous set',pos,target,power,rgb,w,h)
    x.visible_glossy=False;x.visible_camera=False
    return x
def crosshead(b,p,r=.0031,axis=F,m=steel,s=.0):
    q=np.asarray(p);d=np.asarray(axis)
    b.cylinder(q-.0006*d,q+.000739*d,r,m,18,.00031)
    m0=ortho(d)@rz(s)
    for z in (0.,pi*.5):
        b.cube(q+.000765*d,(1.36*r,.26*r,.000069),silicone,orient=m0@rz(z))
def emitter(b,c,k,m=hole,r=.0036,n=20):
    q=np.asarray(c)
    b.cylinder(q,q+.0021*F,r*1.416,m,n,.00049)
    b.cylinder(q+.0021*F,q+.00376*F,r,hue(k),n,.00056,r2=r*.891)
    if k not in (0,1):
        b.cylinder(q+.00376*F,q+.00382*F,r*.67,lamp if k==3 else hue(k),n)
