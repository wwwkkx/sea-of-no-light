"""Jinchang Rx bench. The same physical receiver is used on both sides of the cut.
Front view is X/Z, Y points into the chassis. The image plane is at y=0.
19 inch patchbays to either side use the same rack pitch, 1U = 44.45 mm.
"""
# Optical plate and mission board pass. Use their original dressing.
import sys
from pathlib import Path
sys.path.insert(1,str(Path(__file__).resolve().parents[1]))
from finishes import *
from comms import commset,deskmic
from switchgear import build_board
R=np.random.default_rng(2259)
ink=Print()
left=sxyz(-1,0,0);right=-left
UP=sxyz(0,0,1);fw=sxyz(0,-1,0)
brush=matte('Worn hardcoat keys','6F7778',.347,.676,.384,'metal_plate_02',3.616)
body=matte('Observer trim','363C3E',.42,.339,.541,'metal_plate_02',1.702)
wood=matte('Phenolic desktop','4A3426',.344,.047,.708,'black_walnut_veneer_01',1.402)
frost=shade('Rail diffuser','FCEFD7',.321,.098,emit=2.28)
soft=shade('Frosted top glass','C3E1E1',.43,.053,emit=3.265)
warnmat=shade('Teletype dial','FB7320',.28,.04,emit=2.732)
lampgold=shade('Tungsten 2550','FFBF7C',.234,.01,emit=4.86)
def line(p,v,h):return [np.array(p)+np.array(v)*h*i/4 for i in range(5)]
def screwband(b,x,y,z,pitch,count,r=.0031):
    for j in range(count):crosshead(b,(x+pitch*j,y,z),r,F,rail,R.uniform(-pi,pi))
def lever(b,p,direction):
    x,y,z=p
    b.cylinder((x,y,z),(x,y-.004,z),.0086,hole,36,.00038)
    b.cylinder((x,y-.004,z),(x,y-.006,z),.0071,steel,6,.00041)
    b.cylinder((x,y-.006,z),(x,y-.0075,z),.0048,gun,26,.00037)
    b.cylinder((x,y-.007,z),(x,y-.023,z+.007*direction),.00194,rail,24,.00018,.0027)
    b.cylinder((x,y-.023,z+.007*direction),(x,y-.032,z+.0104*direction),.00331,ivory,24,.00057)
def dial(b,p,r,mt=key,light=False,n=36,ang=.6):
    x,y,z=p;ux=r*.06
    b.cylinder((x,y,z),(x,y-.117*r,z),1.11*r,silicone,48,.044*r)
    b.cylinder((x,y-.117*r,z),(x,y-.296*r,z),1.02*r,cabinet,48,.041*r)
    b.cylinder((x,y-.296*r,z),(x,y-1.131*r,z),.966*r,mt,56,.061*r,.943*r)
    for i in range(n):
        alpha=i*TAU/n
        ax=x+sin(alpha)*r*.946;az=z+cos(alpha)*r*.946
        b.cylinder((ax,y-.347*r,az),(ax,y-1.052*r,az),ux,mt,7)
    b.cylinder((x,y-1.13*r,z),(x,y-1.17*r,z),.819*r,soot,48,.014*r)
    b.cube((x+sin(ang)*r*.59,y-1.18*r,z+cos(ang)*r*.59),(r*.104,.027*r,r*.572),ivory,.000124,ry(ang))
    if light:
        for j in range(-20,21):
            a=j*.119
            b.cube((x+1.313*r*sin(a),y-.00016,z+1.313*r*cos(a)),(.000382 if j%5 else .000706,.00034,.00151 if j%5 else .00358),
                ivory if j else tan,orient=ry(a))
def bnc(b,pos,kind,corded=False):
    x,y,z=pos
    m=[insul,wire,sil,amberkey,carbon,blue][kind%6]
    b.cylinder(pos,(x,y-.002,z),.0082,gasket,20)
    b.cylinder((x,y-.002,z),(x,y-.00467,z),.0083,cabinet,6)
    b.cylinder((x,y-.00467,z),(x,y-.013,z),.0055,rail,26,.00053)
    b.hoop((x,y-.01278,z),fw,.00474,.00069,steel,22,6)
    b.cylinder((x,y-.013,z),(x,y-.0133,z),.0041,silicone,24)
    b.cylinder((x,y-.0133,z),(x,y-.0136,z),.00274,ivory,22)
    b.cylinder((x,y-.01361,z),(x,y-.0143,z),.00088,ochre,15)
    b.cylinder((x-.0064,y-.00877,z),(x+.0064,y-.00877,z),.00109,steel,8)
    if not corded:return
    b.cylinder((x,y-.005,z),(x,y-.019,z),.00733,soot,28,.00046)
    b.cylinder((x,y-.019,z),(x,y-.0233,z),.0064,rail,24,.00034)
    b.cylinder((x,y-.0233,z),(x,y-.044,z),.00527,m,20,.00032,.0036)
    for i in range(5):
        b.hoop((x,y-.028-.0032*i,z),fw,.00499-i*.000238,.000379,m,18,6)
    return Vector((x,y-.044,z))
gasket=rubber;cabinet=brush
def rack_ear(b,p,h,m,handle):
    x,y,z=p
    b.cube((x,y,z),(.021,.006,h),m,.00081,n=2)
    for s in (-1.,1.):
        pp=np.array((x,y-.003,z+s*(h*.5-.01)))
        b.cube(pp,(.0132,.00074,.0084),hole,.000354)
        b.hoop(pp+fw*.00069,fw,.0046,.00091,rail,26,7)
        b.nut(pp+fw*.00046,fw,.00436,steel,.00233)
    if handle:
        z1=z+.337*h;z0=z-.337*h
        for zz in (z0,z1):
            b.cylinder((x,y-.003,zz),(x,y-.025,zz),.00638,soot,24,.00062)
            b.cylinder((x,y-.025,zz),(x,y-.031,zz),.0061,rail,24,.00053)
        pts=[(x,y-.018,z0)]
        for a in np.linspace(0,pi*.5,8):
            pts.append((x,y-.03-.011*sin(a),z0+.011*(1.-cos(a))))
        for a in np.linspace(pi*.5,0,8):
            pts.append((x,y-.03-.011*sin(a),z1-.011*(1.-cos(a))))
        pts.append((x,y-.018,z1))
        b.cable(pts,.00597,rail,False,4)
        b.cylinder((x,y-.041,z0+.012),(x,y-.041,z1-.012),.00739,soot,36,.000667)
def strip_key(b,x,y,z,txt,on=False,width=.0271,ht=.0138):
    b.cube((x,y,z),(width+.0026,.0035,ht+.0027),hole,.0012)
    b.cube((x,y-.00359,z),(width,.0052,ht),key,.00122,n=2)
    if on:
        b.cube((x,y-.00641,z+.281*ht),(.41*width,.00048,.00125),amberkey if on==2 else sage,.00021)
    ink.rub.ink_on(b,txt,(x,y-.00632,z-.00153),min(width*.754,.0031*len(txt)),.00581)
def head(b):
    # A 27.2 inch service LCD on a thin bonded cassette with a separate 19 inch service stack.
    b.cube((0,.072,0),(.592,.095,.39),lacquer,.0096,n=3)
    b.cube((0,.01425,0),(.642,.020,.412),body,.0034,n=3)
    b.cube((0,.00325,0),(.6187,.0022,.357),rubber,.001,n=2)
    for q in (-1,1):
        b.cube((q*.332,.042,0),(.036,.086,.44),gun,.0027,n=3)
        b.cube((q*.306,.0126,0),(.007,.0191,.342),brush,.00142,n=2)
        for v in (-1,1):
            b.cube((q*.163,.031,v*.21),(.311,.057,.027),body,.00368,n=2)
    for j in range(52):
        b.cube((-.282+.011*j,.021,.228),(.0068,.031,.0018),soot,.00065)
    b.cube((0,.0025,0),(.617,.0041,.3496),absblack,.0018,n=2)
    b.panel((0.,0.,0.),.6016*X,.3384*Z,hero_screen(2.86))
    for s in (-1,1):
        def pair(x,z,dx,dz,y,depth,m,edge,n=1):
            b.cube((s*x,y,s*z),(dx,depth,dz),m,edge,n=n)
        # Laminate edge, elastomer carrier, dark inner bevel, flush screw land.
        for edge,depth,thick,material,outer in [(.0015,-.00087,.00311,hole,.00051),(.00384,-.00193,.00441,rubber,.00043),(.0061,-.00471,.0094,soot,.000611)]:
            pair(.3008+edge,0,.00299,.3384+edge*4,depth,thick,material,outer)
            pair(0,.1692+edge,.6016+edge*2,.00299,depth,thick,material,outer)
        pair(.3229,0,.0289,.438,-.00182,.022,body,.00225,3)
        pair(0,.1843,.6167,.0146,-.00182,.022,body,.00187,2)
        pair(0,.2051,.615,.02576,-.0013,.02,lacquer,.00141)
        rack_ear(b,(s*.351,-.003,0.),.444,front,True)
        for i in range(7):
            z=.2043-i*.0678
            crosshead(b,(s*.325,-.012803,z),.00337,F,gun,R.uniform(0,pi))
        for i in range(8):
            b.cube((s*.31975,-.0131,.095-i*.00311),(.0118,.00077,.00148),absblack,.00033)
        for i in range(21):
            b.cube((s*(.1768+i*.00527),-.01152,.20427),(.002818,.00075,.01433),hole,.00031)
        for side in [-1.,1.]:
            b.cube((s*.341,.023,.317*side),(.044,.07,.205),lacquer,.00284)
        b.cube((s*.366,.081,.006),(.021,.171,1.797),rail,.00197)
        for i in range(-12,13):
            b.cube((s*.366,-.00526,.0283*i),(.0075,.00179,.01075),absblack,.00072)
    ink.grave.ink_on(b,'AW    /    OPTICAL RECEIVER     LC-74',(0.,-.01147,.2055),.231,.01211)
    for j in [-1,1]:
        for k in (0.,.093):
            b.nut((j*(.1944+k),-.01296,.18677),F,.00241,rail,.0011)
    for i,keyname in enumerate(['IN A','IN B','GAIN','TIME','FOLD','BIAS','SYNC','HOLD','ARM','STORE','PAGE']):
        strip_key(b,-.0973+.03121*i,-.01168,-.2049,keyname,1 if i in [0,4,6] else (2 if i==9 else 0))
    ink.id.ink_on(b,'JC   -   04 / 31',(-.247,-.0116,-.2055),.0847,.0146)
    for j in range(5):emitter(b,(-.184+.0124*j,-.01168,-.205),[2,0,4,4,0][j],r=.00183)
    dial(b,(.257,-.01156,-.2038),.0092,soot,False,22)
    b.cylinder((.29,-.01159,-.2038),(.29,-.0141,-.2038),.0084,rubber,38)
    b.hoop((.29,-.01487,-.2038),fw,.0064,.00074,green,36,8)
    for h in [-.266,.266,.387]:
        b.cube((0,.118,h),(.698,.249,.109),sides,.0028)
        b.cube((0,-.0031,h),(.662,.0092,.096),body,.0019)
        for i in range(5):
            x=-.255+i*.1236
            b.cube((x,-.0089,h),(.119,.0034,.0925),soot,.00117)
            for j in range(12):
                b.cube((x-.049+.0088*j,-.01083,h),(.0033,.00132,.063),absblack,.00037)
                b.cube((x-.0484+.0088*j,-.01121,h+.0044),(.00054,.00071,.052),rail)
            emitter(b,(x+.046,-.01121,h-.038),j%3 if i%2==0 else 0,r=.00148)
        b.cube((0,-.003,h+.0521),(.683,.0127,.0069),soot,.00186)
    # Light actually leaving the front of the display falls on the bench and the controls.
    screenlamp((0,-.018,-.076),(0,-.886,-.445),(.19,.693,.713),1.182,.582,.147)
def meter(b,x,y,z,w,k):
    h=.30625*w
    b.cube((x,y,z),(w+.0167,.0068,h+.0183),rubber,.00251)
    b.cube((x,y-.00425,z),(w+.0091,.0055,h+.0101),soot,.00134)
    b.panel((x,y-.00712,z),X*w,Z*h,readout('meter-'+str(k),2.451))
def strips(b,x,y,z,w,h,m):
    b.cube((x,y,z),(w,.255,h),soot,.0029)
    b.cube((x,y-.1344,z),(w+.001,.01752,h-.0026),m,.00169,n=2)
def stack(parent,where,side):
    b=parent.local(where,rz(side*.041))
    for s in (-1,1):
        b.cube((s*.2424,.08,0),(.032,.171,1.67),soot,.0033)
        b.cube((s*.228,-.017,0),(.028,.03,1.566),lacquer,.0022)
    for j in [-2,-1,0,1,2]:
        z=j*.1778
        m=body if (j+side)%3 else front
        strips(b,0,.096,z,.44,.1776,m)
        for s in [-1,1]:rack_ear(b,(s*.231,-.0477,z),.1734,front,j==0 or j==-1)
        if j==0 or j==-1:
            # Reference & photometry channels, independent of the primary LCD.
            if j==0:
                b.cube((.018,-.0495,z+.002),(.308,.0091,.166),rubber,.0025)
                b.panel((.018,-.05463,z+.002),.2744*X,.15435*Z,readout('station-uhd-'+('00' if side==-1 else '01'),1.86))
                for i in range(6):
                    emitter(b,(.192,-.0478,z+.0661-i*.011),[0,1,0,3,4,4][i],r=.00211)
                dial(b,(.192,-.0478,z-.036),.0149,brush,False,22,1.18)
                for i in range(5):strip_key(b,-.182,-.0479,z+.049-i*.024,['XY','AGC','LOCK','RESET','RUN'][i],i==4)
            else:
                for k in range(2):
                    x=-.122+.246*k
                    meter(b,x,-.04785,z+.039,.145,(k+3*(side+1))%8)
                    dial(b,(x+.058,-.04785,z-.032),.0239,brush if k else key,True,42,-.497-.48*k)
                    ink.grave.ink_on(b,['V / DIV','REF 10M'][k],(x+.058,-.04729,z-.0762),.0512,.0086)
                    for l in range(3):
                        bnc(b,(x-.063+l*.0258,-.04785,z-.0594),l+k)
                        emitter(b,(x-.063+l*.0258,-.04785,z-.0364),[0,3,4][l] if k else [2,0,0][l],r=.00212)
        elif j==1:
            for k in range(2):
                meter(b,-.124+k*.169,-.04785,z+.009,.139,4+k if side<0 else 2+k)
                ink.grave.ink_on(b,['RECEIVER   /   1.55','CHANNEL STATUS'][k],(-.128+k*.169,-.0475,z+.059),.114,.012)
            for k in range(2):lever(b,(.164+k*.031,-.048,z+.025),-1 if k==0 else 1)
            b.cube((.176,-.04961,z-.032),(.074,.0061,.023),silicone,.0024)
            for i in range(9):emitter(b,(.145+i*.00764,-.05262,z-.032),[4,4,4,4,4,3,3,0,0][i],r=.00144)
            for k in range(7):strip_key(b,-.189+k*.046,-.048,z-.055,'IN '+str(k+1),k==0,.0318)
        else:
            for row in range(3):
                for u in range(11):
                    xx=-.189+.0379*u;zz=z-.041+.0421*row
                    plug=bnc(b,(xx,-.0478,zz),u,((3*u+row)%8==0 or u==5))
                    if plug:
                        cable=[wire,sil,insul][u%3]
                        finish=Vector((side*.267,-.161-.003*u,zz-.036-.048*row))
                        b.cable(bezier4(plug,plug+F*(.092+.006*u),finish+F*.032-Z*(.071+.019*row),finish),.00279,cable)
            for k in range(11):
                ink.grave.ink_on(b,'%.2d'%(k+1),(-.189+.0379*k,-.0474,z+.07),.014)
        for k in [-1,1]:
            for l in [-1,1]:crosshead(b,(.208*k,-.04764,z+l*.0741),.0029,F,rail)

def bench():
    b=Parts('Signal desk')
    b.cube((0,-.04,-.348),(2.27,1.36,.047),wood,.0059,n=3)
    b.cube((0,-.04,-.3251),(2.216,1.302,.0048),body,.0016)
    b.cube((0,-.713,-.345),(2.27,.027,.052),rubber,.006)
    for j in range(-1,2):
        b.cube((.466*j,-.366,-.308),(.461,.346,.0286),soot,.0041)
        b.cube((.466*j,-.366,-.292),(.45,.332,.008),lacquer,.0028)
    for k in (-1,1):
        b.cube((k*.796,-.338,-.286),(.154,.26,.063),rubber,.006)
        for l in range(4):
            b.cube((k*.796,-.433+l*.056,-.245),(.084,.031,.033),key,.0024)
    # Near field keyboard, channel selector, cue lights and a guarded record head.
    build_board(b.local((0,-.404,-.288)),False,True)
    for j in (-1,1):
        b.cube((j*.204,-.423,-.283),(.014,.198,.009),rail,.0016)
        b.cube((j*.204,-.423,-.2784),(.0042,.195,.0007),rubber,.00011)
        for k in (-1,1):b.nut((j*.204,-.423+.087*k,-.2779),Z,.002824,steel,.00076)
    for j in range(5):
        ink.rub.ink_on(b,'BANK %02d'%(j+1),(-.160+.076*j,-.287,-.2877),.027,.0053,right=X,up=Y)
    for k in range(4):
        b.cable(bezier4((-.5194+.035*k,-.072,-.301),(-.463,-.194,-.243),(-.128,-.152-.021*k,-.304),
                           (-.227,-.388,-.279+k*.0042)),.00382,insul if k==0 else wire)
    for x in [-.347,.358]:
        for i in range(3):
            y=-.309-i*.062
            knob=b.local((x,y,-.275),rx(-pi/2))
            dial(knob,(0,0,0),.0183,soot,True,26,1.12*i)
    for i in range(18):
        b.cube((-.1627+i*.019,-.243,-.279),(.0148,.032,.029),
            [key,ivory,key,key,amberkey if i<6 else ivory,key,tan][i%7],.0023,rx(.093))
        b.cube((-.1627+i*.019,-.214,-.281),(.006,.0091,.018),green if i%6==0 else unlit,.001)
    return b
def chamber(b):
    # Real geometry in the virtual image. A view into the data hall through
    # the opposite observation window is asymmetric to the recording rack.
    b.cube((0,.808,.391),(6.864,.117,4.988),lacquer)
    b.cube((0,-1.04,-1.476),(7.037,5.202,.138),body)
    b.cube((0,-1.864,1.645),(7.023,5.866,.138),lacquer)
    b.cube((.004,-3.883,.164),(7.2,.121,4.17),soot)
    for s in [-1,1]:
        b.cube((s*2.65,-1.771,.536),(.128,5.327,4.012),sides)
        for k in range(6):
            y=-3.109+k*.693
            b.cube((s*2.17,y,-.092),(.7,.67,2.377),lacquer,.015)
            for j in range(10):
                b.cube((s*1.802,y,-1.002+j*.193),(.049,.618,.183),rubber,.004)
                for i in range(8):
                    b.cube((s*1.771,y-.223+.053*i,-.951+j*.193),(.023,.022,.0065),hue(int(R.choice([0,0,0,0,0,4,3,6]))),.003)
    for k in range(8):
        p=-2.34+.652*k
        # A pair of distant clerestories give cyan and tungsten reflections in the lens.
        b.cube((p,-3.71,.366),(.64,.054,1.418),body,.008)
        b.cube((p,-3.64,.431),(.574,.048,1.116),soft if k in [0,2,6] else (lampgold if k==7 else sides),.009)
        if k in (1,2,5,6,7):
            for direction in (-1,1):
                b.cube((p+direction*.277,-3.523,.331),(.013,.066,1.262),gun,.0028)
                for j in (0,1):
                    b.cube((p+direction*.263,-3.477,.326+j*.006),(.0028,.007,1.214),silicone,.000953)
            b.cube((p,-3.5,.727),(.534,.078,.042),gun,.0022)
            b.cube((p+.14,-3.483,.577),(.019,.02,.927),rubber,.00235)
        for j in range(20):
            b.cube((p,-3.572,-.116+.0566*j),(.59,.077,.013),soot,.0018,rx(-.38))
        b.cube((p,-3.427,-.413),(.541,.271,.803),front,.011)
    for k in range(5):
        for j in range(3):
            y=-3.29+.846*k;x=-1.22+1.157*j
            b.cube((x,y,1.301),(1.053,.268,.071),gun,.008)
            for u in range(3):
                b.cube((x,y+.069*(u-1),1.259),(.917,.031,.016),soft if (j+k*5)%4<2 else front,.0027)
    # Foreground outboard rack ears never float between camera and display.
    for s in [-1.,1.]:
        b.cube((s*.946,-.26,.248),(.083,.109,1.343),rail,.006)
        b.cube((s*.922,-.281,.592),(.072,.28,.054),body,.007)
        b.cylinder((s*.922,-.336,.482),(s*.922,-.336,.581),.018,gun,28)
        b.cylinder((s*.902,-.267,.511),(s*.902,-.267,-.213),.0054,silicone,20)
    b.cube((.041,-.09,.548),(1.907,.417,.071),sides,.009)
    b.cube((.0,-.269,.504),(1.419,.043,.027),soot,.002)
    for k in range(14):
        b.cube((-.568+.087*k,-.277,.486),(.081,.021,.014),frost if k not in [7,8] else ivory,.0023)
    # Use area emission in addition to the luminous tube geometry to avoid
    # undersampling the monitor image and the desk-sized fluorescents.
    screenlamp((-.32,-.261,.47),(-.32,-.09,-.204),(1.,.701,.403),7.53,.476,.034)
    screenlamp((.385,-.261,.47),(.373,-.049,-.174),(.67,.821,.897),2.684,.435,.035)
    screenlamp((-1.289,-.641,.348),(-.319,-.112,.017),(.42,.671,.913),34.51,.18,1.13)
    screenlamp((1.359,-.797,.461),(.173,-.074,-.041),(.933,.5,.253),19.54,.186,.735)
    screenlamp((-.346,-3.318,.464),(-.026,-2.171,.091),(.551,.734,.99),55.3,2.51,.91)
    screenlamp((.0,-1.916,1.239),(0,-1.658,-.721),(.327,.485,.651),23.3,1.11,.125)
    screenlamp((-.28,-.861,-.188),(.23,.053,-.137),(.529,.747,1.),1.444,.53,.213)
    for k in (-1,1):
        screenlamp((.591*k,-.081,.037),(.51*k,-.563,.031),(.218,.72,.68),.209,.162,.11)
    # The reversed service cabinets are photographed by reflection in the anti-glare laminate.
    scnd=shade('Diffused fluorescent, reflected','92C6F8',.5,.0,emit=2.48)
    amberGlow=shade('Remote test status','D47128',.35,.06,emit=3.74)
    for i in [-1,1]:
        n=.748*i
        b.cube((n,-1.989,.046),(.853,.087,.996),soot,.014)
        b.cube((n,-1.937,.279),(.779,.014,.277),hole,.006)
        for j in range(4):
            x=n-.296+.154*j
            b.cube((x,-1.916,.352),(.137,.023,.0153),scnd if i==1 else lampgold,.0015,rx(.113))
            for l in range(8):
                b.cube((x-.064+.017*l,-1.922,.254),(.0092,.027,.033+R.uniform(.001,.042)),amberGlow if (l+j)%5 else green,.0016)
        for j in range(2):
            b.cube((n+.343*i-.024*j,-1.926,.051),(.0106,.023,.586),scnd if i<0 else front,.003)
        for k in range(10):
            b.cube((n-.241+k*.058,-1.911,-.158),(.026,.019,.027),sage if k%4 else stoplamp,.005)
    for j in range(3):
        blockpos=(.112,-1.846,.435+.0242*j)
        b.cube(blockpos,(.691,.016,.0084),frost,.00155,ry(-.048))
    # Copper pilot hidden by the sound baffle. Dim enough for the grille to be visible.
    pointlamp('Pilot spill',(.302,-.068,-.204),.0029,(.158,.8,.491),.017)
    pointlamp('Record light',(.174,-.051,-.207),.0032,(1.,.271,.069),.012)
def optical(i,camera):
    if args.shot=='pulse':
        t=(i+.5)/174.
        w=t*.49+.51*rng(t)
        src=(-.513+.337*w,-1.121+.188*w,-.083+.141*w)
        target=(-.128+.133*w,-.042+.04*w,-.027+.0305*w)
        e=rng((t+.002)/.249)
        focal=Vector((-.439,-.193,-.048)).lerp(Vector((.014,.0,-.007)),e)
        camview(camera,src,target,34.8+9.69*w,3.26+4.42*e,focal,-2.65+2.113*w)
    else:
        t=(i+.5)/156.
        src=(.296-.124*t,-.967+.103*t,.075-.09*t)
        target=(-.015+.047*t,-.018+.009*t,-.022-.016*t)
        focus=(-.085+.208*rng((t-.25)/.611),-.003,-.063)
        camview(camera,src,target,50.13+.611*t,6.716,focus,2.016-.93*t)
def install():
    b=bench();head(b)
    # A spare comms headset hangs on its own stand just outside the panel.
    seat=b.local((-.459,-.237,.11),rz(1.21))
    commset(seat,True)
    seat.cylinder((.219,.0,.13),(-.025,.0,.13),.0081,soot,24)
    seat.cylinder((-.027,0,.13),(-.023,0,.13),.0167,rail,32,.001)
    seat.cylinder((.211,0,.13),(.211,0,.376),.0084,rail,26)
    seat.cable([(.008,.111,-.366),(.011,.145,-.397),(.069,.186,-.427),(.186,.182,-.427),(.205,.183,-.416)],.00222,wire)
    deskmic(b,(-.489,-.463,-.288))
    for j in [-1,1]:
        b.cable(bezier4((.79*j,-.194,.468),(.7*j,-.251,.258),(.403*j,-.145,.3),(.351*j,-.057,.184)),.00376,wire)
    
    for s in [-1,1]:
        stack(b,(s*.641,-.019,.145),s)
    chamber(b)
    ink.finish()
    b.finish()
    return b
if __name__=='__main__':
    assert args.shot in ('pulse','registry')
    sc.world.color=(.014,.019,.027)
    sc.view_settings.exposure=-.626
    sc.cycles.max_bounces=3;sc.cycles.diffuse_bounces=1;sc.cycles.glossy_bounces=2
    b=install()
    run(DIALOG[args.shot][1],optical,shutter=147,notes={'bay':'WR-04','active_mm':[601.6,338.4],
        'electrical':'line receiver, two 19 in racks','parts':sum(b.counters.values())})
