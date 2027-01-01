"""Seating, paired operational displays and populated launch room consoles.
Origin at floor center under each desk. Occupants would face +Y.
"""
from comms import *
from raster import STATIONS
def V(*v):return np.asarray(v,dtype='f4')
forward=V(0,-1,0);right=V(1,0,0);high=V(0,0,1)
upholstery=shade('Control room task chair • indigo wool','405158',.719,.015,.944,4.345)
stitching=shade('Upholstery seam','202326',.747)
stitching2=shade('Cushion stitching','7E8072',.684)
aramid=shade('Pilot vinyl','313134',.542,.112,.676)
maple=matte('Walnut fascia','8A684D',.326,.041,.996,'black_walnut_veneer_01',.863)
sheet=matte('Grey Formica','838575',.415,.067,.731,'scuffed_cement',1.207)
vent=matte('Monitor enamel','232728',.446,.129,.584)
palm=matte('Desk rest','404241',.565,.04,.715,'brown_leather',1.53)
canvas=shade('Dimmed LCD','0D1215',.193,.17,.25,coat=.142)
edge=shade('Webbing seam','212728',.611,.02,.736,5.12)
box=shade('Vintage case','A29C83',.613,.054,.487)
darkal=shade('Arm casting','32373A',.404,.38,.317)
floorstrip=shade('Caution tape','B78238',.53,.12,.628)
def rub_track(mat,runs,wear,ridges=0.):
    # In the console's own coordinates. Accumulated sliding contact polishes
    # the polymer most where a wrist, document or handset actually comes to rest.
    nt=mat.node_tree;new=nt.nodes.new;bs=nt.nodes['Principled BSDF']
    pos=new('ShaderNodeTexCoord')
    def vector(op,node,factor,idx=0):
        v=new('ShaderNodeVectorMath');v.operation=op;link(nt,node,idx,v,0)
        v.inputs[1].default_value=factor
        return v
    def mathnode(op,a,b):
        v=new('ShaderNodeMath');v.operation=op;link(nt,a,0,v,0)
        if type(b) in (int,float):v.inputs[1].default_value=b
        else:link(nt,b,0,v,1)
        return v
    strip=vector('MULTIPLY',pos,(4.1,48.,9.3),'Object')
    grain=new('ShaderNodeTexNoise');grain.inputs['Scale'].default_value=13.4
    grain.inputs['Detail'].default_value=3.;grain.inputs['Roughness'].default_value=.562
    link(nt,strip,0,grain,0)
    foot=None
    for x,y,z,sx,sy in runs:
        norm=vector('MULTIPLY',vector('SUBTRACT',pos,(x,y,z),'Object'),(1/sx,1/sy,8.))
        length=new('ShaderNodeVectorMath');length.operation='LENGTH';link(nt,norm,0,length,0)
        value=scalar(nt,length,-1.,1.,'Value');value.use_clamp=True
        foot=mathnode('MAXIMUM',foot,value) if foot else value
    mask=mathnode('MULTIPLY',foot,scalar(nt,grain,.876,.591))
    reference=bs.inputs['Roughness'].links[0].from_node
    r=mathnode('ADD',reference,scalar(nt,mask,-wear,.005))
    exposed=mathnode('ADD',r,scalar(nt,grain,.112,-.056))
    link(nt,exposed,0,bs,'Roughness')
    base=bs.inputs['Base Color'].links[0].from_node
    polish=mul(nt,base,scalar(nt,mask,-.196,1.012))
    link(nt,polish,0,bs,'Base Color')
    if ridges:
        micro=new('ShaderNodeBump')
        micro.inputs['Strength'].default_value=.389
        micro.inputs['Distance'].default_value=ridges
        link(nt,grain,0,micro,'Height')
        link(nt,bs.inputs['Normal'].links[0].from_node,'Normal',micro,'Normal')
        link(nt,micro,'Normal',bs,'Normal')
rub_track(sheet,[(-.48,-.196,.7435,.186,.195),(-.221,-.334,.7435,.136,.121),
                (.049,-.353,.7435,.175,.105),(.292,-.319,.7435,.132,.117),
                (.581,-.29,.7435,.131,.209)],.199,.000042)
rub_track(palm,[(-.22,-.45,.752,.186,.157),(.068,-.437,.752,.14,.166),(.278,-.435,.752,.132,.128)],.276)
thread=shade('Rail piping / waxed thread','797569',.602,.013,.45)
def swivel(headrest=True,salt=1):
    b=Parts('Fabric chair '+str(salt))
    r=np.random.default_rng(4521+salt)
    # Five star base with pivot yokes and twin casters. Tyres meet the raised deck.
    for j in range(5):
        rr=rz(j*TAU/5+.66*salt)
        t=b.local((0,0,0),rr)
        t.cube((.169,0,.111),(.313,.044,.031),darkal,.011,ry(.139),2)
        t.cube((.160,0,.129),(.291,.024,.0027),rail,.0012,ry(.139))
        t.cylinder((.316,0,.067),(.316,0,.111),.0176,darkal,20,.004)
        q=t.local((.316,0,.0),rz(float(r.uniform(-2.721,2.8))))
        q.cylinder((0,0,.057),(0,0,.087),.007,steel,14)
        q.cube((-.014,0,.049),(.06,.011,.037),rubber,.005,ry(-.247))
        for s in (-1,1):
            q.cylinder((-.027,.006*s,.0292),(-.027,.022*s,.0292),.0291,rubber,24,.0027)
            q.cylinder((-.027,.021*s,.0292),(-.027,.024*s,.0292),.0181,key,22,.0017)
            q.cylinder((-.027,.024*s,.0292),(-.027,.025*s,.0292),.0054,gun,14)
    for z,h,r,m in [(.083,.094,.068,darkal),(.177,.089,.047,key),(.266,.084,.038,gun),(.35,.058,.022,rail)]:
        b.cylinder((0,0,z),(0,0,z+h),r,m,28,.0021)
    b.cube((0,-.015,.401),(.262,.287,.067),darkal,.017,n=2)
    b.cylinder((.046,.023,.414),(.265,-.014,.375),.007,steel,20)
    b.cube((.246,-.021,.373),(.069,.058,.014),key,.006,ry(.121),2)
    b.cube((0,-.012,.444),(.431,.411,.044),darkal,.0187,n=2)
    b.cube((0,-.191,.438),(.143,.212,.033),gun,.009)
    b.cube((0,.003,.485),(.508,.471,.085),upholstery if salt!=1 else leather,.0419,n=4)
    for side in (-1,1):
        b.cube((side*.212,-.038,.437),(.153,.071,.024),darkal,.008)
        b.cube((side*.279,-.03,.526),(.03,.082,.186),darkal,.011,rx(-.131),2)
        b.cube((side*.279,-.016,.636),(.023,.059,.101),gun,.006,rx(-.131))
        b.cube((side*.279,.006,.686),(.06,.229,.026),rubber,.012,n=3)
        b.cube((side*.279,.007,.705),(.078,.243,.031),leather,.0155,n=3)
        b.cube((side*.301,-.03,.629),(.012,.031,.024),front,.004)
        b.nut((side*.294,-.029,.518),side*X,.0068,steel)
        b.cable([(side*.21,-.176,.51),(side*.217,.15,.51),(side*.19,.223,.497)],.00176,edge)
    # Contoured seat back and a real underside, joined along a welted rim.
    w=1.0 if headrest else .95
    def back(x,t,d=0):
        u=x*2.-1.
        z=.554+t*(.524 if headrest else .559)
        n=.232*(1.-.193*(t-.92)**2-.107*math.exp(-((t-.43)/.18)**2))
        x=u*n*(1.-.129*(abs(t-.5)*2)**10)
        y=-.253-.072*t-.026*t*t+.077*u*u+.046*sin(t*4.42)
        z-=.036*(u**6)*(2*t-1)
        return V(x,y+d,z)
    nu,nv=30,36
    for d,m,rev in [(0.,vent,False),(.047,upholstery if salt!=1 else leather,True)]:
        v=np.array([[back(x,t,d) for x in np.linspace(0,1,nu)] for t in np.linspace(0,1,nv)])
        b.grid(v,m,rev)
    for x,k in [(0,1),(1,-1)]:
        b.grid(np.array([[back(x,t,.047*i) for t in np.linspace(0,1,nv)] for i in (0,1)]),rubber,x==1)
        b.grid(np.array([[back(t,x,.047*i) for t in np.linspace(0,1,nu)] for i in (0,1)]),rubber,x==0)
        for d in [.006,.038]:
            b.cable([back(x,t,d)for t in np.linspace(0,1,nv)],.0043,leather)
            b.cable([back(t,x,d)for t in np.linspace(0,1,nu)],.0045,leather)
        b.cable([back(.5+x1*k*.413,t,-.002)for t in np.linspace(.05,.926,nv)for x1 in (1,)],.00241,gun)
    # Lumbar pivot, steel support, sliding head support and fixing hardware.
    b.cube((0,-.302,.517),(.094,.036,.185),darkal,.012,rx(.223),2)
    b.cube((0,-.307,.614),(.134,.045,.068),gun,.0128,n=2)
    for s in [-1,1]:
        b.cylinder((s*.068,-.307,.614),(s*.076,-.307,.614),.0227,rubber,28,.00173)
        b.nut((s*.075,-.307,.614),s*X,.008,steel)
        pts=bezier4((s*.024,-.317,.603),(s*.056,-.298,.674),(s*.057,-.377,.757),(s*.158,-.277,.844))
        b.cable(pts,.0146,darkal)
        b.cylinder(pts[-1],(s*.157,-.209,.844),.019,darkal,20,.0024)
        b.nut(pts[-1]+F*.002,F,.0066,rail)
    b.cube((0,-.312,.861),(.148,.028,.063),key,.009)
    b.cube((0,-.336,.964),(.069,.039,.228),darkal,.012,rx(.233),2)
    b.cube((0,-.324,.819),(.069,.034,.132),darkal,.008,rx(.021))
    b.cube((0,-.327,.927),(.034,.031,.078),soot,.007)
    for j in range(5):
        b.cube((0,-.352-j*.0022,.94+j*.011),(.038,.0034,.0028),steel,.0009)
    if headrest:
        for k in (-1,1):b.cylinder((k*.021,-.361,1.041),(k*.021,-.391,1.174),.00863,rail,16)
        b.cube((.0,-.337,1.157),(.289,.102,.134),leather,.042,rx(.091),3)
        b.cube((0,-.39,1.151),(.188,.024,.074),darkal,.012,rx(.105),2)
        for s in (-1,1):
            b.cable([(s*.111,-.386,z) for z in np.linspace(1.123,1.19,8)],.00172,edge)
            b.nut((s*.061,-.402,1.151),F,.0047,steel)
    return b.finish(False)
from switchgear import build_board,make_mouse,globe_lamp,M,pad,seal,shaft,frameal,edgeGlow
def display(b,k,active=True):
    # Screen plane is stationary while the 10.7 mm cassette floats on a
    # four-point service mount. Real dimensions in millimetres. No fat box
    # behind the panel. A cable carrier joins the VESA saddle to the mast.
    panel=readout('station-uhd-%02d'%k,2.33 if k%4 else 1.718) if active else canvas
    pad(b,(0,-10.98,1.3),(525.1,7.98,300.9),vent,2.818,n=2)
    pad(b,(0,-15.84,1.3),(524.58,1.74,299.642),absblack,.761,n=2)
    pad(b,(0,-16.938,1.3),(519.71,.661,295.079),canvas,.298,n=2)
    b.panel((0,-.017311,.00264),.516*X,.29025*Z,panel)
    # Anodised rolled rim, recessed panel rebates, the lower chin and controls.
    for i in (-1.,1.):
        pad(b,(i*261.787,-16.87,1.27),(1.319,1.701,298.351),darkal,.446)
        pad(b,(i*259.476,-17.06,2.64),(2.714,.714,291.767),absblack,.312)
        pad(b,(i*262.248,-11.884,1.321),(.611,7.547,294.528),frameal,.281)
        pad(b,(0,-16.811,1.57+149.257*i),(521.07,1.687,1.958),gun,.468)
        pad(b,(0,-17.42,2.64+145.956*i),(517.017,.781,1.616),absblack,.329)
    pad(b,(0,-16.846,-147.048),(522.024,3.087,8.483),vent,.746,n=2)
    pad(b,(0,-17.291,-149.91),(511.,2.36,.657),gun,.321)
    pad(b,(239,-18.268,-147.04),(7.03,.807,1.992),absblack,.37)
    pad(b,(239.08,-18.726,-147.11),(3.884,.396,1.034),edgeGlow if active else standby,.124)
    for i in range(5):
        pad(b,(161+i*13.31,-12.67,-150.67),(9.211,4.118,1.623),rubber,.418)
        pad(b,(161+i*13.31,-18.4,-147.1),(1.496,.094,.439),ivory,.039)
    # Offset electronics pod, split rear cover, speaker perforations and vent slots.
    pad(b,(0,-3.687,-38.16),(304.7,7.9,160.4),key,3.341,n=2)
    for i in range(24):
        pad(b,(-126.17+i*10.77,.255,27.34),(6.838,.782,12.956),hole,.337)
    for s in [-1,1]:
        for i in range(13):
            pad(b,(s*(175+4.422*i),-6.794,-121.318),(2.682,.583,16.07),absblack,.211)
        pad(b,(s*75.911,1.301,-72.294),(26.,3.614,14.091),hole,.783)
        pad(b,(s*75.911,5.616,-71.686),(16.,8.781,7.074),gun,.963)
        for j in (-1,1):b.nut(M(s*50.,3.056,j*50.),Y,.00492,steel,.00214)
    pad(b,(0,.552,0),(113.268,5.11,113.268),rail,2.069,n=2)
    pad(b,(0,9.108,0),(63.01,12.34,71.9),soot,2.38,n=2)
    shaft(b,(-38.713,19.212,0),(38.713,19.212,0),13.901,rail,28,1.63)
    shaft(b,(0,19.2,0),(0,75,0),12.72,gun,26,1.37)
    for i in [33.,58.,76.]:seal(b,(0,i,0),Y,13.1,1.297,rubber,26,6)
    pad(b,(0,76.,0),(46.1,12.041,48.131),darkal,4.34,n=2)
    for s in [-1.,1.]:
        b.cable(bezier4(M(s*75.91,9.734,-71.68),M(s*75.91,84.2,-71.68),
             M(s*17.14,55.176,-117.),M(s*17.6,149.,-171.39),21),.00248,silicone if s>0 else wire)
def console(b,plate,cabinet=False):
    # A 740 mm working surface and two sets of knees, raised cable channel
    # at the rear and replaceable 19-inch voice-loop panel.
    for s in (-1,1):
        b.cube((s*.838,0,.046),(.128,.793,.066),rubber,.014)
        for baseY in (-.303,.303):
            b.cylinder((s*.838,baseY,-.0042),(s*.838,baseY,.035),.041,gun,18,.00275)
        b.cube((s*.838,.0,.399),(.119,.74,.659),lacquer,.013)
        b.cube((s*.838,-.374,.391),(.084,.019,.573),front,.006)
        for j in range(4):
            b.cube((s*.838,-.388,.584+j*.024),(.071,.012,.0078),hole,.003)
        for h in [.141,.622]:
            b.nut((s*.838,-.386,h-.055),F,.0071,rail)
        b.cube((s*.918,0,.854),(.037,.949,.298),maple,.0061,n=2)
        b.cube((s*.918,.261,1.122),(.037,.425,.413),maple,.0061)
        # Solid sloping divider with solid endgrain and rubber edging.
        l=s*.918
        cross0=[(-.466,1.001),(.058,1.001),(.058,1.324),(-.466,1.01)]
        for x in (l-.0184,l+.0184):
            b.grid([[(x,*cross0[ii]) for ii in jj] for jj in ((0,1),(3,2))],maple,x<l)
        for j in range(4):
            b.grid([[(x,*cross0[ii]) for ii in (j,(j+1)%4)] for x in (l-.0184,l+.0184)],maple)
        b.cube((l,-.21,1.166),(.038,.612,.013),palm,.0048,rx(.539),2)
        b.cube((l,.267,1.33),(.038,.427,.016),palm,.0048,n=2)
        b.cube((s*.918,-.465,.9),(.025,.028,.167),rubber,.006)
        b.cube((s*.612,.326,.941),(.398,.174,.399),lacquer,.006)
        for j in range(5):
            b.cube((s*.62,.235,.885+j*.025),(.286,.026,.012),hole,.004)
        # Anodised end channels and countersunk side plates.
        b.cube((s*.935,.008,.739),(.0068,.909,.039),soot,.0021)
        b.cube((s*.903,.013,.894),(.0051,.904,.012),soot,.0018)
        b.cube((s*.895,.218,.858),(.011,.197,.053),carbon,.002)
        for o in (-1,1):
            b.nut((s*.898,.226+o*.097,.913),-s*X,.0073,steel)
        b.cube((s*.839,-.386,.235),(.094,.016,.201),soot,.0023)
        for k in range(9):b.cube((s*.839,-.4,.177+k*.014),(.067,.017,.006),rubber,.00078)
    b.cube((0,.321,.317),(1.663,.088,.541),darkal,.012)
    b.cube((0,.245,.551),(1.586,.11,.129),rubber,.012)
    b.cube((0,.018,.70),(1.797,.934,.063),lacquer,.014,n=2)
    b.cube((0,.003,.733),(1.81,.935,.021),sheet,.0053,n=2)
    b.cube((0,-.465,.712),(1.804,.041,.065),maple,.0083,n=2)
    b.cube((0,-.447,.745),(1.733,.066,.019),palm,.009,n=3)
    # Offset seam and a recessed channel on the soft edge of the writing surface.
    for side in [-1,1]:
        y=-.447+side*.0247
        b.cylinder((-.854,y,.75433),(.854,y,.75433),.000667,stitching,8)
        for i in range(164):
            x=-.848+i*.01038
            b.cylinder((x,y,.754697),(x+.00626,y,.754697),.000341,thread,6)
        # Smooth end castings take the load where the edge bolts to its track.
        x=.878*side
        b.cube((x,-.4463,.7466),(.0223,.0561,.0081),darkal,.00217,n=2)
        for dy in (-.017,.017):crosshead(b,(x,-.4463+dy,.75076),.00318,Z,steel,dy*30)
        # Wear strip below the front lip and metal splice plates on the veneer.
        b.cube((.865*side,-.48581,.712),(.043,.00276,.052),darkal,.00114,n=2)
        for dz in (-.015,.015):crosshead(b,(.866*side,-.48724,.712+dz),.00253,F,steel,dz*50)
    b.cube((0.,-.48591,.6923),(1.666,.00158,.0024),rubber,.000703)
    b.cube((0,.409,1.02),(1.804,.138,.553),sides,.011)
    b.cube((0,.334,1.236),(1.801,.036,.134),lacquer,.006)
    b.cube((0,.402,1.308),(1.811,.184,.026),maple,.005)
    b.cube((0,.133,.791),(1.792,.117,.095),soot,.0069)
    # VESA mast, anchors and cable elbows. Display geometry is independent per position.
    b.cube((0,.186,1.013),(.065,.069,.402),rail,.008)
    b.cube((0,.146,1.091),(1.096,.038,.051),key,.0058)
    for s in (-1,1):
        b.cube((s*.291,.119,1.096),(.108,.071,.094),rubber,.006)
        b.cable(bezier4((s*.29,.069,1.044),(s*.31,.206,.986),(s*.106,.176,.919),(s*.087,.164,.814)),.00667,silicone)
        b.cable(bezier4((s*.29,.068,1.041),(s*.34,.182,.96),(s*.208,.178,.961),(s*.183,.164,.812)),.00447,wire)
    # Outboard voice loops. Individual keycaps and pilots are physical.
    for side in (-1,1):
        t=b.local((.728*side,.086,.945),rx(-.323))
        t.cube((0,0,0),(.287,.107,.361),front,.011,n=2)
        t.cube((0,-.057,0),(.257,.011,.338),soot,.004)
        for i in range(4):
            for j in range(7):
                k=i*7+j
                t.cube((-.093+.031*j,-.068,.018-.031*i),(.026,.014,.026),key if k%5 else box,.00291)
                t.cube((-.093+.031*j,-.076,.025-.031*i),(.0187,.0023,.00431),
                       [green,unlit,unlit,unlit,standby,unlit,unlit,unlit,unlit,amberkey,unlit][(k+side)%11],.00101)
        for i in range(3):
            x=-.075+.076*i
            t.cylinder((x,-.061,-.126),(x,-.103,-.126),.0194,rubber,24,.002)
            t.cylinder((x,-.103,-.126),(x,-.105,-.126),.0162,darkal,26,.0009)
            t.cube((x+.003,-.1055,-.117),(.00217,.00064,.0094),ivory,orient=ry(.37))
        for i in range(8):t.cube((0,-.064,.077+.0095*i),(.182,.006,.0046),hole,.0009)
        plate.grave.ink_on(t,'COM   /   A' if side<0 else 'LOOP  /   B',(0,-.0637,.05),.161,.017)
    # Intercom circuit selector. The panel leaves the foreground clear.
    for j in range(28):
        x=-.51+.0375*j
        b.cube((x,.071,.791),(.0368,.019,.039),hole,.0026)
        b.cube((x,.0634,.792),(.032,.013,.034),key,.0019,n=2)
        b.cube((x,.0566,.802),(.017,.0017,.00248),[green,lamp,unlit,unlit,unlit,unlit,unlit,unlit,unlit,unlit,amberkey][j%11],.000552)
        text=('PRI','BKUP','MON','REC','PAD','NET A','NET B','CUE','TX 1','TX 2','LOS','AOS','TLM','CMD',
              'PWR','AIR','COM','DATA','VOX','TALK','ISO','INT','OUT','CAP','FLT','RNG','RED','HOLD')[j]
        plate.rub.ink_on(b,text,(x,.05673,.787),.00516*len(text),.0086)
    for j in range(8):
        crosshead(b,(-.527+j*.151,.0741,.82482),.00219,F,steel,.37*j)
    # Cable gland rail captures both USB tails below the voice loop.
    b.cube((0,.0751,.75728),(1.07,.0131,.018),soot,.00238)
    for x in (-.45,-.296,-.148,.0,.147,.298,.448):
        b.cube((x,.0682,.75728),(.124,.004,.0125),hole,.0023)
        for j in range(16):
            b.cube((x-.0585+.0078*j,.0659,.75728),(.00141,.00326,.012),rubber,.000447)
