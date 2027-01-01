"""Launch Control, room 4. The wall and workstations share a real 3D set.
Screen playback follows the flight board solver, 1:1 with the camera negative.
"""
from console_furniture import *
from functools import lru_cache
plate=Print()
fabric=matte('Wall baffle • perforated basalt','484D4D',.79,.04,.875,'dirty_carpet',.753)
carpet=matte('Carpet tile','485251',.754,.047,.673,'dirty_carpet',.812)
wall=matte('Repainted concrete','AEA48E',.691,.006,.647,'worn_plaster_wall',.476)
clad=matte('Wainscot','92663D',.384,.089,.646,'black_walnut_veneer_01',.438)
ceiling=matte('Suspended acoustic tiles','9A9A88',.781,.025,.51,'scuffed_cement',.423)
cove=shade('Cove / fluorescent','FFEDD1',.43,0,emit=5.16)
wash=shade('Luminaire / triphosphor','EBFBFF',.51,0,emit=9.43)
eco=shade('Fixture / unlit','95917E',.552,0)
dimmer=shade('Fixture / night','FDEABD',.495,0,emit=2.325)
guard=shade('Aisle lights','FFB250',.27,.09,emit=5.51)
rear=shade('Cabinet glazing','182127',.093,.68,coat=.289)
dim=shade('Backlit strip','FFAE56',.39,.01,emit=2.47)
shine=shade('Desk lamp reflector','CBC9B7',.284,.37,.173)
button=shade('Baltic key','2A5666',.364,.189,.419)
darkce=shade('Infill / louvres','191816',.59,.21,.174)
paper=[picture('checklist '+str(i),STORES/f'card-{i}.png') for i in range(2)]
def exit_module(t,s):
    # Tall contrast lettering, backlit diffusion area and a separate laminated
    # face, with test control, heat vents and an inspection pilot. No people.
    pad(t,(0,62.,2788.),(696.,65.,282.),lacquer,8.5,n=2)
    pad(t,(0,2.,2788.),(741.,98.,302.),rail,7.,n=2)
    pad(t,(0,-47.,2788.),(728.,15.,289.),rubber,4.21,n=2)
    pad(t,(0,-55.,2788.),(706.,11.,265.),exit_green,4.38,n=2)
    for j in (-1.,1.):
        for a in (-1.,1.):
            bpoint=t.pt(M(359.*j,-55.11,2788.+132.*a))
            t.nut(M(356.*j,-54.298,2788.+133.*a),F,.005632,steel,.002122)
        for k in range(11):pad(t,(367.*j,25.-4.8*k,2788.+92.),(8.,2.,81.),hole,.779)
    pos=t.pt(M(0,-61.23,2793.))
    letters=textplate('EXIT • east' if s>0 else 'EXIT • west',pos,'EXIT',.268,exit_white,F,0.,True)
    letters.data.space_character=1.13
    bpy.context.view_layer.update()
    local=letters.bound_box
    w=max(v[0] for v in local)-min(v[0] for v in local)
    h=max(v[1] for v in local)-min(v[1] for v in local)
    letters.scale=(.551/w,.169/h,1)
    for j in [-1.,1.]:
        pad(t,(j*311,-60.961,2788.),(6.35,1.6,202.),exit_white,.427)
    pad(t,(278,-61.923,2669.),(19.,3.,5.),green,1.381)
    pad(t,(-278,-62.114,2669.),(22.,5.,6.),gun,1.0)
    pad(t,(0,-8,2453),(1.124e3,76,51),darkal,6.)
    for j in [-1.,1.]:
        pad(t,(j*627,-92.,2200.),(18.,23.,170.),rail,2.3)
    screenlamp(t.pt(M(0,-86.,2700.)),t.pt(M(0,-201.,2133.)),(.096,.871,.549),1.317,.613,.097)
exit_green=shade('Exit • filtered emerald glass','063C30',.301,.014,emit=2.21,coat=.252)
exit_white=shade('Exit • translucent white lettering','CCFFF0',.377,.012,emit=2.738)
def notebook(b,k):
    # 214 x 306 mm binder, metal clasp, top sheet and pen.
    b.cube((0,0,.00475),(.214,.306,.0095),dustblue if k==1 else heater,.00184)
    b.cube((0,0,.0139),(.205,.296,.0087),paperwhite,.00076)
    for n in range(10):
        pad(b,(.208*cos(n),.469*sin(n),15.44+n*.293),(205.3-.289*cos(n),295.8+.855*sin(n),.255),paperwhite if n%3 else ivory,.067,rz(.00411*sin(n*3)))
    b.panel((0,.0,.0187),.201*X,.291*Y,paper[k])
    pad(b,(0,138,20),(89.,18.,3.7),gun,1.15,n=3)
    for s in (-1,1):
        b.nut(M(s*39,139,21.89),Z,.00256,steel,.000913)
        pad(b,(s*29,137,23.7),(4.,16.,6.43),rail,1.0,n=2)
        pad(b,(s*28,124,19.88),(17.,5.,2.46),rubber,.816)
    shaft(b,(-33.,136.8,24.2),(33.,136.8,24.2),2.7,steel,27,.367)
    b.cable(M((-29,136.8,25),(-45.72,123.391,21.),(-46.2,118.4,20.35),
              (-42.,116.,20.18),(42.,116.,20.18),(46.2,118.4,20.35),(45.72,123.391,21.),(29.,136.8,25.)),.001527,rail)
    t=b.local(M(-2.1,-72 if k else -81.,23.61),rz(.183 if k else -.335))
    shaft(t,(-60,0,0),(59,0,0),4.515,button if k else soot,40,.324)
    shaft(t,(-61,0,0),(-43.,0,0),4.854,rubber,36,.622)
    shaft(t,(-61.43,0,0),(-71.,0,0),4.42,steel,34,.176,1.01)
    shaft(t,(-71,0,0),(-73.37,0,0),.685,gun,18)
    for j in range(11):shaft(t,(-60.+1.523*j,0,0),(-59.53+1.523*j,0,0),4.931,gun,30)
    shaft(t,(36.2,0,0),(63.2,0,0),4.881,heater,36,.254)
    shaft(t,(58.2,0,0),(66.7,0,0),3.411,steel,26,.439)
    shaft(t,(66.7,0,0),(71.3,0,0),2.956,gun,22,.419)
    pad(t,(44.,0.,5.927),(33.641,3.972,1.173),steel,.537,n=2)
    pad(t,(60.2,0,4.421),(3.834,3.997,4.11),rail,.781,n=2)
    pad(t,(28.7,0,5.12),(3.901,3.919,1.68),rail,.707,n=2)
def line_return(t,x,lead,collar):
    # Captive, keyed patch socket under the voice keys. The cable centre
    # line runs up through the axis of the stepped clamping nut.
    p=V(x,.0674,.75768)
    t.cube(p,(.021216,.0074,.01542),rubber,.00239,n=2)
    t.cylinder(p-Y*.00343,p-Y*.00531,.00705,music,6,.000286)
    t.cylinder(p-Y*.0049,p-Y*.01334,.00587,acetal,28,.000664)
    t.hoop(p-Y*.0061,Y,.00596,.000585,collar,24,7)
    t.hoop(p-Y*.0081,Y,.00593,.00032,rail,24,7)
    q=np.asarray(lead,dtype='f4');v=p-Y*.0127
    a=v-q;unit=a/float(np.linalg.norm(a))
    t.cylinder(q,v,.00308,cablecoat,20,.00025)
    for j in range(6):
        t.hoop(v-a*(.094+.144*j),unit,.00361-.000099*j,.000488,rubber,21,6)
def hanger(t,q):
    # The fork bears on the underside of the headband. A retained soft
    # stop keeps the set on the stand when the deck is vibrating.
    z=.13095
    q.cylinder((.162,0.,z),(-.026,0.,z),.00583,music,28,.000813)
    q.cylinder((-.0289,0.,z),(-.0231,0.,z),.01487,acetal,33,.00137)
    q.cylinder((-.0278,0.,z),(-.0302,0.,z),.00626,ferric,30,.000638)
    q.nut((-.0302,0.,z),-X,.00342,gun,.00122,True,17)
    # 6.1 mm radius rubber sleeve. The contact plane is z = 137.05 mm.
    q.cylinder((-.0216,0.,z),(.029,0.,z),.0061,rubber,28,.00026)
    for i in range(4):
        q.hoop((.104+.00259*i,0.,z),X,.00577,.000634,rail,23,6)
    q.cylinder((.151,0.,z-.001),(.151,0.,z+.011),.0091,soot,24)
    t.cylinder((-.726,-.087,1.116+z),(-.726,.312,1.116+z),.0112,gun,26,.00117)
    t.cube((-.726,.318,1.116+z),(.074,.03,.065),gun,.0031)
    # A desk return is in front of and clear of the sloping intercom,
    # with two clamping rings around its weather seal.
    head=V(-.783,-.227,1.116)+rz(1.184)@V(.008,.111,-.366)
    port=V(-.816,-.056,.74347)
    t.cylinder(port,port+Z*.00216,.01517,rail,33,.000668)
    t.cylinder(port+.00162*Z,port+.00338*Z,.01153,rubber,32,.00056)
    t.cylinder(port+.00282*Z,port+.01078*Z,.0063,acetal,22,.0007)
    t.hoop(port+.0085*Z,Z,.00628,.00072,ferric,24,7)
    t.cylinder(port+.00816*Z,port+.01643*Z,.00353,rubber,20,.00076)
    t.cable(bezier4(head,head+V(-.005,.031,-.008),V(-.877,-.071,.74733),V(-.854,-.061,.75633),36),.00222,cablecoat)
    t.cable(bezier4(V(-.854,-.061,.75633),V(-.831,-.051,.76533),port+Z*.046,port+Z*.01397,36),.00222,cablecoat)
def desk_group():
    chair=[swivel(i!=0,i) for i in range(3)]
    shell=Parts('Palisander console');console(shell,plate);shell.finish(False)
    boards=[]
    for a in range(2):
        b=Parts('Keypad '+str(a));build_board(b,True,not bool(a));boards.append(b.finish(False))
    b=Parts('Telephone');basephone(b,(0,0,0),0,plate)
    tel=b.finish(False)
    lights=[]
    for on in (False,True):
        b=Parts('Lamp '+str(int(on)));p0,d0=globe_lamp(b,on);lights.append(b.finish(False))
    b=Parts('Desk microphone');deskmic(b,(0,0,0))
    plate.rub.ink_on(b,'PTT',(.0,-.0221,.02872),.011,.0059,X,Y)
    for s in (-1,1):
        for w in (-1,1):b.nut((s*.02641,w*.038,.022367),Z,.001692,steel,.000608,True,16)
    b.cable(bezier4((.0,.039,.012),(.0,.097,.006),(-.02,.173,.0024),(.032,.259,.016)),.001974,silicone)
    speaker=b.finish(False)
    b=Parts('Track');make_mouse(b);pointer=b.finish(False)
    b=Parts('Rail, panels and station details')
    rnd=np.random.default_rng(13893)
    n=0;baselines=[]
    for row in range(4):
        z=.22*row;y=-3.39-2.46*row
        for col in range(6):
            # Two blocks of three, with a clear centre aisle and separate cable riser.
            k=row*6+col
            x=(col-2.5)*1.887+(1 if col>2 else -1)*(.858+1.372*(row==3))
            pos=V(x,y,z)
            t=b.local(pos)
            shell.copy_at(pos)
            for s in (-1,1):
                page=k if s<0 else [7,10,0,14,18,3,9,2,10,15,11,9,3,12,5,7,20,15,13,9,19,18,7,12][k]
                good=not ((s<0 and k in (5,13)) or (s>0 and k in (2,8,17,20)))
                display(t.local((s*.287,.014,1.096),rz(-s*.066)@rx(-.047)),page,good)
                n+=int(good)
            # One backlit call sign on the desk. A fastener and a boot selector each end.
            t.cube((0,.277,1.321),(.501,.065,.098),soot,.009,n=2)
            t.cube((0,.243,1.321),(.454,.0087,.081),key,.003)
            plate.light.ink_on(t,STATIONS[k],(0,.238,1.321),min(.388,.041*len(STATIONS[k])+.008),.068)
            for side in (-1,1):t.nut((side*.233,.244,1.321),F,.0076,steel)
            # Keyboard, mouse, grease pencil, checklists and a line telephone.
            keyboard=V(-.073+.035*rnd.random(),-.235+.043*rnd.random(),.7441)
            K=rz(float(rnd.uniform(-.093,.064)))
            mouse=V(.304,-.224,.744);A=rz(float(rnd.uniform(-.156,.128)))
            boards[0 if k in (4,9,15,21) else 1].copy_at(pos+keyboard,K)
            pointer.copy_at(pos+mouse,A)
            from switchgear import wire_station
            wire_station(t,keyboard,K,mouse,A)
            if k not in (3,6,19):
                tel.copy_at(pos+V(-.537,-.179,.74358),rz(.161))
                line_return(t,-.52291,(-.5249,.04019,.75634),music)
            if k in (0,3,5,7,9,12,14,15,17,20,21,23):
                notebook(t.local((.541,-.242,.74358),rz(float(rnd.uniform(-.136,.061)))),k%2)
            if k%4!=2:
                speaker.copy_at(pos+V(-.354,-.191,.744),rz(.24))
                line_return(t,-.38832,(-.39276,.03346,.75568),pwrsave)
            if k in (2,5,6,8,11,13,15,16,19,20,22):
                c=pos+V(.771,-.253,.74358)
                on=k not in (5,6,13)
                # Vary each arm a little on its vertical bearing.
                rot=rz(.147*sin(k*3.74)+.055)
                lights[int(on)].copy_at(c,rot)
                # Every lamp returns through the brush-lined cable port in the fascia.
                start=c-pos+rot@M(-19.,175,2.89)
                stop=V(.768,-.008,.7414)
                t.cylinder(stop,stop+.00376*Z,.0221,gun,28,.00069)
                t.cylinder(stop+.00319*Z,stop+.00406*Z,.0172,rubber,28,.00057)
                t.cable(bezier4(start,start+.046*Y,stop+.029*Z-.012*Y,stop+.0036*Z,26),.00264,wire)
                if on:
                    cp=c+rot@p0
                    screenlamp(cp,cp+rot@d0,(1.,.633,.329),4.196+.523*math.sin(k*2.69),.111,.119)
            # Headset rests on its hook. The lead returns to the voice switch rack.
            if k in (8,14,15,16,18,21):
                q=t.local((-.783,-.227,1.116),rz(1.184))
                commset(q)
                hanger(t,q)
            if k==15:
                # Cool grazing light from the two displays and the interphone
                # lamps. Restrict to the near console where the lenses see the desk.
                screenlamp(pos+V(-.243,-.029,1.061),pos+V(-.387,-.296,.747),(.372,.663,1.),2.586,.468,.133)
                screenlamp(pos+V(.286,-.037,1.033),pos+V(.249,-.249,.743),(.269,.573,.875),1.21,.419,.161)
            # The task chair can roll without intersecting the desk or riser face.
            ay=-rnd.uniform(.857,1.149);ax=rnd.uniform(-.249,.226)
            ang=float(rnd.uniform(-.793,.691))
            if k in (8,15):ax=.174;ay=-1.161;ang=-.935
            if k==14:ax=.562;ang=.29
            if k in (2,9):ax=.655 if k==2 else -.596;ang=1.146
            if k==15:ax=.354;ay=-.99;ang=-.856
            cp=pos+V(ax,ay,.001)
            chair[(k*7+row*5)%3].copy_at(cp,rz(ang))
            baselines.append(dict(k=k,desk=list(map(float,pos)),seat=list(map(float,cp)),yaw=ang))
        for side in (-1,1):
            screenlamp((side*3.72,y-.089,z+1.116),(side*3.72,y-1,z+.883),(.37,.698,.985),46.,5.18,.336)
    b.finish()
    return {'stations':len(baselines),'active_displays':n,'locations':baselines,
        'intercom_returns':39,'hook_stands':6,'desk_lamps':11,'powered_lamps':8,'display_edge_mm':10.7,'key_layout':'ANSI 104',
        'key_spacing_mm':19.05,'mouse_mm':[62.,113.,38.],'exit_signs':2}

def wall_display(b):
    # A recessed, tiled direct-view wall. The emitting surface has its own
    # specular cover. Service rails and access trims stand proud of that glass.
    width=9.48;height=width*1536/3600.;centre=4.109
    b.cube((0,.173,3.575),(20.3,.312,7.612),darkce)
    b.cube((0,-.059,centre),(9.817,.164,4.365),rubber,.031)
    b.cube((0,-.153,centre),(9.583,.038,height+.113),soot,.006)
    b.panel((0,-.173,centre),width*X,height*Z,hero_screen(4.271))
    # Panel joins are subpixel at distance. They do not cross a bezel.
    for k in range(1,12):b.cube((-width*.5+width*k/12,-.1745,centre),(.0026,.0014,height),rubber)
    for k in range(1,6):b.cube((0,-.1745,centre-height*.5+height*k/6),(width,.0014,.0026),rubber)
    for s in (-1,1):
        b.cube((s*4.823,-.151,centre),(.073,.069,4.224),lacquer,.0093)
        b.cube((s*4.785,-.175,centre),(.0092,.027,4.226),rail,.0022)
        b.cube((0,-.145,centre+s*2.12),(9.729,.095,.076),lacquer,.005)
        for j in range(8):
            b.nut((s*4.821,-.184,2.157+.548*j),F,.0125,rail)
        # Individual diagnostics monitors on modular frames.
        b.cube((s*6.36,-.05,centre),(2.73,.133,4.34),fabric,.024)
        for k in range(3):
            z=centre+1.385*(k-1)
            c=s*6.362
            b.cube((c,-.17,z),(2.362,.133,1.337),lacquer,.016)
            b.cube((c,-.24,z),(2.258,.023,1.278),rubber,.008)
            p=[0,7,10,14,19,21][3*(s>0)+k]
            b.panel((c,-.252,z),2.198*X,1.236*Z,readout('station-uhd-%02d'%p,2.062))
            b.cube((c+1.107,-.242,z-.652),(.0146,.023,.0082),sage,.002)
        b.cube((s*4.968,-.119,4.124),(.032,.034,4.98),maple,.002)
        b.cube((s*7.767,-.108,3.227),(.064,.092,6.444),rail,.004)
        for i in range(5):
            b.cube((s*(8.033+.433*i),-.023,3.878),(.428,.104,5.731),clad,.006)
        # Circulation doors, acoustic lining and door levers.
        t=b.local((s*8.691,-.184,0))
        t.cube((0,.015,1.201),(1.43,.142,2.4),key,.016)
        t.cube((0,-.059,1.164),(1.352,.074,2.321),maple,.007)
        t.cube((s*.341,-.092,1.528),(.321,.026,.644),steel,.008)
        t.cube((s*.341,-.109,1.528),(.289,.016,.601),rear,.005)
        t.cube((s*.518,-.098,1.011),(.086,.028,.233),gun,.004)
        t.cylinder((s*.518,-.099,1.045),(s*.518,-.184,1.045),.0136,rail,18)
        t.cylinder((s*.518,-.177,1.045),(s*.387,-.177,1.045),.0139,rail,16,.003)
        exit_module(t,s)
    # Continuous service run at the foot of the display.
    for i in range(-8,8):
        t=b.local((.961*(i+.5),-.128,0))
        t.cube((0,0,.906),(.951,.151,1.782),fabric,.005)
        t.cube((0,-.027,.637),(.94,.128,.928),lacquer,.009)
        t.cube((0,-.068,1.69),(.941,.044,.13),soot,.002)
        for j in range(5):
            t.cube((0,-.097,1.635+j*.026),(.91,.023,.0139),rubber,.002,rx(.26))
        t.cube((.0,-.085,1.286),(.886,.031,.201),darkal,.0054)
        for j in range(4):
            t.cube((-.372+.187*j,-.104,1.281),(.164,.023,.131),gun,.003)
            t.cube((-.372+.187*j,-.119,1.273),(.139,.021,.102),hole,.002)
            t.cube((-.313+.187*j,-.133,1.307),(.009,.002,.009),hue(1 if (i+j)%7==0 else 0))
        t.cube((0,-.109,.997),(.831,.037,.032),key,.007)
    for z in (1.881,6.397):
        b.cube((0,-.127,z),(15.592,.148,.152),clad,.007)
        b.cube((0,-.198,z-.054),(15.57,.027,.021),soot,.002)
        b.cube((0,-.167,z-.078),(15.553,.027,.016),dim,.002)
    for k in range(32):b.cube(((k-15.5)*.478,-.012,6.77),(.469,.064,.597),fabric)
    # Soft light sources behind the edge of frame are explicitly sampled too.
    screenlamp((0,-.241,4.011),(0,-5,2.58),(.391,.746,1.),522,8.83,3.776)
    for s in (-1,1):
        screenlamp((s*6.367,-.305,4.),(s*4.36,-4.,2.22),(.43,.678,.874),123,2.179,3.927)
    screenlamp((0,-.25,1.785),(0,.22,.741),(1.,.519,.19),86,14.93,.054)
def construction(b):
    # Width 20.4 m, usable ceiling 6.9 m, 4 rows with 0.22 m rise.
    b.cube((0,-7.3,-.152),(20.4,15.1,.30),carpet)
    b.cube((0,-14.56,3.7),(20.4,.24,7.48),fabric)
    for row in (1,2,3):
        y=-2.669-2.46*row
        # At least a complete chair base on each landing.
        z=row*.22
        b.cube((0,y-1.23,z-.114),(20.3,2.46,.221),carpet)
        b.cube((0,y-.007,z-.137),(20.25,.033,.156),front,.008)
        b.cube((0,y-.021,z-.012),(20.25,.079,.024),rubber,.0054)
        for x in (0,-7.18,7.18):
            b.cube((x,y+.131,z-.18),(1.671,.264,.134),carpet,.0091)
            for j in range(2):
                b.cube((x,y+.226*j+.008,z-.042-.105*j),(1.59,.044,.0137),guard,.0019)
                b.cube((x,y+.226*j-.012,z-.003-.105*j),(1.61,.039,.005),floorstrip,.0012)
    b.cube((0,-13.738,.472),(20.3,2.455,.375),carpet)
    # Carpet tile joints, a centre-aisle service duct and flush riser lights.
    for row in range(4):
        y=-2.669-2.46*row;z=.22*row-(.0018 if not row else .0033)
        for k in range(4):
            b.cube((0,y-.614*k,z),(15.578,.0046,.0012),key)
        for k in range(-12,13):
            xx=.614*k
            b.cube((xx,y-1.229,z),(.0046,2.454,.0011),key)
        for side in (-1,1):
            t=b.local((.835*side,y-1.154,z))
            t.cube((0,0,0),(.04,2.291,.0081),rubber,.002)
            t.cube((0,0,.0042),(.0132,2.263,.0021),front,.00092)
            for v in [-.901,.13,.948]:
                t.cube((0,v,.007),(.037,.092,.009),gun,.0021)
                t.cube((0,v,.012),(.018,.064,.0027),dim,.00058)
            # Small pools of light in the retreats for the side stair.
            area('Riser spill',(side*7.327,y-1.139,.4+z),(side*7.63,y-.85,z),1.769,(1.,.599,.186),.262,.04)
    # Exposed side elevation, rails and technical galleries. The smoked glazing
    # reflects displays and exit practicals and is kept dark inside.
    for s in (-1,1):
        t=b.local((s*10.155,0,0),rz(-s*pi/2))
        t.cube((7.1*s,.104,3.591),(14.63,.172,7.34),darkce)
        for j in range(12):
            x=s*(.622+j*1.2)
            t.cube((x,.017,1.173),(1.191,.099,2.452),clad,.008)
            # Window gaskets, retention rails and joinery on either side of the gallery.
            for a in (-1.,1.):
                t.cube((x+a*.566,-.083,3.492),(.022,.025,2.047),rubber,.004)
                t.cube((x+a*.534,-.046,2.143),(.049,.039,.159),darkal,.006)
                for i in [-1,1]:
                    t.nut((x+a*.534,-.0654,2.143+.053*i),F,.00723,steel,.00311)
            t.cube((x,-.003,3.493),(1.187,.134,2.117),gun,.006)
            t.cube((x,-.029,3.468),(1.137,.104,2.028),rear,.005)
            for k in range(4):
                t.cube((x+(k-1.5)*.3,-.001,5.951),(.291,.179,2.706),fabric,.005)
            t.cube((x,-.096,4.617),(1.192,.166,.156),clad,.006)
            t.cube((x,-.177,4.64),(1.154,.019,.0198),cove,.0027)
        t.cube((s*7.13,-.114,2.36),(14.55,.346,.152),maple,.006)
        t.cube((s*7.13,-.179,2.213),(14.55,.15,.039),dimmer)
        for row in range(3):
            y=-2.41-2.46*row;z=.219*row
            for i in range(3):
                yy=y-i*1.23
                b.cylinder((s*8.536,yy,z-.083),(s*8.536,yy,z+1.11+i*.11),.027,steel)
                b.cylinder((s*8.536,yy,z-.052),(s*8.536,yy,z+.078+i*.11),.097,gun,24,.005)
            for k in range(2):b.cylinder((s*8.536,y,z+1.119-.459*k),(s*8.536,y-2.46,z+1.339-.459*k),.032 if k==0 else .015,rail)
    # Individual light trays. Each has a mechanical trim, louvres and a source.
    b.cube((0,-7.1,7.368),(21.,14.9,.394),darkce)
    for i in range(16):
        x=(i-7.5)*1.247
        for j in range(12):
            y=-.62-1.218*j
            b.cube((x,y,7.014),(1.23,1.202,.138),ceiling,.005)
            if i in (0,3,6,9,12,15):
                b.cube((x,y,6.918),(.584,1.198,.091),rubber,.008)
                for k in range(8):b.cube((x-.218+.062*k,y,6.871),(.037,1.142,.022),front,.002)
            elif j%3==0:
                b.cube((x,y,6.917),(1.203,.649,.132),gun,.004)
                cold=i<7 or i>=12
                src=eco if (j==0 or i==10) else (wash if j>=6 else dimmer) if cold else cove
                b.cube((x,y,6.857),(1.148,.581,.036),src,.004)
                for k in range(9):b.cube((x-.493+.124*k,y,6.829),(.008,.589,.028),rail,.002)
    # The two side aisles receive blue service lighting, angled away from the display.
    for s in (-1,1):
        area('Indigo rake',(s*7.538,-.717,5.83),(s*8.881,-.15,1.051),79.,
             (.238,.574,1.),.193,1.064)
        area('Night baffle',(s*2.756,-10.351,4.17),(s*1.824,-8.271,1.211),48.6,
             (.431,.758,1.),1.667,.252)
    for x in [-6.153,0,6.153]:
        for j in (3,6,9):
            y=-.619-1.218*j
            p=193. if j<6 else 303.
            area('Ceiling fill',(x,y,6.768),(x,y+.346,.73),p,
                (.483,.763,1.) if x<0 else (1.,.893,.712),4.453,.771)
    for s in (-1,1):
        area('Service lighting',(s*9.653,-6.313,2.147),(s*7.33,-6.25,1.35),108.,(1.,.517,.204),.19,8.883)
    area('Baffle wash',(0,-.524,6.572),(0,.113,4.708),71.,(.378,.71,1.),12.,.053)
def view(i,camera):
    if args.shot=='solution':
        t=(i+.5)/153.;e=t*.69+rng(t)*.31
        src=(-4.236+2.029*e,-6.87-1.663*e,2.482+.212*e)
        target=(-1.27+1.162*e,-.181,4.067-.091*e)
        camview(camera,src,target,36.349-6.284*e,3.207,target,-.48+.51*e)
    else:
        # A diagonal, slightly rising camera rail. Begin on the actual FLIGHT
        # panel and let the sight line settle on the departure solution.
        # Ease forward from a tabletop mark. The keyboards and pointer are
        # in a common focal plane before the wider reveal of the room.
        t=(i+.5)/195.;e=t*(.019+.228*rng(t/.445))+.753*rng(t)
        src=(2.207-2.162*e,-9.299-3.877*e,1.723+1.898*e)
        aim_A=Vector((1.934,-8.478,1.323))
        aim_B=Vector((.036,-1.856,2.018))
        # Interpolate normalized sight rays. Interpolating metre target points
        # would whip upwards at the first key where subject distance is small.
        centre=Vector(src)
        d1=(aim_A-Vector((.016,0.,.057))-Vector((2.207,-9.299,1.723))).normalized()
        d2=(aim_B-Vector((.045,-13.176,3.621))).normalized()
        ray=d1.lerp(d2,rng(e*1.29)*.6+.4*e)
        # Counter-pan as the carriage recedes. This keeps the keyboard on
        # the lower left third while the lamp enters on the right third.
        # The camera finishes looking across the aisle at the two exit lights.
        lamp=rng((i-3.)/49.)*(1.-rng((i-52.)/94.))
        ray+=Vector((.433*lamp-.116*(1.-rng(i/57.)),0.,.042*lamp))
        target=centre+ray.normalized()
        foc=Vector((1.806,-8.533,1.215)).lerp(Vector((.0,-.178,3.64)),rng((t-.164)/.512))
        close=1.-rng((t-.061)/.277)
        camview(camera,src,target,25.41-5.63*e+6.057*(1.-rng(t*2.196)),4.68-.88*e+3.67*close,foc,-.613+.564*e)
def desk_exposure(i):
    # 1/120 s under the console practicals. Open the electronic shutter for
    # the wider travelling shot, with extra samples in the foreground.
    return round(72+86*rng((i-13.)/39.),4),args.spp+(4 if i<27 else 2 if i<43 else 0)
def install():
    room=Parts('Firing room')
    wall_display(room);construction(room);room.finish()
    data=desk_group();plate.finish()
    return data
if __name__=='__main__':
    assert args.shot in ('solution','gallery')
    sc.world.color=(.017,.022,.031)
    sc.view_settings.exposure=-.647
    sc.cycles.max_bounces=3;sc.cycles.diffuse_bounces=1;sc.cycles.glossy_bounces=2
    if args.shot=='gallery' and args.tag=='ops2':
        # Preserve second reflections in the handset, lamp and glass.
        # The third reflection in a diffuse bounce is below the room fill.
        sc.cycles.max_bounces=2
    data=install()
    run(DIALOG[args.shot][1],view,shutter=158,notes=data,expose=desk_exposure if args.shot=='gallery' else None)
