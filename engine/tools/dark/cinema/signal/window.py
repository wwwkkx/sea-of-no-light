"""The last departure as seen from the pressure vessel. Camera translates INSIDE
the window. The vehicle itself uses launch trajectory samples and the real roll
basis at each time step; the opening is not a video matte.
"""
from stage import *
from math import cos,sin
import cv2
import zlib
EPOCH=397.0
EARTH_R=6371.
def port():
    b=Props();r=.179
    def cylinder(r,z,q,c,n=196,k=0,m=.68,rough=.421,taper=1.,inside=True):
        b.cyl(z*Z,q*Z,r,c,n,k,rough,m,0,True,taper,inside)
    def lip(outer,inner,z,c,m=.48,rough=.41,k=0):
        b.ring(z*Z,Z,outer,inner,c,k,n=224,rough=rough,m=m)
    # Cabin shell, pressure rings, external debris panel and sacrificial glass.
    cylinder(.248,-.043,.063,RUB,taper=1.29)
    lip(.723,.246,-.038,'484B4A',m=.19,rough=.64)
    lip(.342,.245,-.028,'635D51')
    lip(.276,.243,-.024,'252622')
    cylinder(.246,-.031,.001,'4F4D43')
    lip(.262,.225,.001,'BCB6A4')
    cylinder(.252,.004,.018,'676861',m=.6,taper=.98)
    lip(.248,.188,.018,'7C7769',m=.52)
    lip(.244,.24,.0183,'B4ADA0')
    lip(.227,.222,.0184,RUB)
    lip(.224,.207,.0185,'756B58')
    cylinder(.205,.018,.034,'6D706C',taper=.951)
    lip(.198,.182,.034,AL)
    lip(.196,.192,.0341,GUN)
    lip(.192,.19,.0342,STEEL)
    lip(.189,.184,.0343,'433D36')
    cylinder(.182,.019,.034,RUB,taper=1.02)
    lip(.185,.178,.023,RUB)
    cylinder(.179,.003,.023,GUN,taper=1.004)
    lip(.181,.176,.0036,'86715A',m=.79)
    lip(.177,.173,.0034,'211F1C')
    cylinder(.173,-.013,.0036,RUB,taper=1)
    lip(.175,.171,-.011,'302A22')
    cylinder(.171,-.024,-.011,'6C6456')
    lip(.172,.168,-.024,RUB)
    b.button(v(0,0,-.0275),.171,.001,'1F2123',248,k=8)
    for i in range(68):
        a=TAU*(i+.5)/68.;c,s=cs(a)
        ray=v(c,s,0.);T=v(-s,c,0.)
        rot=ax(X,Y,a)
        if i%2==0:
            pt=.213*ray+.018*Z
            b.button(pt,.0092,.0009,RUB,32)
            b.button(pt+.00078*Z,.00768,.0013,AL,28,m=.74,rough=.23,ratio=.923)
            b.button(pt+.0019*Z,.00637,.0033,STEEL,6,m=.68,rough=.35,ratio=.952)
            b.button(pt+.00523*Z,.00374,.00028,GUN,22)
            b.button(pt+.00553*Z,.00299,.00007,'151715',6)
            b.box(pt+.00557*Z+.0064*ray,(.009,.00113,.0003),'A0783E' if i%8==0 else 'AF5C36',rot=rot,b=.0001)
        if i%5==0:
            pt=ray*.256+.001*Z
            b.screw(pt,.0054,coat=AL)
        b.box(.236*ray+.0184*Z,(.0024 if i%4 else .0082,.0013,.00023),GUN,rot=rot)
        if i%4==0:
            b.screw(.1872*ray+.034*Z,.00228,coat=GUN)
    for s in [-1,1]:
        # Reinforced side seams and quilted pad retainer.
        x=s*.321
        b.box((x,.015,.0),(.082,.797,.059),'575142',9,r=.708,m=.04,b=.011)
        for i in range(21):
            a=-.366+i*.036
            b.box((x+.019*s,a,.031),(.037,.034,.014),PANEL,9,rot=ax(X,Y,.11*s),r=.74,m=.014,b=.0039)
        b.box((x-.047*s,0,.011),(.012,.81,.022),GUN,m=.47)
        for i in range(9):b.screw(v(x-.0465*s,-.389+i*.093,.021),.0036)
        for j in range(3):
            q=.282+.013*j
            pts=[v(s*(q+.012*cos(t*3)),.493*t,.028+.041*t*t) for t in np.linspace(-1,1,48)]
            b.pipe(pts,.0056,'352D26' if j==0 else '191D1B',12)
        for a in (-.137,.134):
            b.box((s*.301,a,.041),(.055,.016,.011),BRONZE,m=.67,b=.0013)
            b.screw(v(s*.284,a,.046),.0031)
    # Cover pivots above and below, and one red lock handle.
    for y in [-.088,.087]:
        b.box((-.236,y,.023),(.054,.032,.022),GUN,m=.55,b=.003)
        b.cyl(v(-.251,y-.022,.037),v(-.251,y+.022,.037),.0112,AL,32,m=.81)
        b.screw(v(-.222,y,.0337),.0039)
    a=-.294
    rot=ax(X,Y,a)
    mount=v(.215,-.064,.018)
    b.box(mount+.019*Z,(.041,.12,.044),'272928',rot=rot,m=.45,b=.005)
    b.box(mount+.039*Z,(.028,.107,.009),'6A6862',rot=rot,m=.69,b=.0019)
    b.button(mount+.04*Z,.016,.016,GUN,40,m=.7)
    b.button(mount+.056*Z,.013,.0071,AL,6,m=.83)
    b.box(mount+.063*Z,(.071,.023,.014),'B44924',rot=rot,m=.46,b=.0033)
    b.box(mount+.071*Z+.012*X,(.017,.003,.0008),'E3C27C',rot=rot,b=.0001)
    for i in (-1.,1.):b.screw(mount+.043*Z+rot@(i*.045*Y),.0042)
    b.box((.254,.060,.013),(.079,.025,.019),RUB,b=.002)
    b.rect(v(.254,.060,.02275),.077*X,.023*Y,LABEL,7)
    return b

def warning():
    im=Image.new('RGBA',(996,300),'#2B2B28')
    d=ImageDraw.Draw(im)
    d.rectangle((10,10,985,290),outline='#D2BD8E',width=10)
    d.text((488,96),'PANE   03',font=font(117,'T'),fill='#D2BD8E',anchor='mm')
    d.text((487,211),'INNER  /  07',font=font(69,'M'),fill='#B09D78',anchor='mm')
    return im

def texture_pack(ctx):
    file=Path(os.environ['SOL_MAPS'])/'Earth.orb'
    a=np.memmap(file,dtype='u1',mode='r',offset=32,shape=(2,2700,5400,4))
    with file.open('rb') as f:head=f.read(32)
    assert head[:8]==b'SOLORB03' and zlib.crc32(a[1])==int.from_bytes(head[-4:],'little')
    earth=rawtex(ctx,a[1])
    clouds=rawtex(ctx,Image.open(HERE.parents[3]/'Assets/Solar/Resources/SolAstroClouds.jpg').convert('L'))
    # Minute polymer scratches and dried spots on the inside sacrificial pane,
    # independent of vehicle paint. Deterministic and locked to the glass.
    r=np.random.default_rng(593);n=2048
    field=np.zeros((n,n),np.float32)
    for j in range(610):
        x,y=r.uniform(0,n,2)
        l=np.clip(r.lognormal(3.21,1.26),4,808)
        a0=r.normal(.42,.441)+r.integers(0,2)*pi2()
        if j%19==0:a0=r.uniform(-2.5,3.)
        theta=np.linspace(-.09,.09,17)*r.uniform(-1,1)+a0
        path=np.cumsum(np.stack((np.cos(theta),np.sin(theta)),1)*(l/17),0)+[x,y]
        cv2.polylines(field,[np.round(16*path).astype('int32')],False,r.uniform(.13,.89) if l<258 else .191,1,cv2.LINE_AA,4)
    particulate=np.zeros_like(field)
    for j in range(4703):
        x,y=r.integers(0,n,2)
        rad=int(min(27,r.lognormal(-.41,1.31)))+1
        cv2.circle(particulate,(x,y),rad,float(r.uniform(.055,.641)),1)
    scratches=cv2.GaussianBlur(field,(0,0),.591)+.183*cv2.GaussianBlur(field,(0,0),4.46)
    residue=cv2.GaussianBlur(particulate,(0,0),1.2)
    band=np.zeros_like(field)
    for j in range(4):
        center=tuple(int(x) for x in r.integers(-902,373,2))
        radius=int(r.integers(694,2111))
        for z in range(22):
            cv2.circle(band,center,int(radius+r.normal(0,94)),float(r.uniform(.041,.182)),int(r.integers(2,12)))
    smears=cv2.GaussianBlur(band,(0,0),5.81)
    dust=rawtex(ctx,np.clip(np.stack((scratches*2,residue*3,smears*.41),-1)*255,0,255).astype('u1'),False)
    noise=r.integers(0,256,(512,512),dtype='u1')
    lookup=np.stack([noise,np.roll(noise,(-97,-37),axis=(0,1))],axis=-1)
    return [('mapEarth',earth),('mapClouds',clouds),('mapDust',dust),('mapSeed',rawtex(ctx,lookup))]
def pi2():return PI*.5
def inside(t):
    k=(t-84.375)/6.
    u=.9*k+.1*rng(k)
    pos=v(-.081+.139*u,.026-.067*u,.443-.159*u)
    pos+=v(.00019*cos(t*17),.00024*sin(t*28),.00016*sin(t*21.059))
    target=v(-.002+.017*u,.017-.035*u,-.026)
    return pos,target,42.8,-11.62+3.81*u,.019,17.4,1.107
@functools.lru_cache()
def track():return np.loadtxt(P/'nav/port.csv',delimiter=',',skiprows=1)
def pose(i):
    sample=track()[round((EPOCH-200.)*24)+i]
    pos=sample[1:4]*.001
    assert abs(np.linalg.norm(pos)-EARTH_R-sample[4]*.001)<.2
    X,Y,Z=sample[6:].reshape(3,3)
    assert abs(X@Z)<1e-8
    el,az=np.deg2rad([-3.76,295.30]);lat,lon=np.deg2rad([38.647,102.27832])
    up=np.array([sin(lon)*cos(lat),sin(lat),-cos(lon)*cos(lat)])
    east=np.array([cos(lon),0,sin(lon)])
    north=np.cross(east,up)
    s0=up*sin(el)+cos(el)*(east*sin(az)+north*cos(az))
    angle=7.292115e-5*sample[0]
    d0,d1,d2=s0
    sun=np.array([d0*cos(angle)+d2*sin(angle),d1,d2*cos(angle)-d0*sin(angle)])
    # Aft quarter observation port, bolted to the vehicle basis. No horizon lock.
    look=unit(-Y*.904+Z*.428+X*.102)
    across=unit(np.cross(look,-X))
    normal=unit(.967*look+.254*across)
    across=unit(np.cross(normal,-X))
    head=unit(np.cross(across,normal))
    c,s=cs(.174)
    matrix=np.stack([c*across+s*head,-s*across+c*head,normal],axis=1)
    return pos,sun,matrix
def state(shader,t):
    i=int(np.clip((t-84.375)*24,0,143))
    p,sun,m=pose(i)
    shader['vessel'].value=tuple(p)
    shader['daylight'].value=tuple(sun)
    shader['inertial'].write(m.T.astype('f4').tobytes())
