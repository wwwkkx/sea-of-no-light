"""D-104 and R-87. A millimetre model for a maintenance bay and a firing room.
The same moulds and switch tooling are used in the editor rig and the production
instances. Local +Y points away from the typist. No system input hooks.
"""
from finishes import *
from console_controls import Board,Pointer,PITCH,MAKE,limit
from PIL import Image,ImageDraw
from functools import lru_cache
import math
def M(*a):return np.asarray(a,dtype=np.float32)*.001
def pad(b,c,d,m,r=0,rot=None,n=1):b.cube(M(*c),M(*d),m,.001*r,rot,n)
def shaft(b,p,q,r,m,n=16,br=0,r2=None):b.cylinder(M(*p),M(*q),r*.001,m,n,br*.001,None if r2==None else r2*.001)
def seal(b,p,d,R,r,m,n=28,k=8):b.hoop(M(*p),d,.001*R,.001*r,m,n,k)
def flex(b,pts,r,m,loop=False,detail=1):b.cable(M(*pts),.001*r,m,loop,detail)
def eased(x):return max(0.,min(1.,x))
polymer=shade('D104 / black PC-ABS grain','23272C',.473,.033,.336)
underside=shade('D104 / tool steel grey','363A3E',.485,.09,.481)
mask=shade('Solder resist / FR4','154138',.38,.135,.117,coat=.148)
pbt=shade('Two shot / smoked basalt','34393D',.519,.02,.27)
stem=shade('POM tactile slider','AB5D3F',.441,.03,.25)
brass=shade('Switch contact / gold on copper','DCB26A',.252,.817,.289)
nail=shade('Galvanised stabiliser','AEAD9C',.301,.74,.189)
steelcase=matte('Keyboard / phosphate steel','565D5F',.397,.428,.397)
frameal=matte('Extrusion / sandblasted aluminium','737776',.343,.639,.316)
diff=shade('Acetal / slide guide','D4CBB4',.452,.013,.32)
windowed=shade('Smoked PC top housing','616162',.297,.053,.413,coat=.213)
molded=shade('Flexible heatshrink','161817',.583,.015,.204)
mouseTop=shade('Silica PC shell','3F4348',.331,.129,.251,coat=.088)
edgeGlow=shade('Charging diode / soft green','76CFB4',.32,.047,emit=1.98)
service=shade('Inspection / graphite oxide','B96338',.463,.048,.244)
springSteel=shade('Nickel music wire','958E80',.337,.762,.328)
@lru_cache(4)
def letters(full,night):
    """Die legends laid into the curved top shell. Every top has its own UV island."""
    board=Board(full)
    palettes=[dict(ink=('525B60','EAE6D9'),stone=('CCCBBA','23282B'),oxide=('B45133','F8EAD3'),petrol=('3E6A70','FEF1D3')),
              dict(ink=('22262B','D5CFC2'),stone=('42464B','E2DFD1'),oxide=('B4492F','FFF2D4'),petrol=('315D66','F2F0D7'))]
    atlas=Image.new('RGB',(3072,2304),'#31353A')
    q=ImageDraw.Draw(atlas);uv={};styles={}
    for k in board.keys:
        x=(k.index%12)*256+128;y=(k.index//12)*256+128
        base,ink=palettes[int(night)][k.color]
        q.rectangle((x-127,y-127,x+127,y+127),'#'+base)
        u=min(1.,k.u/k.v);v=min(1.,k.v/k.u)
        w=round(230*u);h=round(230*v)
        uv[k.hid]=((x-w*.5)/3072,1-(y+h*.5)/2304,(x+w*.5)/3072,1-(y-h*.5)/2304)
        lines=k.label.split('\n'); fn='H'
        for j,label in enumerate(lines):
            if not label.strip():continue
            isarrow=label in ('↑','→','←','↓')
            isletter=4<=k.hid<=29
            size=round((79 if isletter else 87 if isarrow else 46 if len(label)>2 else 63)*min(1,u,v))
            px=max(11,size);style='S' if isarrow else ('N' if j==1 and k.hid>=89 else fn)
            while px>11 and font(px,style).getlength(label)>w*.782:px-=1
            x0=x-.211*w if isletter or len(lines)==2 and k.hid<89 else x
            y0=y-.186*h if isletter else y+h*(j*.371-.184) if len(lines)==2 else y
            q.text((x0,y0),label,font=font(px,style),anchor='mm',fill='#'+ink)
        if k.hid in (9,13,93):
            q.rounded_rectangle((x-27,y+72,x+27,y+77),2,fill='#'+ink)
        styles[k.color]=base
    path=work/f"double-mould-{int(full)}-{int(night)}.png";atlas.save(path,compress_level=1)
    m=shade('Legends / double shot '+str(len(board.keys))+' '+str(int(night)),'DDDDDD',.488,.022,.0)
    nt=m.node_tree;n=nt.nodes['Principled BSDF'];pic=loadpic(nt,path)
    link(nt,pic,0,n,'Base Color')
    co=nt.nodes.new('ShaderNodeTexCoord')
    micro=nt.nodes.new('ShaderNodeTexNoise');link(nt,co,'Object',micro,0)
    micro.inputs['Scale'].default_value=2582;micro.inputs['Detail'].default_value=1.72
    link(nt,scalar(nt,micro,.234,.366),0,n,'Roughness')
    bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.000023;bump.inputs['Strength'].default_value=.266
    link(nt,micro,'Fac',bump,'Height');link(nt,bump,0,n,'Normal')
    return uv,m,{name:shade('PBT / '+c,c,.494,.016,.123) for name,c in styles.items()}
def arc_coil(b,p,q,radius,wire_radius,turns,mat,samples=12):
    ax=M(*q)-M(*p);m=ortho(ax)
    t=np.linspace(0.,1.,int(turns*samples)+1)
    a=np.pi*2*turns*t
    # Two tightly wound closing turns. Free coils carry the deflection.
    g=.055 if turns>4 else .091
    l=np.interp(t,[0,1/turns,1-1/turns,1],[0,g,1-g,1])
    points=M(*p)[None]+.001*radius*(np.cos(a[:,None])*m[:,0]+np.sin(a[:,None])*m[:,1])+l[:,None]*ax
    b.cable(points,.001*wire_radius,mat,False,1)
def switch(b,moving,k,travel=0.,rig=False):
    """One bottom housing, four walls, Insulator, slider, spring and crosspoint.
    Mount plate 11.5–13 mm, board top at 7.8. The centre bore is never solid.
    """
    h=limit(travel)
    pad(b,(0,0,8.25),(13.72,13.72,.9),polymer)
    for s in [-1,1]:
        pad(b,(s*6.49,0,11.08),(.74,13.72,4.79),polymer)
        pad(b,(0,s*6.49,11.08),(12.24,.74,4.79),polymer)
        pad(b,(s*6.33,0,13.61),(2.08,15.06,1.22),underside)
        pad(b,(0,s*6.23,13.61),(10.59,2.6,1.22),underside)
        pad(b,(s*4.91,0,15.66),(1.17,10.88,3.64),windowed,.162)
        pad(b,(0,s*4.7,15.66),(8.65,1.49,3.64),windowed,.162)
        pad(b,(s*3.56,-.384,11.12),(.44,4.53,4.84),diff)
        pad(b,(0,s*6.014,14.94),(3.37,.83,2.21),windowed)
        shaft(b,(s*3.81,2.54,5.14),(s*3.81,2.54,8.9),.321,brass,8)
    # Two spring blades, the moving blade gets the tactile ramp's deflection.
    gap=.479*(1.-eased((h-1.14)/.86))
    for x in [-3.81,3.81]:
        pad(b,(x,3.251,10.18),(.396,2.174,2.96),brass)
    for x,y in [(-1.34,4.549),(1.34,3.774-gap)]:
        pad(b,(x,y,11.09),(3.79,.161,4.68),brass)
    shaft(b,(0,4.47,12.67),(0,4.163,12.67),.525,brass,10)
    shaft(b,(0,3.851-gap,12.67),(0,4.163-gap,12.67),.537,brass,10)
    if rig:
        # The inspection prop can have its keycap and cover removed. Model
        # the folded termination of each leaf right back to its through pin.
        pad(b,(-3.499,4.384,10.641),(.954,.486,3.39),brass,.044)
        pad(b,(3.201,3.774-gap,10.368),(.297,.16,2.753),brass,.034)
        pad(b,(3.536,3.586,9.218),(.834,.97,.33),brass,.035)
        # Spring lands retain the end turns without covering the plunger bore.
        b.spin(M(0,0,0),Z,[(.00149,.008693),(.00231,.008693),(.00231,.008779),
               (.00148,.008779),(.00148,.00949),(.00139,.00949),(.00139,.008693)],polymer,32,True)
        moving.spin(M(0,0,-h),Z,[(.00141,.018523),(.002333,.018523),(.002333,.018612),
                   (.00141,.018612)],stem,32,True)
        # The leading edge of the blade is at z=13.43 mm. From 1.14 to
        # 2 mm of downstroke the face advances by the contact gap, then
        # remains parallel to the plunger for 2 mm of overtravel.
        profile=[(2.391,14.57),(3.2145,14.57),(3.6935,15.43),
                 (3.6935,17.62),(2.941,18.69),(2.391,18.69)]
        for j in range(len(profile)):
            y,z=profile[j]; v,a=profile[(j+1)%len(profile)]
            moving.grid(M(*[[(x,q,t-h) for x in (2.42,1.46)]for q,t in [(y,z),(v,a)]]),stem)
        for sign,x in enumerate((1.46,2.42)):
            points=M(*[(x,y,z-h)for y,z in profile])
            faces=np.asarray([(0,1,2,3),(0,3,4,5)],'i')
            moving.add(stem,points,np.tile((2*sign-1,0,0),(6,1)),faces if sign else faces[:,::-1])
    arc_coil(b,(0,0,8.91),(0,0,18.39-h),1.974,.146,8.57,springSteel,24 if rig else 10)
    pad(moving,(0,0,19.13-h),(5.97,5.97,1.07),stem,.141)
    if rig:
        # One continuous cruciform with a short lead-in chamfer. Crossed
        # primitives would place two coincident faces inside the cap socket.
        def cruciform(a,c,z):
            contour=[(-c,-a),(c,-a),(c,-c),(a,-c),(a,c),(c,c),
                     (c,a),(-c,a),(-c,c),(-a,c),(-a,-c),(-c,-c)]
            return M(*[(x,y,z-h) for x,y in contour])
        foot=cruciform(1.982,.592,19.61);lip=cruciform(1.982,.592,24.976)
        tip=cruciform(1.872,.482,25.095)
        for a,c in [(foot,lip),(lip,tip)]:
            for i in range(12):
                other=(i+1)%12
                moving.grid(np.stack([a[[i,other]],c[[i,other]]]),stem)
        faces=np.asarray([(2,5,8,11),(0,1,2,11),(2,3,4,5),(5,6,7,8),(8,9,10,11)],'i')
        moving.add(stem,tip,np.tile((0,0,1),(12,1)),faces)
        moving.add(stem,foot,np.tile((0,0,-1),(12,1)),faces[:,::-1])
    else:
        for a in [0,pi*.5]:
            pad(moving,(0,0,22.35-h),(3.964,1.184,5.49),stem,.112,rz(a))
    shaft(moving,(0,0,14.215-h),(0,0,18.718-h),1.038,stem,12)
    for s in [-1,1]:
        pad(moving,(s*3.015,0,17.39-h),(.445,4.104,4.01),stem)
    if not rig:pad(moving,(0,3.246,16.163-h),(1.496,.616,2.157),stem,.189,rx(-.293))
    # Moulded stem sleeve. Two halves of the key with the same 4 mm stroke.
    moving.spin(M(0,0,0),Z,[(.00219,.02184-h*.001),(.002778,.02184-h*.001),
        (.002778,.026845-h*.001),(.00219,.026845-h*.001)],pbt,16,True)
    shaft(moving,(0,0,25.1-h),(0,0,26.824-h),2.395,pbt,16)
    if any(k.bars):
        x,y=k.bars;u=M(x,y,0)
        a=rz(pi*.5 if y else 0)
        t=b.local((0,0,0),a);m=moving.local((0,0,0),a)
        g=x+y
        for s in [-1,1]:
            pad(t,(s*g,0,12.83),(5.9,11.87,8.8),polymer,.38)
            pad(m,(s*g,0,19.58-h),(3.4,4.98,8.32),diff,.47)
            shaft(m,(s*g,0,23.031-h),(s*g,0,26.857-h),2.198,pbt,16)
        flex(t,[(-g,0,18.5-h),(-g,5.71,14.91),(-g+.871,6.39,14.72),(g-.871,6.39,14.72),(g,5.71,14.91),(g,0,18.5-h)],.676,nail)
def cap(b,k,m,wall,uv,travel):
    """Smooth rolled edge, hollow skirt and cylindrically dished or convex top.
    Logical UV coordinates follow the curvature. At 1u the skirt is 17.81 mm.
    """
    w,d=k.span;w*=.5;d*=.5
    x1=w-1.879;y1=d-1.964
    yoff=(.571,.421,.165,-.137,-.396,-.396)[k.row]
    angle=math.tan(math.radians(k.slope))
    z0=28.303+(.14,0,-.22,-.02,.496,.496)[k.row]-limit(travel)
    cols=(17 if k.u>1.99 else 11);rows=11
    a=np.r_[-1.,-.959,np.linspace(-.818,.818,cols-4),.959,1.]
    v=np.r_[-1.,-.959,np.linspace(-.818,.818,rows-4),.959,1.]
    U,VV=np.meshgrid(a,v)
    def contour(j,g,xr,yr):
        # Curvature near the corners is independent of the key length.
        x=j*xr;y=g*yr
        r=1.57
        p=np.maximum(0,np.abs(x)-xr+r);q=np.maximum(0,np.abs(y)-yr+r)
        e=np.maximum(0.,1.-r/np.maximum(.001,np.sqrt(p*p+q*q)))
        return x-np.sign(x)*e*p,y-np.sign(y)*e*q
    def height(x,y):
        return z0+angle*y+(.717*((x/x1)**2) if k.hid!=44 else .91*(1-(y/y1)**2))
    x,y=contour(U,VV,x1,y1)
    top=np.stack([x,y+yoff,height(x,y)],2)
    l,t,r,bt=uv
    pixels=np.stack([l+(r-l)*(.5+.5*U),t+(bt-t)*(.5+.5*VV)],2)
    b.grid(M(*top),m,False,pixels)
    def frame(z):
        return np.concatenate((z[0,:-1],z[:-1,-1],z[-1,:0:-1],z[:0:-1,0],z[0,:1]))
    a0=frame(U);a1=frame(VV)
    def edge(w1,d1,s):
        x,y=contour(a0,a1,w1,d1)
        return np.stack([x,y+yoff*s,height(x,y)],1)
    # Rings go from the underside back to the outer lip.
    strip=[]
    for dw,dd,ratio,zh,off in [(1.34,1.27,.83,None,1.56),(.876,.882,0,18.426,0),
            (.676,.686,0,18.16,0),(.219,.227,0,18.16,0),(0,0,.017,18.342,0),
            (.18,.184,.191,19.992,0),(1.063,1.144,.79,None,1.144),(1.244,1.327,.886,None,.571),
            (1.485,1.566,.968,None,.151)]:
        e=edge(w-dw,d-dd,ratio)
        if zh is not None:e[:,2]=zh-limit(travel)
        else:e[:,2]-=off
        strip.append(e)
    strip.append(frame(top))
    b.grid(M(*strip),wall)
    lower=top.copy()
    lower[:,:,0],lower[:,:,1]=contour(U,VV,w-1.34,d-1.27)
    lower[:,:,2]=height(lower[:,:,0],lower[:,:,1])-1.56
    lower[:,:,1]+=yoff*.83
    b.grid(M(*lower),wall,True)
    if k.hid in (9,13,93):
        pad(b,(0,-4.54+yoff,z0-.13-angle*4.54+.23),(4.56,.718,.36),wall,.143)

def grooves(b,holes,w=432.,h=126.):
    """Lay out the switch plate as rectangular ligaments around punched apertures."""
    levels=sorted({z for _,_,y0,y1 in holes for z in (y0,y1)}|{h*.5,-h*.5})
    for p,q in zip(levels,levels[1:]):
        if q<=p+.0001:continue
        a=-w*.5
        spans=sorted((x0,x1) for x0,x1,y0,y1 in holes if y0<=(p+q)*.5<y1)
        for l,r in spans+[(w*.5,w*.5)]:
            if l>a+.00001:
                pad(b,((a+l)*.5,(p+q)*.5,12.25),(l-a,q-p,1.50),steelcase)
            a=max(a,r)
def outline(b,board,night,full,receiver=False):
    w=22.5*PITCH+15.375 if full else 18.25*PITCH+15.375
    f=w/2
    shell=polymer if night else steelcase
    for sx in (-1,1):
        for sy in (-1,1):
            y=sy*55
            z=4.041+sy*2.071+2.642
            pad(b,(sx*(f-22.),y,4.047-.5*z),(24,12,z),rubber,1.16,rx(-math.atan(2.071/55.)),2)
        pad(b,(sx*(f-3.75),0,10.93),(7.5,139.9,14.8),shell,1.071,None,2)
        pad(b,(sx*(f-.028),0,8.63),(.16,137.2,.736),hole,.055)
        pad(b,(sx*(f-2.91),0,18.074),(1.34,136.24,.847),frameal,.276)
        pad(b,(0,sx*66.045,10.17),(w-14.87,7.935,13.146),shell,.904,None,2)
        pad(b,(0,sx*69.928,8.493),(w-16.042,.352,.607),absblack,.119)
        pad(b,(0,sx*63.366,16.727),(w-15.048,.978,.862),frameal,.217)
        for j in (-1,0,1):
            b.nut(M(j*(f-13),sx*66.03,16.7),Z,.00154,gun,.00046,True,12)
    pad(b,(0,0,5.104),(w-14.414,124.282,2.113),polymer,.694)
    pad(b,(0,0,7.0),(w-15.038,124.,1.6),mask,.32)
    # Small controller in the unused gap over the arrow cluster. The diode
    # row, flex header and matrix lines sit between the switch pins.
    breaks=[]
    for k in board.keys:
        x,y=k.x,k.y
        breaks.append((x-7.02,x+7.02,y-7.02,y+7.02))
        dx,dy=k.bars
        if dx or dy:
            for side in (-1,1):
                xx=x+side*dx;yy=y+side*dy
                breaks.append((xx-(3.34 if dx else 6.17),xx+(3.34 if dx else 6.17),
                    yy-(6.17 if dx else 3.34),yy+(6.17 if dx else 3.34)))
        for sx in (-1,1):seal(b,(x+sx*3.81,y+2.54,7.804),Z,.561,.138,brass,10,4)
        pad(b,(x,y-7.781,8.205),(2.459,.941,.81),polymer,.091)
        for sx in (-1,1):pad(b,(x+sx*1.342,y-7.781,8.154),(.333,.822,.721),nail)
    grooves(b,breaks,w-14.97,124.47)
    yctl=2.
    xctl=(16.71-(11.25 if full else 9.125))*PITCH
    pad(b,(xctl,yctl,8.535),(8.41,8.41,1.396),polymer,.321)
    for sx in (-1,1):
        for j in range(11):
            v=(j-5)*.654
            pad(b,(xctl+v,yctl+sx*4.687,8.11),(.235,1.119,.354),rail)
            pad(b,(xctl+sx*4.69,yctl+v,8.11),(1.12,.235,.354),rail)
    for j in range(7):
        pad(b,(0,-61.371+j*18.856,7.818),(w-15.3,.101,.027),brass)
    if full:
        x0=176.262
        pad(b,(x0,52.4,14.382),(71.19,15.97,2.764),shell,.935,n=2)
        for n,t in enumerate(('NUM','CAPS','SCR')):
            pad(b,(x0+(n-1)*20.47,53.4,15.953),(2.366,2.366,.543),green if n==0 else unlit,.246)
            pad(b,(x0+(n-1)*20.47,49.44,15.912),(6.47,.413,.24),ivory,.087)
    # Strain relief, ferrite bead and lead route at the back of the console.
    xx=25.4 if full else -136.2
    pad(b,(xx,69.809,12.18),(14.3,2.02,6.27),hole,.586)
    pad(b,(xx,71.106,12.18),(10.83,3.926,3.658),rail,.896,n=2)
    pad(b,(xx,79.281,12.18),(11.28,14.65,6.12),silicone,.979,n=2)
    for i in range(5):shaft(b,(xx,86.556+i*1.68,12.18),(xx,87.36+i*1.68,12.18),3.116-.143*i,rubber,14)
    if receiver:
        flex(b,[(xx,85,12.18),(xx,103,12.18),(-152,119,12),(-191,122,12),(-212,151,12),(-212,182,12)],1.876,wire)
    else:
        # The flexible length is routed in desk coordinates after placement.
        shaft(b,(xx,85.7,12.18),(xx,97.09,12.18),1.926,wire,16)
def build_board(b,full=True,night=True,pose=None):
    board=Board(full);uv,tops,walls=letters(full,night)
    # 2.16 degrees of rake. The rubber feet touch the writing surface.
    body=b.local(M(0,0,2.642),rx(math.atan(2.071/55.)))
    outline(body,board,night,full,not full)
    for k in board.keys:
        t=body.local(M(k.x,k.y,0))
        x=limit((pose or {}).get(k.hid,0))
        switch(t,t,k,x)
        cap(t,k,tops,walls[k.color],uv[k.hid],x)
    return board

def make_mouse(base,pad_present=True,buttons=(0,0,0),wheel=0):
    """M3. Two isolated rocker shells, tactile third button and a 24-step encoder.
    Closed layered case with a reusable millimetre loft. Z=0 is the skid surface.
    """
    if pad_present:
        pad(base,(0,0,1.36),(167,204,2.72),rubber,1.286,n=3)
        pad(base,(0,0,2.96),(166.5,203.5,.52),night,.241,n=2)
        for sign in (-1.,1.):
            flex(base,[(sign*81.39,-99,3.26),(sign*81.39,99,3.26)],.189,thread)
            flex(base,[(-81,sign*99,3.26),(81,sign*99,3.26)],.189,thread)
        for j in range(-1,2):
            pad(base,(-66.4+j*5.,-85.96,3.286),(1.46,9.-abs(j)*1.54,.103),gun,.023,rz(-.319))
    b=base.local(M(-6 if pad_present else 0,-4 if pad_present else 0,3.27 if pad_present else 0))
    # Parameter u is the lateral fraction of a varying teardrop section.
    def width(y):
        t=y/56.5
        envelope=abs(1.-min(.999999999,abs(t))**3.38)**.389
        return 31.*envelope*(1.-.096*peak((t-.221)/.463)+.029*peak((t+.459)/.341))
    def h(y):
        a=38.05-12.55*abs((y+12.27)/58.)**1.753
        return a-19.4*eased((-y-38)/18.59)**2.121-2.81*eased((y-49)/7.51)**2.0
    def crown(y,u,z=0):
        fall=(width(y)/31)**1.21*5.67*(abs(u)**2.27+.223*abs(u)**7)
        return (u*width(y),y,h(y)-fall+z)
    def softline(y):return min(crown(y,1)[2]-4.24,10.66+2.46*math.cos(y*.038)-4.17*eased((y-32)/24))
    def toe(x):
        return ((1-math.cos(x*pi))*.5)
    ys=np.array([56.49999*(2*toe(q)-1) for q in np.linspace(0,1,83)])
    for s in (-1.,1.):
        # Base pan, elastomer waist and upper sidewall have separate highlights.
        def sideface(kind):
            loft=[]
            for y in ys:
                w=width(y);h0=softline(y);h1=crown(y,s)[2];x=s*w
                if kind==0:section=[(.742,.476),(.816,.513),(.907,1.327),(.937,2.54),(.965,h0-1.577),(.961,h0-.814)]
                if kind==1:section=[(.961,h0-.814),(.952,h0-.604),(.956,h0-.066),(.949,h0+.347),(.954,h0+.589)]
                if kind==2:section=[(.954,h0+.589),(.976,h0+1.016),(.986,h0+.301*(h1-h0)),(.99,h0+.417*(h1-h0)),(.991,h1-2.107),(.989,h1-1.344),(.981,h1-.912)]
                if kind==3:section=[(.981,h1-.912),(.987,h1-.492),(.998,h1-.411),(1,h1-.283),(1,h1)]
                loft.append([(x*ratio,y,z)for ratio,z in section])
            b.grid(M(*loft),[polymer,gun,molded,absblack][kind],s>0)
        for j in range(4):sideface(j)
        for k in range(17):
            y=-17+k*1.668
            p=[(s*width(y+.81*t)*.991,y+.81*t,softline(y)+2.03+7.103*t)for t in np.linspace(0.,1.,7)]
            flex(b,p,.173,polymer)
    # Palm back and the two hinged button faces are led off the same datum.
    def top_patch(yf,yt,L,R,mat,push=0,n=45):
        loft=[];edge=[]
        for q in np.linspace(0.,1.,n):
            y=yf+(yt-yf)*toe(q)
            l=L(y);r=R(y)
            u=np.linspace(l,r,31)
            row=[crown(y,t, -push*eased((y-1.)/47))for t in u]
            loft.append(row)
        a=np.array(loft);b.grid(M(*a),mat)
        b.grid(M(*(a-[0.,0.,.815])),mat,True)
        for j in [0,-1]:
            p=a[:,j,:]
            b.grid(M(p-[0,0,.815],p-[0,0,.234],p),mat,j==0)
            p=a[j,:,:]
            b.grid(M(p-[0,0,.815],p),mat,j==-1)
    top_patch(-56.49999,1.134,lambda y:-1,lambda y:1,mouseTop,n=69)
    # In-mould AresW device mark follows the crown, rather than floating above it.
    def palm(x,y,h=.071):
        return crown(y,x/width(y),h)
    for x1,y1,x2,y2 in [
            (-8.,-30.2,-3.94,-22.7),(-3.94,-22.7,.1,-30.2),(-5.63,-27.5,-.92,-27.5),
            (-1.86,-22.7,1.68,-30.2),(1.68,-30.2,3.67,-25.86),(3.67,-25.86,5.56,-30.2),(5.56,-30.2,8.94,-22.7)]:
        u=np.linspace(0.,1.,16)
        flex(b,[palm(x1+(x2-x1)*a,y1+(y2-y1)*a,.007) for a in u],.493,rail)
    for sign in (-1,1):
        flex(b,[crown(y,sign*.998,-.627) for y in np.linspace(-47.,46.9,92)],.367,gun)
    for s in [-1,1]:
        z=.783*eased(buttons[0 if s<0 else 1])
        def cut(y):
            u=eased(min((y-9.989)/4.39,(40.744-y)/4.13))
            w=min(.93,(.486+4.43*math.sqrt(u*(2-u)))/width(y))
            return w
        top_patch(1.59,56.49999,(lambda y:cut(y)) if s>0 else (lambda y:-1),
                  (lambda y:1) if s>0 else (lambda y:-cut(y)),polymer,z,67)
    # Centre well: the two rockers never pass through the wheel.
    for y0,y1 in ((1.29,14.28),(35.,56.49999)):
        b.grid(M(*[[crown(y,u,-1.876)for u in np.linspace(-.232,.232,14)]for y in np.linspace(y0,y1,42)]),absblack)
    for s in (-1,1):
        throat=[]
        for y in np.linspace(14.28,35.,34):
            throat.append([crown(y,s*x/width(y),z)for x,z in
                [(3.99,-8.073),(3.99,-2.58),(4.068,-2.17),(4.362,-1.962),(4.718,-1.876),(6.22,-1.876)]])
        b.grid(M(*throat),absblack,s<0)
    for y in (14.28,35.):
        b.grid(M(*[[crown(y,x/width(y),z) for x in np.linspace(-4.46,4.46,10)] for z in [-8.12,-1.876]]),absblack,y>25.)
    flex(b,[crown(1.357,t,-.481) for t in np.linspace(-.99,.99,48)],.326,hole)
    # Engraved optical code disc, nitrile tread and side cap washers.
    y=24.65;z=26.71-.74*eased(buttons[2])
    shaft(b,(-13,y,z),(12.46,y,z),1.336,steel,18,.132)
    shaft(b,(-3.786,y,z),(3.786,y,z),8.418,gun,60,.443)
    shaft(b,(-3.461,y,z),(3.461,y,z),9.653,rubber,80,.701)
    for sign in (-1,1):
        seal(b,(sign*3.519,y,z),X,7.81,.262,frameal,62)
        for j in range(8):
            a=pi*j/4
            shaft(b,(sign*3.784,y+4.957*cos(a),z+4.957*sin(a)),(sign*3.879,y+4.957*cos(a),z+4.957*sin(a)),1.224,absblack,12)
    for j in range(48):
        a=pi*j/24+wheel
        pad(b,(0,y-9.655*sin(a),z+9.655*cos(a)),(5.94,.498,.445),polymer,.123,rx(a))
    # USB controller, optical lens stack, microswitches and pad cutouts.
    pad(b,(0,2,6.44),(39.67,79.9,1.49),mask,.47)
    pad(b,(0,-12,8.464),(12.2,14.739,2.583),polymer,.362)
    for i in range(8):
        for s in (-1,1):pad(b,(s*6.475,-16.07+1.287*i,7.77),(1.037,.5,.632),nail)
    for s in (-1,1):
        pad(b,(s*15.473,33.332,11.646),(5.928,12.71,8.937),hole,.25)
        # The pusher is formed against the underside of the rocker. At full
        # travel its top still has 0.76 mm of thermoplastic above it.
        push=.783*eased(buttons[0 if s<0 else 1])
        stroke=push*eased((36.82-1.)/47)
        pad(b,(s*15.473,36.82,16.608-.5*stroke),(2.47,3.524,.988-stroke),diff,.101)
        edge=[]
        for a in np.linspace(0,2*pi,27):
            x=s*15.473+1.377*cos(a)
            yp=36.82+1.812*sin(a)
            zmax=crown(yp,x/width(yp))[2]-.761-push*eased((yp-1.)/47)
            p0=(x,yp,17.102-stroke)
            edge.append([(s*15.473,36.82,17.102-stroke),p0,(x,yp,zmax),
                         (s*15.473,36.82,crown(36.82,s*15.473/width(36.82))[2]-.761-stroke)])
        b.grid(M(*edge),polymer,True)
    for y0,y1 in [(-56.49999,-6),(-6,7),(7,56.49999)]:
        ys0=np.linspace(y0,y1,36)
        if y0==-6:
            for s in (-1,1):
                b.grid(M(*[[(u*s,y,.476) for u in [6.,width(y)*.742]] for y in ys0]),polymer,s==1)
        else:b.grid(M(*[[(u*width(y)*.742,y,.476) for u in [-1,1]] for y in ys0]),polymer,True)
    pad(b,(0,.5,1.227),(12.,13.,1.482),gun,.541)
    pad(b,(0,.5,.476),(9.,10.5,.105),hole,.047)
    shaft(b,(0,1,.358),(0,1,1.168),3.8,vitreous,32,.277)
    for s in [-1.,1.]:
        for j in (-1.,1.):
            pad(b,(s*13.21,j*39.261,.315),(13.72,7.25,.623),diff,.311,rz(-s*j*.361),3)
            b.nut(M(s*12,j*28,.49),-Z,.001892,steel,.00039)
    # Captive tail with stepped flex boot. The plug enters the desk grommet.
    shaft(b,(0,53.08,8.46),(0,63.2,8.46),3.619,polymer,24,.42,2.331)
    for i in range(5):
        shaft(b,(0,56.86+i*1.451,8.46),(0,57.61+i*1.451,8.46),3.427-.15*i,gun,22,.146)
    if pad_present:
        path=bezier4(M(0,61.56,8.46),M(0,161.47,6.84),M(87.22,108,1.472),M(77.,186.21,2.11),30)
        # The second half is wired from this point to a dedicated jack.
        b.cable(path,.001696,wire)
    else:
        path=bezier4(M(0,61.56,8.46),M(0,167.92,7.61),M(158.71,164.,1.787),M(159,71,1.782),48)
        path+=bezier4(path[-1],M(159,-311,1.782),M(559,-256.1,1.782),M(519,101,1.78),75)[1:]
        path+=bezier4(path[-1],M(501,272,1.78),M(258,259,1.78),M(248,16.43,3.677),61)[1:]
        b.cable(path,.001696,wire)
        pad(b,(248,3.42,3.677),(15.654,27.22,7.242),rubber,1.33,n=3)
        pad(b,(248,-15.821,3.677),(12.,12.31,4.517),rail,.276,n=2)
        for s in (-1,1):pad(b,(248+s*2.81,-15.78,5.929),(1.881,1.717,.051),hole,.021)
    return Pointer()

enamel=matte('Counterweight / fired forest enamel','264442',.308,.263,.391,'metal_plate_02',2.53)
enamel.node_tree.nodes['Principled BSDF'].inputs['Coat Weight'].default_value=.387
innerWhite=shade('Alumina heat reflector','E3DCCA',.284,.12,.276,coat=.127)
lampStem=matte('Arm / faded military paint','3C4649',.416,.431,.43)
knurl=shade('Knurled thumbwheel','25282A',.412,.241,.407)
milk=shade('Frosted lens / 3100 K','FFD5A0',.237,.019,.121,emit=4.06)
coldmilk=shade('Frosted lens / unpowered','B2B3A9',.298,.044,.316)
def wire_station(b,keyboard,K,mouse,A):
    # Rotate with the peripheral, terminate in the fixed lower slot of the panel.
    for src,axis,dst,r,bead in [
        (keyboard+K@(M(0,0,2.642)+rx(math.atan(2.071/55.))@M(25.4,96.71,12.18)),K@Y,.0037,.001926,True),
        (mouse+A@M(71.,182.21,5.38),A@np.array([-.14,.99,0]),.3331,.001697,False)]:
        plug=np.array([dst,.048,.75728])
        # Rest on the desktop in the middle, pickup ahead of the connector.
        mid=(src+plug)*.5
        mid[2]=.74878 if bead else .74592
        delta=(plug[1]-src[1])*.164
        p=bezier4(src,src+axis*delta,mid-Y*delta,mid,38)
        p+=bezier4(mid,mid+Y*delta,plug-Y*.024,plug,38)[1:]
        b.cable(p,r,wire)
        if bead:
            b.cylinder(mid-Y*.0143,mid+Y*.0143,.004798,polymer,20,.001)
            for s in [-1,1]:
                b.hoop(mid+Y*(s*.0119),Y,.00473,.000239,gun,22,6)
        b.cube((dst,.0674,.75728),(.0237,.0063,.0156),silicone,.0027,n=2)
        b.cube((dst,.0623,.75728),(.0176,.0054,.0081),rail,.00143)
        b.cube((dst,.0558,.75728),(.0154,.0122,.0077),absblack,.0018,n=2)
        b.cylinder(plug-Y*.0076,plug+Y*.003,.00311,polymer,18,.0005)
        for j in range(3):b.hoop(plug-Y*(.00194*j+.00131),Y,.003,.000367,gun,18,5)

def pivot(b,x,z,w):
    shaft(b,(x,-w,z),(x,w,z),6.4,gun,28,.64)
    for side in (-1.,1.):
        v=w*side
        shaft(b,(x,v,z),(x,v+side*1.61,z),8.42,frameal,32,.266)
        shaft(b,(x,v+1.61*side,z),(x,v+side*3.32,z),6.72,brass,24,.486)
        b.nut(M(x,v+3.14*side,z),Y*side,.00592,steel,.00343,True,12)
def hinge_bar(b,A,B,t,d,m,ends=True):
    a=M(*A);v=M(*B);e=v-a
    arm=ry(atan2(e[0],e[2]))
    b.cube((a+v)*.5,(t*.001,d*.001,e.length if hasattr(e,'length') else float(np.linalg.norm(e))),m,.000931,arm,2)
    if ends:
        for pt in (a,v):b.cylinder(pt-Y*.0005*d,pt+Y*.0005*d,.000498*t,m,32,.00079)
def globe_lamp(b,on):
    # An offset double parallelogram. The tension coils, links, bronze bushings
    # and stepped central pivot are visible from both sides of the aisle.
    b.spin((0,0,0),Z,M((0,.42),(66,.42),(68,.89),(69.04,3.93),(69.04,5.29),(67.31,5.96),(0,5.96)),rubber,84)
    b.spin((0,0,0),Z,M((0,4.11),(68.37,4.11),(69.67,5.416),(69.91,7.03),(69.348,10.13),
        (66.6,13.711),(62.37,15.61),(52,16.972),(39.18,17.681),(0,17.844)),enamel,112)
    seal(b,(0,0,7.30),Z,69.838,.463,frameal,104)
    seal(b,(0,0,16.42),Z,55.82,.311,rail,108)
    for ang in np.linspace(0,2*pi,4,endpoint=False):
        pad(b,(51*cos(ang),51*sin(ang),.279),(19.27,13.119,.551),rubber,.244,rz(ang),3)
        b.nut(M(58.12*cos(ang+.194),58.12*sin(ang+.194),15.796),Z,.001879,gun,.00092,True,14)
    # Inline mains switch with graduated rotary dimmer and a pin light.
    t=b.local(M(-19.1,-38.1,16.736),rx(.086))
    shaft(t,(0,0,-1),(0,0,1.73),13.85,steel,56,.424)
    shaft(t,(0,0,1.7),(0,0,3.24),12.73,hole,52,.41)
    shaft(t,(0,0,3.18),(0,0,14.86),11.9,knurl,64,.679)
    for j in range(49):
        a=2*pi*j/49
        shaft(t,(11.85*cos(a),11.85*sin(a),4.39),(11.85*cos(a),11.85*sin(a),13.729),.44,underside,7)
    shaft(t,(0,0,14.22),(0,0,15.124),10.97,frameal,52,.431)
    pad(t,(5.232 if on else -5.232,-4.07,15.11),(1.141,7.116,.203),soot,.081,rz(.882 if on else -.882))
    for a in np.linspace(-1.99,1.99,23):
        pad(t,(15.047*sin(a),-15.047*cos(a),.287),(.477,1.724,.266),ivory,.121,rz(a))
    shaft(b,(16,-36,15.914),(16,-36,17.584),3.357,gun,29,.316)
    shaft(b,(16,-36,17.581),(16,-36,18.208),2.644,edgeGlow if on else unlit,27,.288)
    shaft(b,(0,0,17),(0,0,28.73),21.119,lampStem,58,1.066)
    shaft(b,(0,0,28.74),(0,0,31.616),19.086,rail,52,.416)
    shaft(b,(0,0,31.616),(0,0,51.03),17.67,enamel,58,.961)
    for s in (-1.,1.):
        pad(b,(1.5,s*14.61,64.),(37,5.14,37.216),lampStem,2.154,n=2)
        hinge_bar(b,(-10,s*11.,78),(50,s*11.,296),12.4,5.93,lampStem)
        hinge_bar(b,(13,s*11.,78),(73,s*11.,296),12.4,5.93,lampStem)
        hinge_bar(b,(50,s*16.37,296),(73,s*16.37,296),17.,4.321,enamel)
        hinge_bar(b,(50,s*11.,312),(-144,s*11.,447),11.776,5.931,lampStem)
        hinge_bar(b,(73,s*11.,312),(-121,s*11.,447),11.776,5.931,lampStem)
        for x in (50,73):hinge_bar(b,(x,s*5.38,296),(x,s*5.38,312),14.,4.284,gun)
        hinge_bar(b,(-144,s*16.37,447),(-121,s*16.37,447),17.,4.321,enamel)
        for x,z,xx,zz in [(-12,65,11.7,157.8),(63,281,13.3,323.984)]:
            y=s*(24.8 if x>0 else 20.32)
            upper=(xx,y,zz);lower=(x,y,z)
            for u,v in [(x,z),(xx,zz)]:
                shaft(b,(u,y*.407,v),(u,y*1.071,v),2.932,gun,16,.416)
                seal(b,(u,y,v),Y,3.278,.849,steel,24,8)
            a=np.array(lower);d=np.array(upper)-a
            arc_coil(b,a+.089*d,a+.904*d,4.48,.758,29.33 if x<0 else 19.369,springSteel,15)
            flex(b,[a,a+d*.031+(0,0,3.193),a+d*.091+(0,-4,0)],.757,nail)
            flex(b,[a+d*.904+(0,4,0),a+d*.954-(0,0,2.903),a+d],.757,nail)
    for x,z in [(-10,78),(13,78),(50,296),(73,296),(50,312),(73,312),(-144,447),(-121,447)]:
        pivot(b,x,z,18.64)
    # All leads travel through the grommet or follow a hinge. Leave slack at each elbow.
    seg=[(12,0,37),(25,0,51),(15,0,69),(9,0,106),(24,0,157),(47,0,252),
         (79,0,281),(91,0,304),(84,0,322),(51,0,330),(32,0,332),(-82,0,405),(-118,0,438),(-131,0,458),(-151,0,463),(-169,0,445),(-169,0,425)]
    flex(b,seg,2.23,wire,False,3)
    for pt in [(23,0,157),(44,0,243),(18,0,344),(-72,0,408)]:
        pad(b,pt,(8.344,20.68,8.61),rubber,.79,ry(.263 if pt[2]<300 else -.87))
    # Glazed spun shade and rolled lip. Reflection and key light use the same pose.
    hinge_bar(b,(-134,0,447),(-151,0,425),19.37,15.21,gun)
    t=b.local(M(-162.5,0,416),ry(.362)@rx(-.183))
    shaft(t,(0,0,0),(0,0,22.316),16.516,enamel,52,1.558)
    shaft(t,(0,0,-8.36),(0,0,2.45),19.258,frameal,52,.784)
    for j in range(4):seal(t,(0,0,-1.023-j*2.09),Z,19.22,.739,lampStem,67)
    shaft(t,(0,0,-26.45),(0,0,-8.36),22.22,gun,56,.846)
    for j in range(22):
        a=j*TAU/22
        pad(t,(22.104*sin(a),22.104*cos(a),-16.625),(2.334,.61,10.918),hole,.294,rz(-a))
    profile=[(74.38,-98.34),(74.774,-96.84),(74.668,-95.76),(74.31,-94.61),(72.883,-88.429),
        (68.428,-72.996),(63.503,-59.777),(59.386,-51.24),(52.219,-41.077),(44.31,-33.582),(36.71,-28.932),
        (29.93,-26.046),(26.994,-25.206),(22.83,-24.784),(20.3,-24.724)]
    t.spin((0,0,0),Z,M(*profile),enamel,100)
    t.spin((0,0,0),Z,M(*[(max(0,a-1.57),z-.431) for a,z in profile]),innerWhite,100,False,True)
    seal(t,(0,0,-98.127),Z,73.411,1.524,rail,96,10)
    seal(t,(0,0,-97.121),Z,70.208,.977,ivory,96,8)
    shaft(t,(0,0,-52),(0,0,-24),22.31,innerWhite,46,2.114,17.)
    t.spin((0,0,0),Z,M((0,-92.831),(11,-92.044),(20.4,-88.853),(26.3,-81.441),(26.78,-74.22),
          (23.747,-66),(17.07,-54.324),(15,-48.6),(0,-48.6)),milk if on else coldmilk,64)
    shaft(b,(0,57.38,11.37),(0,73.488,10.577),3.977,polymer,28,.817)
    b.cable(bezier4(M(0,71,10.6),M(13.33,112,4.154),M(-19.,145.,2.84),M(-19.,175,2.89)),.00263,wire)
    return t.pt(M(0,0,-101)),t.dr((0,0,-1))
