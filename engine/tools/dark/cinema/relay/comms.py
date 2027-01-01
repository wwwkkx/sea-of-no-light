"""Single-ear console headsets, boom intercom, switches and weather cover."""
from finishes import *
from math import pi
leather=matte('Ear cushion • worn leather','282828',.456,.014,.667,'brown_leather',2.951)
ferric=shade('Nickel','999B94',.273,.784,.449)
cablecoat=shade('Pressed PVC','27292B',.418,.055,.267)
mesh=shade('Microphone foam','272727',.83,0,.621,3.72)
pwrsave=shade('Muted key','A84824',.456,.123,.331)
acetal=matte('Radio / aged graphite moulding','34373A',.384,.048,.378,'brown_leather',1.52)
lacquer=shade('Handle / rubbed PC-ABS','25292A',.31,.048,.674,coat=.052)
charcoal=matte('Service keys / grey PBT','4E575C',.527,.069,.42,'metal_plate_02',1.891)
music=shade('Formed stainless fork','93918B',.322,.729,.617)
piping=shade('Skived leather binding','343536',.46,.025,.841,4.32)
sewing=shade('Waxed black thread','676262',.702,0,.435)
dustcap=matte('Grille / dark gauze','141A1E',.64,.086,.58,'terlenka',12.63)
mic_body=shade('Pressed external foam','303336',.784,.015,.812,6.489)
mute=shade('Hook status','EF903A',.271,.06,emit=1.45)
badge=shade('Metal inlay','A6A698',.386,.727,.427)
def commset(b,fine=False,boom=None):
    # Formed spring stock slides inside two injection-moulded tracks.
    # The virtual wall bracket touches the lower side of the crown.
    for x in (-.006,.006):
        b.cable([(x,.094*cos(t),.141*sin(t)-.002)for t in np.linspace(0,pi,75)],.00152,music)
    def brow(u,t):
        a=.244+t*(pi-.488)
        v=pi*2*u
        ca=cos(v);sa=sin(v)
        y=.094*cos(a);z=.141*sin(a)-.002
        r=.00581*(1.-.229*abs(2*t-1)**4)
        H=.00221+r*np.sign(sa)*abs(sa)**.681+.00028*cos(a*31.+2*u)*abs(ca)
        return (.01465*np.sign(ca)*abs(ca)**.731,y+H*cos(a),z+H*sin(a)+.0016)
    b.grid(np.array([[brow(u,t)for u in np.linspace(0,1,23)]for t in np.linspace(0,1,83)]),leather)
    for u in (0.,.5):
        b.cable([brow(u,t)for t in np.linspace(0,1,92)],.00082,piping)
        for i in range(77):
            b.cable([brow(u+.036,t/77.)for t in (i+.085,i+.441,i+.829)],.000267,sewing,False,0)
    for t in (0.,1.):
        b.cable([brow(u,t) for u in np.linspace(0,1,37)],.0011,acetal)
    for j in (-1,1):
        b.cube((0,.094*j,-.0098),(.0224,.0097,.083),cablecoat,.0042,n=3)
        b.cube((0,.095*j,-.025),(.028,.01387,.047),acetal,.00515,n=3)
        b.cube((0,.095*j,-.0069),(.0283,.01429,.00258),music,.001,n=2)
        for u in (-1,1):
            b.cylinder((u*.006,.094*j,-.093),(u*.006,.094*j,-.044),.001929,music,19)
            for i in range(6):
                b.hoop((u*.006,.094*j,-.051-.00355*i),Z,.001939,.00012,gun,10,4)
        for z in (-.033,-.018):
            for k in (-1,1):b.nut((.01374*k,.094*j,z),(.0+k,0,0),.00204,gun,.000734,True,12)
        b.cube((0,.094*j,-.075),(.021,.012,.0126),charcoal,.003,n=2)
    # A floating temple cushion on the non-listening side.
    b.cube((0,.094,-.084),(.047,.021,.021),acetal,.008,n=3)
    b.cube((0,.082,-.084),(.062,.019,.029),leather,.009,n=3)
    b.cube((0,.076,-.084),(.066,.0141,.0339),piping,.0068,n=3)
    b.cube((0,-.094,-.083),(.021,.016,.039),rubber,.005,n=2)
    center=np.array((0,-.094,-.137))
    for l,v,r,m in [(.004,.015,.041,rubber),(-.008,.004,.0411,acetal),(-.0102,-.008,.04068,music),
        (-.0125,-.0102,.0391,rubber),(-.017,-.0125,.03852,lacquer),(-.0186,-.017,.0354,charcoal),
        (-.0193,-.0186,.0322,gun),(-.0199,-.0193,.02941,dustcap),(-.022,-.0199,.0218,acetal),
        (-.02268,-.022,.01626,music),(-.02374,-.02268,.01492,rubber)]:
        b.cylinder(center+np.array([0,l,0]),center+np.array([0,v,0]),r,m,56,.00121)
    # Round breathing grille, removable lid and the microphone pivot.
    for j in range(48):
        a=TAU*j/48.
        v=np.array((sin(a),0.,cos(a)))
        finish=music if j in (2,3,4) else lacquer
        b.cylinder(center+.02136*v-.0204*np.array(Y),center+.03176*v-.0204*np.array(Y),.000652,finish,6)
    for j in range(4):
        a=.64+TAU*j/4
        b.nut(center+np.array([.0333*sin(a),-.01862,.0333*cos(a)]),F,.00154,steel,.000535,True,12)
    b.cylinder(center-.02501*np.array(Y),center-.0236*np.array(Y),.01134,ferric,36,.000456)
    b.cylinder(center-.02576*np.array(Y),center-.0249*np.array(Y),.0105,lacquer,36,.000358)
    b.cube((0,-.12004,-.129),(.0074,.0008,.00144),mute,.000335)
    # Sewn, gathered ear pad, with a real cavity in front of the diaphragm.
    def ear(u,v):
        a=u*TAU;phi=v*TAU
        fold=(.000578*sin(37*a+2.66*sin(6*a))+.000282*sin(78*a+3*v))*(.35+.65*abs(sin(phi)))
        R=.03273+(.0116+fold)*cos(phi)
        return (R*cos(a),.02297+(.01314+.77*fold)*sin(phi)-.094,-.137+1.073*R*sin(a))
    b.grid(np.array([[ear(u,v)for u in np.linspace(0.,1.,181)] for v in np.linspace(0,1,27)]),leather,True)
    b.cable([ear(u,.0716) for u in np.linspace(0.,1.,169)],.000736,piping)
    for j in range(66):b.cable([ear(u/66.,.101)for u in (j,j+.39,j+.711)],.00024,sewing,False,0)
    b.cylinder(center+.014*np.array(Y),center+.0182*np.array(Y),.0295,mesh,44)
    for i in (-1,1):
        b.cable(bezier4((.006*i,-.094,-.076),(.035*i,-.095,-.078),(.045*i,-.096,-.115),(.045*i,-.095,-.137)),.002889,music)
        b.cylinder((.037*i,-.094,-.137),(.048*i,-.094,-.137),.00631,acetal,24,.0011)
        b.nut((.048*i,-.094,-.137),(i,0,0),.00361,music,.001057,True,18)
    # A flexible gooseneck, hinge, stop collar and foam windscreen.
    body=b
    if boom is not None:b=boom
    path=bezier4((0,-.120,-.137),(-.034,-.128,-.176),(-.094,-.08,-.224),(-.158,-.057,-.248),65)
    b.cable(path,.00309,cablecoat)
    for i in range(1,9):
        a=np.array(path[i]);n=np.array(path[i+1])-a
        b.hoop(a,n,.003414,.000569,acetal if i!=8 else ferric,16,6)
    p=np.array(path[56]);d=np.array(path[57])-p;d/=np.linalg.norm(d)
    b.cylinder(p-d*.006,p+d*.003,.00491,rail,26,.000621)
    b.cylinder(p+d*.003,p+d*.009,.00515,lacquer,26,.000841)
    b.cylinder(p+d*.007,p+d*.033,.01034,mic_body,36,.0064)
    b.hoop(p+d*.007,d,.00672,.00132,mesh,24,7)
    b=body
    path=bezier4((0,-.102,-.174),(.012,-.119,-.322),(.016,-.027,-.366),(.008,.111,-.366),79)
    b.cable(path,.00222,cablecoat)
    for i in range(1,6):
        a=np.array(path[i]);n=np.array(path[i+1])-a
        b.hoop(a,n,.00298,.000644,rubber,16,7)
    b.cylinder((0,-.102,-.169),path[2],.00419,acetal,22,.00069)
def basephone(b,pos,angle,labels,rig=None):
    # Dedicated four-line console telephone. Local Z is the desk normal.
    # The clamshell, keypad and receiver saddles share one 6.47 deg rake.
    t=b.local(pos,rz(angle))
    mould=matte('Telephone chassis / finely pebbled ABS','3F4342',.47,.024,.51,'brown_leather',2.17)
    lightkey=shade('Tactile PBT / office grey','C4B99E',.436,.018,.476)
    moss=shade('Transflective LCD','6E9483',.31,.079,.26,coat=.113,emit=.29)
    iddial=Atlas('Hotline','709686','142821',.287,1024,73)
    a=.113
    for x in (-.062,.062):
        for y in (-.094,.094):t.cube((x,y,.00192),(.0211,.021,.00383),rubber,.00116,n=2)
    t.cube((0,0,.0179),(.163,.244,.0284),rubber,.0087,n=3)
    t.cube((0,0,.033),(.1614,.239,.0192),soot,.0051,rx(.061),3)
    t.cube((0,0,.0385),(.1612,.241,.0137),lacquer,.0044,rx(.097),3)
    t.cube((0,0,.05),(.1601,.239,.033),mould,.0096,rx(a),3)
    v=t.local((0,-.0165*sin(a),.05+.0165*cos(a)),rx(a))
    # Vent slots with louvres moulded into the right wall.
    for j in range(22):
        y=-.087+j*.0084
        t.cube((.08013,y,.0467+.102*y),(.00053,.0034,.0103),soot,.000202,rx(a))
    v.cube((.0303,.064,.0015),(.086,.0538,.0067),rubber,.0031,n=3)
    v.cube((.0303,.064,.00463),(.0786,.0437,.0021),gun,.00093,n=2)
    v.cube((.0303,.064,.00579),(.074,.0397,.000742),moss,.00032)
    iddial.ink_on(v,'01    DIRECT',(.0303,.0711,.006271),.0631,.011,X,Y)
    iddial.ink_on(v,'       04:09',(.0303,.0561,.006271),.0631,.00926,X,Y)
    iddial.finish()
    glass=iddial.m.node_tree.nodes['Principled BSDF']
    glass.inputs['Roughness'].default_value=.31;glass.inputs['Metallic'].default_value=.079
    glass.inputs['Coat Weight'].default_value=.113;glass.inputs['Coat Roughness'].default_value=.14
    for j in range(4):
        x=.001+.01951*j
        v.cube((x,.0301,.00136),(.01431,.00677,.00394),charcoal,.00124,n=3)
        v.cube((x,.0346,.000689),(.00941,.00153,.001344),green if j==0 else dustcap,.000572)
        v.cube((x,-.0703,.00227),(.0148,.0082,.00564),pwrsave if j==3 else lacquer,.0012,n=2)
        labels.lbl.ink_on(v,('L1','L2','L3','L4')[j],(x,.0301,.003438),.00713,.00502,X,Y)
        if j<3:
            labels.rub.ink_on(v,('HOLD','MUTE','XFER')[j],(x,-.0703,.005194),.01117,.00484,X,Y)
        else:
            v.cube((x,-.0703,.005197),(.00654,.00104,.000209),ivory,.000069)
    dial='123A456B789C*0#D'
    for i in range(4):
        for k in range(4):
            x=.0028+k*.01879;y=.0121-.01957*i
            v.cube((x,y,.000834),(.01782,.01791,.0028),soot,.001331,n=2)
            v.cube((x,y,.003991),(.01576,.01573,.00608),lightkey if k!=3 else charcoal,.001961,n=3)
            face=labels.id if k!=3 else labels.lbl
            face.ink_on(v,dial[4*i+k],(x,y,.007102),.00783,.00982,X,Y)
            if k==1 and i==1:v.cube((x,y-.0056,.00725),(.00522,.000824,.0007),lightkey,.00027)
    # Recessed speaker slots and a rocker at the foot of the keypad.
    for i in range(11):
        x=-.0023+i*.00455
        span=.0169-.0062*((i-5)/5)**2
        v.cube((x,-.093,.000076),(.002388,span,.00033),hole,.000151)
    v.cube((.0566,-.092,.00161),(.0198,.0187,.005),gun,.00151)
    v.cube((.0566,-.092,.00468),(.0153,.0147,.00397),lacquer,.001395,n=2)
    for j in (-1,1):
        v.cube((.0566,-.092+j*.0038,.00681),(.00521,.00084,.000581),music,.00018)
    v.cube((.0566,-.0882,.00686),(.000887,.0052,.000621),music,.000161)
    v.cube((.028,.1025,.00051),(.076,.00742,.00324),acetal,.000893)
    for j in range(3):
        v.cylinder((.0415+.008*j,.1027,.00219),(.0415+.008*j,.1027,.00321),.00157,
                   standby if j else green,14,.00034)
    labels.grave.ink_on(v,'LINE  A',(.0104,.10256,.002229),.033,.0058,X,Y)
    # Two cradles, a plunger and a small retaining lip take the handset load.
    for j in (-1,1):
        v.cube((-.0459,.082*j,.00627),(.0636,.064,.01372),acetal,.00521,n=3)
        v.cube((-.0459,.082*j,.01267),(.0543,.0556,.00321),rubber,.00114,n=2)
        v.cube((-.0459,.1113*j,.0142),(.0413,.00431,.01894),mould,.00187,n=3)
        for side in (-1,1):
            v.cube((-.0459+.0291*side,.0742*j,.01441),(.0063,.0312,.017),
                   lacquer,.00272,n=3)
    v.cube((-.0459,.055,.01387),(.021,.00913,.00987),soot,.00238,n=3)
    v.cube((-.0459,.055,.01877),(.0163,.00721,.00183),rubber,.000683,n=2)
    # Spring-loaded hook switch. The transverse roller meets the underside
    # of the receiver at its sloping throat, ahead of the pressure pad.
    def ramp(piece):
        return piece.local(pos,rz(angle)).local((0,-.0165*sin(a),.05+.0165*cos(a)),rx(a))
    switch=v if rig is None else ramp(rig['switch'])
    switch.cube((-.0459,.055,.01914),(.0122,.005404,.013),charcoal,.001174,n=2)
    switch.cylinder((-.0523,.055,.02522),(-.0395,.055,.02522),.004219,music,32,.000708)
    if rig is not None:v=ramp(rig['handle'])
    # Closed, variable-section handset. Lower end is smaller than earpiece.
    def grip(u,h):
        theta=2*pi*u;sy=sin(theta);cx=cos(theta)
        y=.109*h
        q=max(0,min(1,(abs(h)-.309)/.422));e=q*q*(3-2*q)
        nose=math.sqrt(max(.0,1.-(max(0.,(abs(h)-.809)/.191))**2))
        w=(.01568+.01116*e+.0016*h)*nose
        height=(.01032+.01097*e+.00126*h)*nose
        z=.05341-.0173*e+.00205*h
        return (-.0459+w*np.sign(cx)*abs(cx)**.732,y,z+height*np.sign(sy)*abs(sy)**.754)
    h=np.sin(np.linspace(-pi/2,pi/2,91))
    u=np.linspace(0,1,29)
    v.grid(np.array([[grip(a,x)for a in u]for x in h]),lacquer,True)
    for u in (.0,.5):
        v.cable([grip(u,x)for x in h],.000591,soot)
    # Receiver diaphragm, transmitter cap and anti-slip ribs.
    for j in (-1,1):
        v.cylinder((-.0459,j*.083,.01372),(-.0459,j*.083,.0205),.02211,acetal,36,.00142)
        v.hoop((-.0459,j*.083,.0187),Z,.02211,.000698,rubber,40,6)
    for j in range(7):
        y=-.0382+.00411*j
        v.cable([grip(u,y/.109) for u in np.linspace(.167,.333,19)],.000618,acetal,False,1)
    v.cable([grip(u,.054/.109) for u in np.linspace(.177,.323,19)],.000762,music,False,1)
    # One helix laid in the desk plane, with an orthogonal section even
    # on the return bend. Ends connect through flexible boot and wall jack.
    seed=v.pt((-.0459,-.103,.0314))
    start=rz(-angle)@(seed-np.asarray(pos))
    def loop(u):
        a=u*pi*.894;b=TAU*31*u;R=.005888
        center=np.array((-.076-.053*sin(a),-.144+.075*(1.-cos(a)),.00812))
        tangent=np.array((-.053*cos(a),.075*sin(a),0.))
        normal=np.cross(tangent,[0.,0.,1.]);normal/=np.linalg.norm(normal)
        return center+normal*(R*cos(b))+np.array((0.,0.,R*sin(b)))
    pts=bezier4(start,(-.049,-.149,.072),(-.067,-.145,.019),loop(0),31)
    pts.extend(loop(u)for u in np.linspace(0,1,588)[1:])
    pts+=bezier4(pts[-1],(-.085,.009,.013),(-.105,.014,.017),(-.078,.014,.0217),25)[1:]
    (t if rig is None else rig['lead'].local(pos,rz(angle))).cable(pts,.00167,cablecoat,False,2)
    t.cylinder((-.082,.014,.0217),(-.093,.014,.0217),.00477,rubber,21,.000717)
    v.cylinder((-.0459,-.101,.0314),(-.0465,-.116,.0314),.0051,rubber,24,.0012)
    t.cable(bezier4((-.022,.118,.023),(-.017,.208,.018),(.06,.159,.006),(.053,.265,.017)),.00204,wire)
def deskmic(b,pos):
    t=b.local(pos)
    t.cube((0,0,.011),(.071,.102,.023),rubber,.0069,n=2)
    t.cube((0,-.026,.024),(.041,.028,.009),key,.0038)
    t.cube((0,-.032,.029),(.012,.0019,.00077),green)
    t.cylinder((0,.023,.018),(0,.023,.053),.01031,soot,24,.00167)
    t.cable(bezier4((0,.023,.051),(0,.023,.274),(.01,-.07,.285),(.008,-.137,.289)),.00466,cablecoat)
    t.cylinder((.008,-.129,.289),(.008,-.171,.292),.0074,soot,26,.00166)
    t.cylinder((.008,-.143,.290),(.008,-.146,.291),.00775,stoplamp,26,.001)
    t.cylinder((.008,-.163,.291),(.008,-.207,.294),.0134,mesh,26,.00588)
