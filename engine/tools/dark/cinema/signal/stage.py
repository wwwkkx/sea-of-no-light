"""AresW prop shop. Units are metres. Right handed, Y up, Z towards audience.
A camera, projection matrix, material-locked finishes, lens diaphragm and area spill
are shared by the receiver bench, the control gallery and Seven's pressure window.
"""
from pathlib import Path
import os,sys,re,math,time,subprocess as sp,hashlib,json,functools,shutil
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import moderngl as gl
from instruments import P,Optical,Theater,font,rng
HERE=Path(__file__).resolve().parent
PI=np.pi
TAU=2*PI
def v(*q):return np.array(q,dtype='f4')
X,Y,Z=np.eye(3,dtype='f4')
def unit(p):
    return p/np.maximum(np.linalg.norm(p,axis=-1,keepdims=True),1.e-14)
def ax(a,b,angle):
    x=unit(np.cross(a,b));a=unit(a);b=unit(np.cross(x,a))
    c,s=math.cos(angle),math.sin(angle)
    d=np.stack([a,b,x],axis=1)
    return d@np.array([[c,-s,0],[s,c,0],[0,0,1]],'f4')@d.T
def cs(ang):return math.cos(ang),math.sin(ang)
def almost(a,b,u):return (1-u)*a+u*b
def camera(position,look,fov,roll=0):
    pos=np.array(position,dtype='f4');aim=np.array(look,dtype='f4')
    f=unit(aim-pos);ri=unit(np.cross(f,Y));up=unit(np.cross(ri,f))
    c,s=cs(roll*PI/180)
    fscale=1/math.tan(math.radians(fov*.5));near=.012;far=160
    mat=np.eye(4,dtype='f4')
    mat[:3,:3]=np.stack([ri*c-up*s,up*c+ri*s,-f])
    mat[:3,3]=-mat[:3,:3]@pos
    pr=np.zeros((4,4),dtype='f4')
    pr[0,0]=fscale*9/16;pr[1,1]=fscale;pr[2,2]=(far+near)/(near-far);pr[2,3]=2*near*far/(near-far);pr[3,2]=-1
    # OpenGL readback row zero is the TOP of the negative.
    pr[1,1]*=-1
    return pr@mat,mat[:3,:3],np.linalg.norm(aim-pos)
def rgb(c):
    if isinstance(c,str):return np.asarray(list(bytes.fromhex(c)),'f4')*(1/255.)
    return np.asarray(c,'f4')
@functools.lru_cache(128)
def cube():
    tab=[]
    for u,w in [(X,Y),(Y,Z),(Z,X)]:
        for s in [1.,-1.]:
            n=np.cross(u,w)*s
            for i,j in [(-1,-1),(1,-1),(1,1),(-1,-1),(1,1),(-1,1)]:
                tab.append([*(n+u*i+w*j),*n,i*.5+.5,.5-.5*j])
    return np.array(tab,'f4')
@functools.lru_cache(160)
def cylinder(n,openends,ratio,invert):
    h=np.linspace(0,TAU,n+1,dtype='f4')
    c=np.stack([np.cos(h),np.sin(h),h*0],axis=-1)
    ns=c.copy()
    if invert:ns*=-1
    def face(p,n,u):
        return np.concatenate([p,n,u],axis=-1)
    uv=np.stack([h/TAU,h*0],axis=-1)
    p=face(c-Z,ns,uv);q=face(c*ratio+Z,ns,uv+[0,1])
    result=[p[:-1],p[1:],q[1:],p[:-1],q[1:],q[:-1]]
    if not openends:
        for r,s in [(1,-1),(ratio,1)]:
            n=c*0+s*Z
            p=face(r*c+n,n,c[:,:2]*[.5,-.5]+.5)
            t=face(n,n,c[:,:2]*0+.5)
            result.extend((p[:-1],t[1:],p[1:]))
    return np.stack(result,axis=1).reshape(-1,8).astype('f4')
@functools.lru_cache(100)
def ringprim(n):
    h=np.linspace(0,TAU,n+1,dtype='f4')
    c=np.stack([np.cos(h),np.sin(h),h*0],axis=-1)
    i=np.arange(n)
    idx=np.stack([i,i+1,i+1,i,i+1,i]).T.ravel()
    return c[idx],np.tile([0,0,1,0,1,1],n).astype('f4')[:,None],h[idx,None]/TAU
def frameZ(direction):
    n=unit(direction)
    ref=Y if abs(n[1])<.92 else -Z
    u=unit(np.cross(ref,n));w=np.cross(n,u)
    return np.stack([u,w,n],axis=1)
STEEL='778082'; RUB='171B1D'; GUN='363F41';PC='444A4A';PANEL='2A3030';RED='B44120'; AL='929899';LABEL='D1CEBB';BRONZE='9B7754'
WARM=(1.,.57,.266);COOL=(.212,.698,.765);WHT=(.73,.835,.84);ORANGE=(1.,.16,.027);GREEN=(.17,.79,.51)
I=np.eye(3,dtype='f4')
class Props:
    def __init__(self):
        self.arr=[];self.gens=np.random.default_rng(7915)
    def part(self,pr,p,dim,mat,kind=0,rot=I,rough=.47,metal=.1,glow=0,edge=0):
        # kind: 0 paint, 1 receiver glass, 2 active key, 3 screen print,
        # 4 wall glass, 5 mini scope, 6 brushed, 7 nameplate, 8 flight glass, 9 cloth.
        n=len(pr);a=np.empty((n,22),np.float32);dims=np.asarray(dim,'f4')*.5
        a[:,:3]=(pr[:,:3]*dims)@rot.T+p
        a[:,3:6]=pr[:,3:6]@rot.T
        a[:,6:8]=pr[:,6:8];a[:,8:11]=rgb(mat)
        a[:,11:15]=[kind,rough,metal,glow]
        a[:,15:18]=pr[:,:3];a[:,18:21]=dims;a[:,21]=edge
        self.arr.append(a)
    def box(self,p,d,c=PC,k=0,rot=I,r=.47,m=.14,e=0,b=.00065):
        self.part(cube(),p,d,c,k,rot,r,m,e,b)
    def rect(self,p,x,y,c,k=0,r=.43,m=.12,e=0):
        x=np.asarray(x);y=np.asarray(y)
        a=cube()[:6].copy();a[:,2]=0.
        self.part(a,p,(np.linalg.norm(x),np.linalg.norm(y),1.),c,k,np.stack([unit(x),unit(y),unit(np.cross(x,y))],1),r,m,e)
    def cyl(self,p,q,r,c=PC,n=22,k=0,rough=.39,m=.5,e=0,opened=False,ratio=1.,inv=False):
        p=np.asarray(p);q=np.asarray(q)
        self.part(cylinder(n,opened,ratio,inv),(p+q)*.5,(2*r,2*r,np.linalg.norm(p-q)),c,k,frameZ(q-p),rough,m,e)
    def ring(self,p,axis,r,inner,c=GUN,k=0,n=56,rough=.46,m=.46,e=0):
        d,s,u=ringprim(n)
        radius=1+(inner/r-1)*s
        pr=np.concatenate([d*radius,0*d+Z,u,s],-1)
        self.part(pr,p,(2*r,2*r,1.),c,k,frameZ(axis),rough,m,e)
    def button(self,p,r,d,c,n=16,**args):self.cyl(p,p+d*Z,r,c,n,**args)
    def pipe(self,pts,r,c,faces=12):
        for a,b in zip(pts,pts[1:]):self.cyl(a,b,r,c,faces)
    def screw(self,p,r=.0022,face=Z,coat=STEEL):
        p=np.array(p,'f4');a=frameZ(face)
        self.cyl(p,p+.2*r*face,1.25*r,RUB,18)
        self.cyl(p+.2*r*face,p+.48*r*face,r,coat,18,m=.76,rough=.34,ratio=.81)
        self.cyl(p+.48*r*face,p+.497*r*face,.445*r,RUB,6,m=.1)
        self.cyl(p+.497*r*face,p+.506*r*face,.291*r,PANEL,6)
    def lamp(self,p,c,rad,power):
        self.button(p,rad*1.53,rad*.16,RUB)
        self.button(p+rad*.16*Z,rad*1.25,rad*.3,GUN)
        self.button(p+rad*.31*Z,rad,rad*.77,c,16,k=2,m=.09,rough=.21,e=power,ratio=.75)
    def knob(self,p,r,turn,ink=GUN):
        self.button(p,r*1.12,r*.21,RUB,32)
        self.button(p+.21*r*Z,r,r*.77,ink,36,rough=.39,m=.49)
        for a in np.arange(0,TAU,TAU/33):
            c,s=cs(a)
            self.box(p+r*v(c,s,.61),r*v(.075,.076,.69),PANEL,rot=ax(X,Y,a))
        self.button(p+r*.98*Z,r*.976,r*.094,GUN,40,ratio=.931)
        c,s=cs(turn)
        self.box(p+r*v(.64*c,.64*s,1.083),r*v(.53,.108,.012),LABEL,rot=ax(X,Y,turn),b=0)
    def data(self):return np.concatenate(self.arr).tobytes()

def cassettes(b,x,y,z,w,h,rows,depth=.15):
    b.box((x,y,z-depth*.57),(w+.02,h+.02,depth),RUB)
    for i in range(rows):
        py=y+h*((i+.5)/rows-.5)
        c=(PC,GUN,'242B2E','4A4F4D')[i%4]
        b.box((x,py,z-depth*.5),(w,h/rows*.955,depth),c,m=.25,b=.002)
        for g in [-1,1]:
            b.screw(v(x+g*(w*.481),py,z),min(w*.009,.007))
        if i%3==1:
            b.rect(v(x,py,z+.0007),w*.721*X,h/rows*.69*Y,WHT,5,e=.63)
        else:
            for k in range(9):
                b.lamp(v(x+w*(k*.032-.111),py+h/rows*.17,z),(COOL,GREEN,ORANGE,WARM)[(i+k//2)%4],w*.0061,(1.3 if (i+k*7)%5<2 else .02))
            b.knob(v(x-w*.32,py,z),w*.054,i*6.11)
            b.box((x+w*.32,py,z),(.12*w,h/rows*.47,.01),RUB)
            b.box((x+w*.32,py+.002,z+.012),(.087*w,h/rows*.31,.036),RED)
            for j in range(12):
                b.box((x+w*(-.17+j*.028),py-h/rows*.214,z+.0002),(.015*w,h/rows*.22,.001),RUB,b=.0002)

def bench():
    b=Props()
    w=.72;h=.405
    b.box((0,0,-.093),(.832,.53,.174),'333A3A',m=.22,b=.006)
    b.box((0,0,-.018),(.8,.478,.041),RUB,m=.06,b=.004)
    b.box((0,0,-.008),(.774,.441,.017),'181D20',m=.12)
    b.rect(v(0,0,.004),X*w,Y*h,(1,1,1),1,r=.213,m=.06,e=1)
    for s in [-1,1]:
        b.box((s*.400,0,.0075),(.043,.513,.035),'464B47',r=.56,m=.3,b=.003)
        b.box((s*.3758,0,.006),(.006,.438,.02),GUN,m=.4,b=.001)
        b.box((s*.3674,0,.004),(.011,.438,.012),RUB,m=.05,b=.001)
        b.box((0,s*.245,.0075),(.753,.057,.035),'393E3B',m=.21,b=.0038)
        b.box((0,s*.210,.006),(.747,.011,.017),PANEL,m=.1,b=.001)
        b.box((0,s*.222,.018),(.745,.001,.005),'141D1C',b=.0002)
        for t in (-1,1):
            b.screw(v(s*.3985,t*.227,.025),.0046)
            b.screw(v(s*.359,t*.249,.025),.0028)
        for t in range(19):
            b.box((s*.402,.07-.009*t,.0251),(.017,.0032,.0005),RUB,r=.84,m=.01,b=.00031)
        # Rack handles, with feet bolted to the side rails.
        for a in (-1.,1.):
            p=v(s*.403,a*.149,.024)
            b.cyl(p,p+.014*Z,.012,RUB,20)
            b.cyl(p+.014*Z,p+.049*Z,.0077,GUN,19)
            b.cyl(p+.044*Z,p+.055*Z,.0082,STEEL,21)
        b.cyl(v(s*.403,-.15,.049),v(s*.403,.15,.049),.0078,GUN,19)
        b.cyl(v(s*.403,-.113,.049),v(s*.403,.113,.049),.0098,'22231F',24,m=.021)
    # Transmissive panel legends are painted on the metal sheet.
    b.rect(v(-.169,-.249,.0251),.309*X,.030*Y,LABEL,3)
    for j,color in enumerate([GREEN,GREEN,COOL,ORANGE]):
        b.lamp(v(-.05+j*.022,.248,.025),color,.0031,(.7,.053,1.48,.57)[j])
    for k in range(3):b.knob(v(.18+k*.062,-.249,.025),.0153,1.82-.51*k)
    for j in range(5):
        b.box((.033+j*.024,-.249,.029),(.018,.021,.015),RUB)
        b.box((.033+j*.024,-.248,.036),(.014,.016,.013),GUN if j!=4 else RED)
        b.box((.033+j*.024,-.244,.042),(.009,.0019,.001),WARM,2,e=.12 if j<3 else 1.4)
    # Worn foot, cables, rails and adjacent receiver drawers, not a flat surround.
    b.box((0,-.331,-.089),(.26,.12,.133),RUB)
    b.box((0,-.372,-.03),(2.7,.045,1.01),GUN,r=.32,m=.61,b=.006)
    for j in range(22):b.box((.104+j*.01,.25,.026),(.004,.017,.002),RUB,b=.0004)
    for j in range(9):
        x=-.24+.016*j
        b.pipe([v(x,-.264,-.099),v(x-.012,-.318,-.104),v(x-.085,-.344,-.11),v(x-.306,-.346,-.31)],.0062,RUB)
    cassettes(b,.696,-.017,-.093,.463,.729,8)
    cassettes(b,-.752,-.022,-.298,.47,.61,7)
    b.box((0,.1,-1.19),(4.,2.,.26),'333F3D')
    for j in range(41):
        b.box((-1.95+j*.10,.12,-.99),(.018,1.96,.056),GUN,m=.48)
    # Angled shade with working lamp above the console.
    b.box((-.19,.443,-.462),(.88,.091,.2),'192225',b=.006)
    b.box((-.19,.393,-.401),(.84,.009,.047),WHT,2,e=4)
    b.box((.62,.371,-.373),(.294,.004,.023),WARM,2,e=2.4)
    a=ax(Y,Z,-.27)
    b.box((0,-.319,.254),(.737,.049,.311),PC,rot=a,m=.37,b=.004)
    for i in range(7):
        for j in range(27):
            x=(j-13)*.025
            p=v(0,-.319,.254)+a@v(x,.03,(i-3)*.024)
            b.box(p,(.022,.014,.021),('232421' if (i+j)%17 else '714937'),rot=a,b=.0018)
            if i==0 and j%4==0:b.box(p+.008*(a@Y),(.01,.002,.003),WARM,2,rot=a,e=.53)
    for i in range(9):
        x=-.482+.013*i
        b.pipe([v(x,-.35,.049),v(x-.039,.14,.065),v(x-.024,.37,-.333)],.005,BRONZE if i==1 else RUB)
    return b

def gallery():
    b=Props()
    w,h=10.8,4.608
    b.box((0,0,-.359),(19,9,.58),'2A332F',r=.68)
    b.box((0,0,-.072),(11.223,5.1,.133),RUB,b=.035)
    b.rect(v(0,0,.012),X*w,Y*h,(1,1,1),4,r=.358,e=1.)
    for s in (-1,1):
        b.box((s*5.484,0,.078),(.16,4.871,.163),GUN,b=.016)
        b.box((0,s*2.391,.057),(10.803,.16,.152),PANEL,b=.012)
        for j in range(16):
            b.screw(v(s*5.487,-2.275+j*.306,.159),.014)
            b.screw(v(-5.184+j*.688,s*2.39,.134),.014)
        b.box((s*6.91,-.15,.187),(2.2,8,.48),PANEL,m=.4)
        for i in range(11):
            b.box((s*(5.864+i*.128),.06,.47),(.053,7,.136),'3A4543',r=.54,m=.23,b=.016)
        for i in range(6):
            x=s*(5.696+i*.046)
            b.cyl(v(x,-3.25,.282),v(x,3.81,.282),.0193,BRONZE if i==2 else GUN,12)
        for j in range(4):
            x=s*(.94+1.525*j)
            b.box((x,2.79,.38),(1.429,.18,.489),RUB,b=.019)
            b.box((x,2.682,.49),(1.282,.024,.041),WHT,2,e=(1.81,.158,2.03,1.26)[(j+int(s))%4])
            b.box((x,2.75,.622),(1.293,.009,.008),COOL,2,e=.64)
        for j in range(2):
            b.box((s*5.88,-1.891+3.457*j,.605),(.065,.743,.07),WARM,2,e=5.2)
        for j in range(9):
            b.cyl(v(-7.1,3.03+.082*j,.21),v(7.1,3.03+.082*j,.21),.038,STEEL,12)
        b.box((s*4.09,-2.632,.227),(1.842,.018,.025),WARM,2,e=1.6)
    b.box((0,-3.22,3.867),(19,.148,7.9),GUN,r=.19,m=.42)
    for row in range(3):
        z=2.18+row*1.876
        b.box((0,-2.482+row*.24,z),(12.9,.165,.774),PANEL,b=.015)
        for j in range(-4,5):
            x=j*1.435+.272*row+.31
            y=-2.469+row*.242
            b.box((x,y-.291,z),(.113,.68,.312),GUN,b=.015)
            b.box((x,y+.314,z-.046),(.832,.48,.092),RUB,b=.008)
            b.rect(v(x,y+.314,z+.007),.781*X,.428*Y,COOL,5,e=.322 if (j+row)%4 else .054)
            b.box((x+.002,y+.116,z),(.151,.163,.043),RUB)
            for k in range(5):
                b.lamp(v(x-.376+k*.077,y+.086,z+.009),WARM if k<2 else GREEN,.006,.97 if (k+j)%3 else .04)
            if (j+row)%3!=1:
                p=v(x+.492,y+.11,z+.175)
                q=p+v(.062,.471,0)
                h=q+v(-.247,.243,-.231)
                b.cyl(p,q,.017,GUN,10);b.cyl(p-.046*X,q-.046*X,.013,GUN,10)
                b.cyl(q,h,.019,PC,10)
                b.cyl(q-.074*X,q+.033*X,.029,GUN,16)
                b.cyl(h-.053*X,h+.042*X,.032,STEEL,16)
                b.box(h,(.367,.067,.121),PC,b=.015)
                b.box(h-.037*Y,(.32,.008,.057),WARM,2,e=1.7 if j%3 else .12)
            if (row+j)%3!=0:
                # Empty chair backs and headrest bars.
                p=v(x+.163,y+.037,z+1.11)
                b.box(p,(.609,.642,.093),RUB,b=.057)
                b.box(p+.303*Y,(.176,.236,.061),GUN,b=.014)
                b.box(p+.424*Y,(.391,.141,.132),RUB,b=.032)
        b.box((0,-2.67+row*.24,z),(13.02,.008,.01),WARM,2,e=.26)
    return b

VS="""#version 430
in vec3 pos,nn,base,local,dimensions;
in vec2 st;
in vec4 options;
in float bevel;
out vec3 P,N,C;
out vec2 U;
out vec4 M;
out vec3 L,D;
out float B;
uniform mat4 transform;
void main(){
    P=pos;N=nn;C=base;U=st;M=options;L=local;D=dimensions;B=bevel;
    gl_Position=transform*vec4(pos,1.);
}"""
POST="""#version 430
void main(){
    gl_Position=vec4(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.,0.,1.);
}"""
def lettering():
    im=Image.new('RGBA',(2100,204))
    d=ImageDraw.Draw(im)
    d.text((12,103),"AW    /    PHOTONICS",font=font(116,"H"),fill="#ECEADA",anchor="lm")
    d.line((1116,36,1116,164),fill="#BABFB0",width=7)
    d.text((1196,106),"LC–74   RX",font=font(121,"M"),fill="#B8C0C1",anchor="lm")
    return im
def rig(t):
    if t<7.25:
        # A small curved dolly track around the left end of the workstation.
        k=t/7.25
        p=v(-.489+.248*k,.119-.077*k,1.126-.334*k)
        aim=v(-.035+.029*k,-.009+.008*k,0)
        return p,aim,32.1,-1.18+.88*k,-.183*(1.-rng(t/1.46)),42.,1.06
    if t<13.75:
        k=(t-7.25)/6.5
        p=v(.338-.217*k,-.071+.056*k,.699+.118*k)
        aim=v(.003+.021*k,-.057+.036*k,.0)
        return p,aim,29.60,1.13-.64*k,.105-.138*rng((k-.313)/.593),26.,1.01
    if t<27.875:
        k=(t-21.5)/6.375
        p=v(-5.303+2.22*k,-1.041+.74*k,6.74+1.22*k)
        aim=v(-1.49+.17*k,-.852+1.048*k,0)
        return p,aim,22.24,-.632+.74*k,.0,138.,1.07
    if t<36:
        k=(t-27.875)/8.125
        p=v(1.21-1.107*k,-.268-.317*k,11.523+1.664*k)
        aim=v(-.029+.023*k,-.139-.616*k,0)
        return p,aim,34.8,.26-.175*k,0.,224.,1.104
    from window import inside
    return inside(t)
def play(p,key,value):
    if key in p:p[key].value=value
def rawtex(ctx,im,repeat=True):
    if isinstance(im,Image.Image):
        texture=ctx.texture(im.size,len(im.getbands()),im.tobytes(),alignment=1)
    else:
        texture=ctx.texture((im.shape[1],im.shape[0]),im.shape[2] if im.ndim==3 else 1,im.tobytes(),alignment=1)
    texture.build_mipmaps()
    texture.filter=gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR
    texture.repeat_x=texture.repeat_y=repeat
    texture.anisotropy=4
    return texture
class Camera:
    def __init__(self,scene,w=3840):
        self.w=w;self.h=w*9//16;self.scene=scene
        self.ctx=c=gl.create_standalone_context(require=430)
        print('Lens',w,scene,c.info['GL_RENDERER'],flush=True)
        self.settex=[]
        if scene==0:
            self.display=Optical();prop=bench();ink=lettering()
        elif scene==1:
            self.display=Theater();prop=gallery();ink=lettering()
        else:
            from window import port,warning
            self.display=None;prop=port();ink=warning()
        code=(HERE/'set.frag').read_text('utf8')
        if scene==2:
            code=code.replace('#version 430','#version 430\n#define WINDOW').replace('#include "window.glsl"',(HERE/'window.glsl').read_text('utf8'))
        else:code=code.replace('#include "window.glsl"','')
        self.prg=p=c.program(vertex_shader=VS,fragment_shader=code)
        self.film=c.texture((w,self.h),4,dtype='f2')
        self.film.repeat_x=self.film.repeat_y=False
        self.depth=c.depth_renderbuffer((w,self.h))
        self.neg=c.framebuffer([self.film],self.depth)
        self.out=c.texture((w,self.h),4,dtype='f1')
        self.final=c.framebuffer([self.out])
        self.lens=lens=c.program(vertex_shader=POST,fragment_shader=(HERE/'lens.frag').read_text('utf8'))
        self.lens['film'].value=0
        self.post=c.vertex_array(lens,[])
        self.buf=c.buffer(prop.data())
        self.mesh=c.vertex_array(p,[(self.buf,'3f 3f 2f 3f 4f 3f 3f 1f','pos','nn','st','base','options','local','dimensions','bevel')])
        self.terminal=rawtex(c,self.display.im if self.display else Image.new('RGB',(32,32),'black'),False)
        self.settex=[('screen',self.terminal),('paint',rawtex(c,ink,False)),
            ('shop',rawtex(c,Image.open(P/'scans/metal_plate_02_Diffuse.jpg').convert('RGB'))),
            ('patina',rawtex(c,np.fromfile(HERE.parents[3]/'Assets/Solar/Resources/SolPatina.bytes','u1').reshape(1024,1024,4))),
            ('room',rawtex(c,Image.open(P/'scans/green_metal_rust_Diffuse.jpg').convert('RGB')))]
        if scene==2:
            from window import texture_pack
            self.settex+=texture_pack(c)
        for i,(k,tex) in enumerate(self.settex):play(p,k,i)
        play(p,'scene',scene);play(lens,'scene',scene);play(p,'size',(self.w,self.h))
    def frame(self,t):
        p=self.prg;c=self.ctx
        if self.display is not None:
            frame=self.display.frame(t)
            self.terminal.write(frame.tobytes(),alignment=1)
            self.terminal.build_mipmaps()
        position,aim,angle,roll,focus,pupil,exposure=rig(t)
        mat,basis,distance=camera(position,aim,angle,roll)
        p['transform'].write(mat.T.copy().tobytes())
        p['eye'].value=tuple(position)
        p['forwardAxis'].value=tuple(-basis[2,:])
        play(p,'elapsed',float(t));play(p,'instant',float(t-84.375))
        if self.scene==2:
            from window import state
            state(p,t)
            from window import pose
            idx=int(np.clip((t-84.375)*24,0,143))
            _,sun,m=pose(idx)
            s=m.T@sun
            uv=mat@np.r_[position+np.array([s[0],s[1],-s[2]]),1.]
            pt=position[:2]+(position[2]+.0265)*s[:2]/s[2]
            visible=rng((.169-np.linalg.norm(pt))/.006)
            self.lens['sunlight'].value=(*(.5+.5*uv[:2]/uv[3]),visible)
        for i,(_,tex) in enumerate(self.settex):tex.use(i)
        c.enable_only(gl.DEPTH_TEST)
        self.neg.use();self.neg.clear(.00022,.00032,.00051,44.,depth=1.)
        self.mesh.render()
        c.enable_only(0)
        self.film.build_mipmaps(max_level=8)
        self.film.filter=gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR
        self.film.use(0)
        self.final.use()
        l=self.lens
        play(l,'focus',float(distance+focus));play(l,'pupil',pupil);play(l,'exposure',exposure);play(l,'t',t)
        self.post.render(vertices=3)
        return self.final.read(components=3,alignment=1)
    def close(self):
        for r in (self.mesh,self.buf,self.prg,self.neg,self.depth,self.film,self.post,self.lens,self.final,self.out,*[t for _,t in self.settex]):r.release()
        self.ctx.release()
SHOT={'pulse':(0,174,0),'registry':(174,330,0),'solution':(516,669,1),'gallery':(669,864,1),'window':(2025,2169,2)}
def shoot(name,w,tests,dest):
    a,b,scene=SHOT[name]
    root=P/'capture'/dest/name
    if tests is None:
        root.mkdir(parents=True,exist_ok=False)
    cam=Camera(scene,w)
    if tests is not None:
        for n in tests:
            now=time.perf_counter()
            raw=cam.frame((a+n+.5)/24)
            im=Image.frombytes('RGB',(cam.w,cam.h),raw)
            im.save(P/'tests'/f'{name}-{n}.jpg',quality=96,subsampling=0)
            print(n,round(time.perf_counter()-now,3),flush=True)
        cam.close();return
    sys.path.insert(0,str(HERE.parent))
    from cooling import Pacing
    from take import disk,video_check,sha,write
    thermal=Pacing(w)
    out=root/'take.mkv'
    thermal.gate(start=True)
    ff=sp.Popen(['ffmpeg','-loglevel','error','-nostdin','-n','-f','rawvideo','-pix_fmt','rgb24','-s',f'{w}x{cam.h}',
                 '-r','24','-i','pipe:0','-an','-c:v','libx264rgb','-preset','ultrafast','-qp','0','-g','96','-threads','3',str(out)],stdin=sp.PIPE)
    ts=time.perf_counter()
    try:
        for i in range(a,b):
            thermal.gate()
            rgb=cam.frame((i+.5)/24.)
            ff.stdin.write(rgb)
            if (i-a)%24==0 or i==b-1:
                print(name,i-a+1,b-a,round(time.perf_counter()-ts,2),'s',disk(root),'GiB',flush=True)
                pic=Image.frombytes('RGB',(cam.w,cam.h),rgb)
                pic.thumbnail((1056,594))
                pic.save(root/f"proof-{i-a:04d}.jpg",quality=94)
    finally:
        ff.stdin.close()
        ff.wait()
        cam.close()
    assert ff.returncode==0
    video=video_check(out,b-a,w,w*9//16)
    write(root/'shot.json',dict(name=name,frames=b-a,first=a,video=video,sha256=sha(out),timing=thermal.report(),
                                  seconds=time.perf_counter()-ts,engine='OpenGL 4.3 physical props and animated emission'))
if __name__=='__main__':
    import argparse
    ap=argparse.ArgumentParser()
    ap.add_argument('name',choices=list(SHOT),nargs='+')
    ap.add_argument('--width',type=int,default=3840)
    ap.add_argument('--tests',nargs='+',type=int)
    ap.add_argument('--dest',default='stage01')
    args=ap.parse_args()
    for name in args.name:shoot(name,args.width,args.tests,args.dest)
