"""Forward cabin port, seen from the pressure vessel. Metres, outboard is +Y.
Pressure and debris panes, replaceable scratch pane, secondary seals,
clamp ring, blind module, protected cabling and a padded interior liner.
"""
from finishes import *
import math
plate=Print()
baseFlange=matte('Marine aluminium casting','A9A08D',.341,.675,.68,'metal_plate_02',1.34)
barrel=matte('Dull black anodising','273235',.413,.698,.593,'metal_plate_02',1.65)
dull=matte('Pressure hoop','AAA698',.284,.891,.462,'metal_plate_02',1.4)
gild=matte('Pale chromate finish','B5A381',.324,.755,.586,'metal_plate_02',1.36)
rub=shade('Low-outgassing seal','222326',.609,.041,.273)
isolation=shade('Isolation band','ADA390',.423,.114,.497)
gray=shade('ABS interior','68675D',.391,.128,.671)
wrap=shade('Fire-resistant liner','B5AE96',.666,.018,.921,3.43,var=(.238,.411,'735332'))
knot=shade('Quilt edging','8B816F',.693,0,.724,2.86)
floss=shade('Polyamide cord','D8D3BD',.614,0,.756,3.03)
capture=matte('Foam guard','373939',.484,.025,.715,'brown_leather',1.236)
bound=matte('Cracked enamel','C1BEAC',.436,.161,.764,'metal_plate_02',1.214)
handle=shade('Emergency handle','B13721',.428,.26,.644,coat=.14,var=(.129,.526,'4A2A16'))
tracer=shade('Torque stripe','C95132',.532,.09,.485)
amberline=shade('Heater element','A48753',.36,.74,.327)
telemetry=shade('Panel / reflected green','BDEFFA',.372,.07,emit=3.01)
mask=shade('Blacked out stowage','0A0C0D',.605,.02)
lampW=shade('Guarded inspection light','FFCB86',.346,.09,emit=11.9)
VIEW=P/'stores'/'earth'
def background():
    # Texture lookup uses the actual direction leaving the last pane. The
    # radiance map therefore stays at optical infinity throughout the move.
    world=sc.world
    world.use_nodes=True
    n=world.node_tree
    n.nodes.clear()
    create=n.nodes.new
    output=create('ShaderNodeOutputWorld')
    v=create('ShaderNodeTexCoord')
    split=create('ShaderNodeSeparateXYZ');link(n,v,'Generated',split,0)
    den=create('ShaderNodeMath');den.operation='MAXIMUM'
    den.inputs[1].default_value=.001;link(n,split,'Y',den,0)
    uv=create('ShaderNodeCombineXYZ')
    for src,dst in (('X','X'),('Z','Y')):
        f=create('ShaderNodeMath');f.operation='DIVIDE'
        link(n,split,src,f,0);link(n,den,0,f,1)
        link(n,scalar(n,f,.5/.317,.5),0,uv,dst)
    env=loadpic(n,VIEW/'map-0001.png')
    if not args.test or all((VIEW/f'map-{i+1:04d}.png').is_file() for i in args.test):
        env.image.source='SEQUENCE'
    else:
        print('TEST lens position only with the first environment',flush=True)
    env.image_user.frame_start=1
    env.image_user.frame_duration=144;env.image_user.frame_offset=0
    env.image_user.use_auto_refresh=True;env.image_user.use_cyclic=False
    env.extension='CLIP';env.interpolation='Linear'
    link(n,uv,0,env,'Vector')
    sky=create('ShaderNodeBackground')
    sky.inputs['Strength'].default_value=3.086
    link(n,env,0,sky,0);link(n,sky,0,output,'Surface')
    # Avoid importance sampling the tiny sky disc through a set of dielectric
    # planes. A soft source, matched to its solid angle, provides the blue fill.
    world.cycles.sampling_method='NONE'
    return env
def glass(name,ior,transmission):
    m=bpy.data.materials.new(name);m.use_nodes=True
    n=m.node_tree
    n.nodes.clear()
    end=n.nodes.new('ShaderNodeOutputMaterial')
    q=n.nodes.new('ShaderNodeBsdfRefraction')
    q.inputs['IOR'].default_value=ior;q.inputs['Roughness'].default_value=.0
    q.inputs['Color'].default_value=(*transmission,1.)
    link(n,q,0,end,0)
    return m
def ghosts(n,coat,grime):
    """Mirror solution of three of the out-of-focus strips on the back wall.
    Evaluate directly on the protected screen, in metres. The virtual image
    moves with the camera, deposits remain fixed to the optical coating. The
    displaced weaker return is from the far side of the scratch plate.
    """
    new=n.nodes.new
    geo=new('ShaderNodeNewGeometry')
    c=new('ShaderNodeSeparateXYZ');link(n,geo,'Incoming',c,0)
    def op(mode,a,b=None):
        m=new('ShaderNodeMath');m.operation=mode
        for i,s in enumerate((a,b)):
            if s is None:continue
            if isinstance(s,(float,int)):m.inputs[i].default_value=s
            elif isinstance(s,tuple):link(n,s[0],s[1],m,i)
            else:link(n,s,0,m,i)
        return m
    def vec(mode,a,b):
        m=new('ShaderNodeVectorMath');m.operation=mode
        for i,s in enumerate((a,b)):
            if isinstance(s,tuple) and len(s)==3:m.inputs[i].default_value=s
            elif isinstance(s,tuple):link(n,s[0],s[1],m,i)
            else:link(n,s,0,m,i)
        return m
    def mirror(offset):
        q=op('DIVIDE',offset,(c,'Y'))
        d=new('ShaderNodeVectorMath');d.operation='SCALE'
        link(n,geo,'Incoming',d,0);link(n,q,0,d,3)
        return vec('ADD',(geo,'Position'),d)
    def soft(q,origin,axis,sigmas):
        p=vec('SUBTRACT',q,origin)
        a=vec('DOT_PRODUCT',p,axis)
        b=vec('DOT_PRODUCT',p,(-axis[2],0.,axis[0]))
        t=scalar(n,a,1./sigmas[0],0.,'Value')
        v=scalar(n,b,1./sigmas[1],0.,'Value')
        mag=op('ADD',op('MULTIPLY',t,t),op('MULTIPLY',v,v))
        return op('EXPONENT',scalar(n,mag,-.75,.0))
    q=mirror(1.455-.00577)
    streak=soft(q,(.116,0.,.382),(.96816,0.,.250316),(.249,.0236))
    secondary=soft(mirror(1.47),(.116,0.,.385),(.96816,0.,.250316),(.252,.0368))
    lamp=op('ADD',scalar(n,streak,.0228,.0),scalar(n,secondary,.0091,.0))
    side=mirror(1.524)
    w=soft(side,(-.306,0.,.089),(0.,0.,1.),(.342,.0287))
    v=soft(side,(-.308,0.,.051),(0.,0.,1.),(.383,.1063))
    backlight=soft(side,(.816,0.,.168),(0.,0.,1.),(.371,.045))
    traces=scalar(n,grime,.167,.00157,'Blue')
    shade=op('ADD',op('ADD',scalar(n,w,.021,.0),scalar(n,v,.0031,.0)),scalar(n,backlight,.027,.0))
    blue=op('ADD',traces,shade)
    def color(q,tint):
        m=new('ShaderNodeEmission');m.inputs[0].default_value=(*tint,1.)
        link(n,q,0,m,1);return m
    def add(a,b):
        m=new('ShaderNodeAddShader');link(n,a,0,m,0);link(n,b,0,m,1);return m
    return add(coat,add(color(lamp,(1.,.617,.343)),color(blue,(.414,.718,1.))))
def coating():
    # A replaceable scratch panel. Only this first face carries contact traces.
    m=shade('Internal antireflection coating','1C292F',.249)
    n=m.node_tree;new=n.nodes.new
    b=n.nodes['Principled BSDF']
    s=mottle_glass(n,b,.0791,.364,'window',False)
    b.inputs['Metallic'].default_value=.17
    b.inputs['Specular IOR Level'].default_value=.49
    b.inputs['IOR'].default_value=1.565
    strength=scalar(n,s,.778,.034,'Blue');strength.use_clamp=True
    path=new('ShaderNodeBsdfTransparent')
    mix=new('ShaderNodeMixShader')
    link(n,strength,0,mix,0);link(n,path,0,mix,1);link(n,b,0,mix,2)
    link(n,ghosts(n,mix,s),0,n.nodes['Material Output'],0)
    return m
def ringbody(b,inR,outR,y0,y1,m,fillet=.00129,n=272,at=(0,0,0)):
    vf=[]
    f=min(fillet,.476*(outR-inR),.478*(y1-y0))
    for r,y,a0 in [(outR-f,y0+f,-pi/2),(outR-f,y1-f,0),(inR+f,y1-f,pi/2),(inR+f,y0+f,pi)]:
        for i in range(3):
            a=a0+i*pi/4
            vf.append((r+f*cos(a),y+f*sin(a),cos(a),sin(a)))
    b.spin(at,Y,vf,m,n,True)
def rpos(t,r,y):return (r*cos(t),y,r*sin(t))
def radial(b,t,r,y):return b.local(rpos(t,r,y),ry(-t))
def fastening(b,y0,r,salt=0):
    b.cylinder((0,y0,0),(0,y0-.0017,0),1.432*r,rub,28,.00057)
    b.cylinder((0,y0-.0016,0),(0,y0-.00277,0),1.329*r,dull,28,.00039)
    b.nut((0,y0-.00274,0),F,r,gild if salt%6==2 else steel,.65*r,True,25)
    b.hoop((0,y0-.003,0),F,1.28*r,.00017,gun,24,6)
    if salt%5!=0:
        ang=salt*11.633
        outer=b.local((0,y0-.00276,0),ry(ang))
        outer.cube((.006,-.65*r,0),(.004,.00016,.0017),tracer,.00006)
        outer.cube((.0089,-.32*r,0),(.0056,.00018,.0015),tracer,.00006,rz(.897))
        outer.cube((.0137,.00274,0),(.0069,.00024,.0018),tracer,.00008)
def laminates(b):
    q=glass('Pressure grade fused silica',1.459,(.9934,.9942,.9948))
    scratch=glass('Replaceable PMMA',1.488,(.9941,.9948,.9937))
    debris=glass('Protective silica',1.458,(.9946,.9947,.9947))
    b.panel((0,-.00577,0),.572*X,.572*Z,coating())
    # Faceted edge of each disk is entirely enclosed by its seat. Planar
    # faces use exact normals, including near the aperture.
    for k,(lo,hi,m) in enumerate([(-.0055,.0025,scratch),(.017,.042,q),(.064,.089,q),(.111,.123,debris)]):
        # One flat optical face per side. No polar fan converging at the
        # chief ray. A complete six-face slab extends inside the enclosing metal.
        b.cube((0,(lo+hi)/2,0),(.594,hi-lo,.594),m)
        ringbody(b,.2981,.319,lo,hi,rub)
        ringbody(b,.273+k*.0015,.302,lo-.00317,lo,rub)
        ringbody(b,.274+k*.0015,.302,hi,hi+.0031,rubber)
        for sign,face in [(-1,lo),(1,hi)]:
            b.hoop((0,face+sign*.00169,0),Y,.274+.00153*k,.00161,blackSeal,192,8)
    for j,(low,hi) in enumerate([(.0056,.01383),(.0451,.06083),(.0921,.10783)]):
        r=.2723+j*.0016
        ringbody(b,r,.32,low,hi,barrel,.00103)
        for k in range(3):
            yy=low+.00197+(hi-low-.00394)*k*.5
            b.hoop((0,yy,0),Y,r,.000578,gild if k==1 and j==0 else gun,256,8)
    # Cabin-side casting and the flared baffle.
    ringbody(b,.3195,.423,-.064,.141,baseFlange,.004)
    ringbody(b,.2785,.33,.126,.14,barrel)
    ringbody(b,.268,.339,-.02,-.00867,barrel,.00197)
    ringbody(b,.2646,.273,-.017,-.00863,rub,.0017)
    ringbody(b,.263,.266,-.014,-.011,amberline,.00027)
    ringbody(b,.307,.322,-.061,-.02,dull,.00213)
    # Stepped, matte optical collar directly ahead of the brow.
    contour=[(.269,-.019),(.281,-.058),(.282,-.0632),(.286,-.066),(.308,-.066),
        (.309,-.058),(.309,-.023),(.306,-.019),(.271,-.019)]
    b.spin((0,0,0),Y,contour,barrel,294,True,True)
    for k in range(11):
        r=.2698+.00107*k;y=-.0225-.00353*k
        b.hoop((0,y,0),Y,r,.00098,rub if k%3 else gun,226,8)
    ringbody(b,.285,.29,-.069,-.06,gild,.0011)
    ringbody(b,.292,.325,-.071,-.064,rub,.0016)
    ringbody(b,.3045,.386,-.102,-.0635,baseFlange,.0041)
    ringbody(b,.292,.307,-.091,-.071,gun,.00237)
    ringbody(b,.2886,.294,-.082,-.0689,isolation,.0011)
    ringbody(b,.306,.36,-.106,-.102,dull,.0009)
    ringbody(b,.361,.367,-.1045,-.1016,isolation,.0008)
    ringbody(b,.368,.388,-.106,-.093,barrel,.0034)
    ringbody(b,.388,.418,-.091,-.041,bound,.004)
    for j in [(.307,-.106),(.315,-.106),(.355,-.106),(.372,-.106),(.377,-.106)]:
        b.hoop((0,j[1],0),Y,j[0],.00043,soot,278,6)
    for i in range(28):
        a=TAU*(i+.39)/28
        t=radial(b,a,.335,0)
        fastening(t,-.106,.00856,i)
        t.cube((.0222,-.1064,.025),(.0057,.00083,.00126),gun,.0003)
        if i%3==2:
            t.nut((-.0363,-.091,.024),F,.0038,rail,.0021)
        if i%2==0:
            t.cube((.047,-.109,.019),(.014,.009,.032),key,.0023)
            for s in (-1,1):t.nut((.047,-.113,s*.009+.019),F,.0029,rail,.0018)
    # Replaceable cover restraint and heater lead runs, masked off the view.
    for ring in [.289,.2904,.2918]:
        b.cable([rpos(a,ring,-.0822) for a in np.linspace(-.84,1.141,122)],.00044,amberline)
    for k in range(3):
        a=1.11+.017*k
        b.cable([rpos(a,.289+k*.0014,-.082),rpos(a,.295,-.093),rpos(a,.301,-.095),
                 rpos(a,.325,-.112),rpos(a,.367,-.114)],.00064,insul if k==0 else wire)
blackSeal=shade('Window caulking','1C1C19',.531,.02,.31)

def covering(b):
    # Insulation. Loft, compressed edges, puckering and thread are model space.
    rng=np.random.default_rng(752)
    ringbody(b,.415,1.693,-.019,.072,sides)
    ringbody(b,.409,.436,-.097,-.013,capture,.008)
    for k in range(16):
        a0=k*TAU/16+.0031;a1=(k+1)*TAU/16-.0031
        twist=rng.random()*TAU
        def loft(x,y,d=0.):
            a=a0+(a1-a0)*x;r=.423+y*.646
            dome=max(0.,sin(x*pi)*sin(y*pi))**.37
            hh=(.038+.009*sin(twist+y*12))*dome
            hh+=.009*math.exp(-.5*((y-.084)/.061)**2)
            hh+=dome*.0034*sin(37*x+twist+6.4*sin(6*y))*sin(y*29+2.1*sin(x*23))
            hh+=.0021*math.exp(-y*18)*sin(x*81+twist)
            return rpos(a,r,-.061-hh-d)
        a=np.linspace(.0,1.,42);q=np.linspace(.0,1.,51)
        b.grid(np.array([[loft(x,y)for x in a] for y in q]),wrap,True)
        for x in (.014,.985):
            b.cable([loft(x,y,.0018)for y in q],.00317,knot)
            b.cable([loft(x+.019 if x<.5 else x-.019,y,.00043)for y in q],.00064,floss,res=1)
        b.cable([loft(x,.024,.00115)for x in a],.0032,floss)
        for j in range(2):
            # Hook-and-loop service closures sit against the quilt.
            p=float(rng.uniform(.38,.64));y=.175+.331*j
            t=b.local(loft(p,y,.0014),ry(-(a0+(a1-a0)*p)))
            t.cube((0,0,0),(.035,.01,.057),knot,.0047,n=2)
            t.cylinder((0,-.002,0),(0,-.0084,0),.0092,gun,21,.0021)
            t.nut((0,-.0084,0),F,.004,rail)
    ringbody(b,.424,.463,-.094,-.036,wrap,.0102)
    for r in [.43,.449,.454]:b.hoop((0,-.094,0),Y,r,.00147,floss,232,6)
    for k in range(24):
        t=radial(b,TAU*k/24,.402,-.091)
        t.cylinder((0,.001,0),(0,-.003,0),.011,gun,27,.00067)
        t.nut((0,-.003,0),F,.0073,dull,.00368)
    # Flat rail tangs, insulated standoffs, and a protected hand grip on both sides.
    for s in (-1,1):
        target=s*.471
        for k in (-1,1):
            a=k*.294 if s==1 else pi-k*.294
            t=radial(b,a,.404,0)
            t.cube((0,-.106,0),(.053,.032,.063),bound,.0064,n=2)
            for x in (-1,1):t.nut((0,-.122,x*.023),F,.005,steel)
            t.cube((.011,-.148,0),(.032,.067,.036),baseFlange,.0061,rz(.243),2)
            t.cylinder((.02,-.169,0),(.109,-.169,0),.0148,dull,22,.0013)
            t.cylinder((.042,-.169,0),(.056,-.169,0),.0186,rub,22,.0013)
            b.cylinder((target,-.169,.143*k),(s*.491,-.169,.149*k),.0184,bound,24,.0026)
        b.cylinder((target,-.169,-.14),(target,-.169,.14),.0167,dull,36,.0014)
        b.cylinder((target,-.169,-.109),(target,-.169,.109),.0189,capture,40,.004)
        for j in range(19):b.hoop((target,-.169,-.099+.011*j),Z,.0189,.00047,rub,36,6)
        for k in (-1,1):
            b.hoop((target,-.169,k*.121),Z,.0167,.00154,tracer,36,7)
            b.hoop((target,-.169,k*.13),Z,.0167,.00072,steel,36,7)
    # Two cable runs are anchored in clamps, away from crew handholds.
    for s in (-1,1):
        for i in range(3):
            xs=(.642+.023*i)*s
            p=bezier4((xs+s*.095,-.15,-.584),(xs-.123*s,-.154,-.263),
                        (xs+.204*s,-.122,.047),(xs-.13*s,-.169,.571),65)
            b.cable(p,.00981,[wire,sil,heater][i])
            for j in [8,24,41,56]:
                u=p[j];w=normal(np.asarray(p[j+1]-p[j-1]))
                b.cylinder(u-.013*w,u+.013*w,.0123,gun,18,.00123)
                for l in (-1,1):b.hoop(u+l*.0072*w,w,.0131,.00074,steel,18,7)
                b.cylinder((u[0],-.029,u[2]),u,.0062,steel,16)
        b.cube((s*.778,-.052,.0),(.094,.116,1.261),bound,.015)
        b.cube((s*.778,-.121,.0),(.078,.019,1.259),rub,.0027)
        for k in range(-5,6):
            b.cube((s*.778,-.135,k*.097),(.064,.022,.088),gray,.0037)
            for j in (-1,1):b.nut((s*.778,-.146,k*.097+j*.033),F,.0046,rail)
def controls(b):
    # A blind cassette above the aperture, in the latched open position.
    h=b.local((0,-.107,.411))
    h.cube((0,0,0),(.769,.083,.101),bound,.017,n=3)
    h.cube((0,-.037,.015),(.664,.019,.046),gray,.005)
    h.cube((0,-.039,-.027),(.698,.027,.028),rub,.004)
    h.cylinder((-.331,-.051,-.029),(.331,-.051,-.029),.0116,dull,26,.00241)
    for s in (-1,1):
        h.cube((s*.346,-.032,.001),(.064,.045,.081),barrel,.0094,n=2)
        h.cube((s*.336,-.054,-.02),(.041,.016,.025),gun,.004)
        h.nut((s*.341,-.059,.026),F,.0083,steel)
        h.cube((s*.196,-.012,-.041),(.043,.051,.101),bound,.01,rx(.061),2)
        h.nut((s*.196,-.051,-.06),F,.0048,steel)
    plate.grave.ink_on(h,'VISOR   /   STOW',(0,-.0468,.01),.192,.024)
    # Three retained pressure-check covers. Different paint and machining.
    for i,a in enumerate((.78,-.762,pi-.738)):
        t=radial(b,a,.371,-.107)
        t.cube((.0,0,.0),(.073,.027,.082),barrel,.0048,n=2)
        t.cube((0,-.014,0),(.055,.014,.068),baseFlange,.0042)
        for u in (-1,1):
            for v in (-1,1):t.nut((u*.019,-.021,v*.026),F,.0034,rail)
        t.cylinder((0,-.02,0),(0,-.034,0),.0187,gild,10,.0011)
        t.cylinder((0,-.034,0),(0,-.054,0),.0162,blue if i else gun,32,.00131)
        for j in range(24):
            alpha=TAU*j/24
            t.cylinder(rpos(alpha,.016,-.036),rpos(alpha,.016,-.051),.00073,gild,7)
        t.cylinder((0,-.053,0),(0,-.055,0),.012,dull,28,.00072)
        t.hoop((0,-.036,.0),Y,.0171,.00108,gild,26)
        t.cable(bezier4((0,-.035,.016),(-.063,-.057,.053),(.009,-.026,.099),(.02,-.024,.024)),.00078,wire)
    k=b.local((-.021,-.104,-.384))
    k.cube((.0,.0,-.003),(.316,.032,.063),barrel,.0048)
    k.cube((.0,-.021,-.005),(.245,.014,.058),rail,.0039)
    k.cube((.0,-.027,.0),(.171,.012,.048),soot,.0068)
    for s in (-1,1):
        k.cube((s*.064,-.051,0),(.024,.061,.031),gun,.008,n=3)
        k.cylinder((s*.064,-.072,.0),(s*.064,-.094,.0),.0121,handle,22,.002)
        k.nut((s*.142,-.017,.001),F,.0063,gild)
    k.cylinder((-.082,-.094,0),(.082,-.094,0),.0118,handle,32,.004)
    k.cylinder((-.051,-.094,0),(.051,-.094,0),.012,rub,28,.001)
    plate.warn.ink_on(k,'PULL',(.0,-.0334,.0),.076,.02)
    # The pressure-bay telltales and heat selector are reachable via the near rail.
    k=b.local((.553,-.148,-.223),ry(.23))
    k.cube((0,.016,.0),(.121,.096,.252),bound,.012,n=2)
    k.cube((0,-.032,.0),(.109,.014,.235),barrel,.0027)
    k.cube((0,-.04,.0),(.092,.003,.222),gun,.0011)
    for x in [-1,1]:
        for z in [-1,1]:k.nut((x*.047,-.039,z*.11),F,.0039,dull)
    plate.grave.ink_on(k,'PORT   02',(0,-.042,.082),.076,.018)
    for j in range(3):
        x=-.027+.027*j
        k.cylinder((x,-.042,.051),(x,-.052,.051),.0098,soot,24,.0011)
        k.cylinder((x,-.052,.051),(x,-.054,.051),.0062,[sage,standby,vitreous][j],24,.0009)
        k.cube((x,-.042,.031),(.0147,.004,.0018),paperwhite)
    plate.grave.ink_on(k,'PANE HEAT',(0,-.042,.013),.078,.016)
    k.cylinder((0,-.042,-.048),(0,-.048,-.048),.039,dull,36,.00091)
    k.cylinder((0,-.048,-.048),(0,-.069,-.048),.029,gun,32,.0022)
    k.cube((0,-.068,-.048),(.016,.024,.058),rub,.004,ry(.453),2)
    k.cube((.009,-.081,-.029),(.00245,.002,.01),ivory,.00047,ry(.453))
    for j in range(-4,5):
        a=.32*j
        k.cube((.034*sin(a),-.04871,-.048+.034*cos(a)),(.0012,.0015,.0042),soot,.00023,ry(a))
    k.cable(bezier4((0,.024,-.119),(0,-.002,-.169),(.053,.039,-.14),(.162,.022,-.222)),.0072,sil)
    t=b.local((-.543,-.149,.004),ry(.031))
    t.cube((0,.011,0),(.072,.061,.41),bound,.0087,n=2)
    t.cube((0,-.021,0),(.066,.017,.282),rub,.005)
    t.cube((0,-.028,0),(.043,.008,.267),gray,.003)
    for r in range(31):
        t.cube((0,-.034,-.117+.0078*r),(.041,.0091,.00243),barrel,.00074,rx(.143))
    for z in (-.169,.169):t.nut((0,-.02,z),F,.0063,steel)
    b.cube((-.471,-.116,.231),(.175,.028,.052),soot,.004,ry(.112))
    t=b.local((-.471,-.131,.231),ry(.112))
    plate.id.ink_on(t,'AW 07  /  P2',(0,-.00025,0),.131,.029)
    for x in (-.078,.078):t.nut((x,0,0),F,.0039,steel)

def reflection(b):
    # Back wall. Seen in the window coating and the metalwork.
    b.cube((0,-1.818,.17),(2.85,.068,2.61),mask,.023)
    for r in [-1,1]:
        q=b.local((.557*r,-1.624,.106),ry(.041*r))
        q.cube((0,0,0),(.569,.168,.74),front,.016)
        for k in range(3):
            q.cube((0,.079,.222*k-.222),(.488,.063,.174),soot,.006)
            q.cube((0,.109,.222*k-.222),(.412,.02,.141),canvas,.0045)
            for j in range(10):
                q.cube((.038*j-.17,.122,.222*k-.253),(.014,.008,.009),
                       [unlit,amberkey,unlit,unlit,sage,unlit,unlit,telemetry,hole,stoplamp][(3*k+j)%10],.0021)
        for k in [-1,1]:
            q.cube((.246*k,.071,.132),(.024,.037,.758),gun,.004)
            q.cube((.254*k,.089,.132),(.008,.009,.631),dimmerLamp if r<0 else telemetry,.001)
    b.cube((.116,-1.497,.382),(.611,.063,.044),key,.0044,ry(-.253))
    b.cube((.116,-1.455,.382),(.583,.024,.016),dimmerLamp,.0022,ry(-.253))
    b.cube((-.835,-.343,.182),(.041,.071,.361),rub,.004)
    b.cube((-.806,-.342,.194),(.014,.043,.266),telemetry,.003)
    b.cube((.787,-.327,.265),(.044,.028,.479),bound,.006)
    b.cube((.761,-.326,.265),(.012,.016,.417),lampW,.0021)
    screenlamp((.742,-.311,.271),(.29,-.079,-.044),(1.,.603,.299),8.813,.043,.386)
    area('Cold light from reader',(-.759,-.291,.137),(-.276,-.091,-.079),4.335,(.398,.658,1.),.077,.418)
    area('Ceiling light',(.013,-.161,.631),(0.,-.056,.0),3.016,(.707,.863,1.),.56,.072)
    area('Blue bounce',(-.153,-.631,-.349),(-.003,-.065,.087),1.741,(.237,.407,.779),.49,.206)
    area('Ambient bulkhead',(.239,-.837,.171),(.116,-.084,.07),1.313,(1.,.817,.642),.584,.286)
    screenlamp((0,-.031,.0),(0,-.81,0),(.37,.559,.949),1.407,.385,.392)
dimmerLamp=shade('Accent light','E3C298',.26,0,emit=3.76)
def pos(i,cam):
    t=(i+.5)/144.
    q=.54*rng(t)+.46*t
    src=(.035-.067*q,-.641-.221*q,.012-.023*q)
    target=(.018-.041*q,-.013,.007-.013*q)
    lens=27.046-3.24*q
    # A slow rack back from Earth's lit cloud tops onto the latch and brow.
    # Stop down for the two planes. Optical infinity is represented by 90 m.
    invf=(1-rng((q-.04)/.89))*.06937+rng((q-.04)/.89)*.773
    focus=np.array(src)+np.array([0.,1./invf,0.])
    camview(cam,src,target,lens,10.71+q*3.86,focus,5.24-3.91*q)
def build():
    sc.view_settings.exposure=-.457
    sc.cycles.transmission_bounces=11;sc.cycles.max_bounces=13
    sc.cycles.glossy_bounces=2;sc.cycles.diffuse_bounces=1
    sc.cycles.min_light_bounces=11
    background()
    b=Parts('Forward observation')
    laminates(b);covering(b);controls(b);reflection(b);plate.finish();b.finish()
    return b
if __name__=='__main__':
    assert args.shot=='window'
    b=build()
    run(144,pos,shutter=154,notes=dict(pane_mm=[8.,25.,25.,12.],clear_mm=526.,hardware=sum(b.counters.values()),
        outboard='generated rays / four refractive slabs',environment='departure.py'))
