"""AresW 07 launch suit. Continuous wrist-to-yoke cutting surface, in metres.

The tangent at the top of each dropped sleeve continues around a quarter
toroidal shoulder. Gussets, the service pocket, bartacks and recovery webbing
live in this material space as well. An empty garment has little hoop tension.
"""
from filmset import *
import math
from functools import lru_cache
from math import sin,cos,pi,exp
D=pi*2
def V(a,b,c):return Vector((a,b,c))
def ease(t):
    x=max(0.,min(1.,t))
    return x*x*(3.-2.*x)
def bell(a):
    return 0. if abs(a)>3.7 else exp(-a*a)
def valley(a):
    # gathered fabric has a deep valley and a shallow return on the longer lip
    return .624*bell((a-.974)*.772)-bell(a*1.326)+.233*bell((a+1.492)*.988)

def make_sleeve(s,cloth,faded,stitch,harness,selvedge,multiple,running,muted,anod,cab):
    # Location, azimuth, angular falloff, slope, width, depth. The creases
    # radiate from a few points of constraint, breaking up on the free bias.
    falls=[
        (.112,.18,1.83,-.042,.014,.0059),(.138,-.18,1.13,.053,.009,.0053),
        (.244,2.84,1.91,.076,.022,.0066),(.312,.12,.89,-.047,.017,.0058),
        (.348,-.63,1.23,.046,.022,.0096),(.391,-.12,1.66,-.021,.014,.0074),
        (.434,.64,.76,-.046,.018,.0057),(.435,2.6,1.64,.039,.016,.0051),
        (.485,-.21,.98,.061,.014,.0068),(.559,-1.29,1.07,-.065,.041,.0068),
        (.618,.44,.86,-.102,.034,.0054),(.64,-.19,.63,.111,.019,.0077),
        (.705,-.42,.667,-.087,.02,.0063),(.808,.27,.91,.047,.021,.0032),
        (.773,2.59,1.17,.092,.031,.0047),(.862,.035,.83,-.047,.046,.0037),
        (.822,.11,.599,-.124,.012,.00288),(.794,.13,.551,-.104,.019,.00349),
        (.687,.02,.853,.093,.025,.00455),(.637,-.317,.688,.01,.012,.00323),
        (.863,1.007,.529,.122,.037,.00687),(.931,1.219,.622,-.055,.019,.00315)]
    falls=[(t+.014*s*cos(j*5.327),cos(a),sin(a),1./(w*w),d,h,m)for j,(t,a,w,d,h,m)in enumerate(falls)]
    # Pitch arc. Local axes are side / anterior / up in the changing bay.
    @lru_cache(maxsize=4096)
    def frame(t):
        h=.11
        rho=pi*.5*max(0.,(t-.687)/.313)
        a=cos(rho)
        b=sin(rho)
        cx=.2894+.0126*bell((t-.423)/.208)-.0031*bell((t-.062)/.11)+.0102*ease((t-.741)/.206)+.0033*s*(1.-ease(t/.69))-h*(1-a)
        cy=.009-.0811*(1.-ease((t+.09)/.684))-.0036*bell((t-.441)/.171)+s*.00541+.0104*ease((t-.766)/.198)
        z=-.487+.5829*min(t,.687)+h*b+.0058*s*(1-ease(t/.682))
        rw=.0614+.008*ease((t-.063)/.221)+.014*ease((t-.446)/.212)-.0037*bell((t-.413)/.069)-.003*ease((t-.841)/.193)
        rd=.0635+.017*ease((t-.084)/.369)+.0121*ease((t-.433)/.317)-.0061*ease((t-.811)/.167)
        return cx,cy,z,rw,rd,a,b
    @lru_cache(maxsize=16384)
    def polar(x):
        a=D*x
        return a,sin(a),cos(a),sin(3*a),cos(3*a)
    def form(u,t,d=0.):
        x,y,z,rw,rd,nx,nz=frame(t)
        a,sa,ca,sc,cc=polar(u)
        m=t+.008*sin(2*a+4*t+1.12*s)
        k=.00161*sin(5.*a-6.*t+1.068*cc)+.00111*cos(7*a+12*t+sin(a+13*t))
        k+=.00143*cc+.00121*sin(9*a+2.2*sin(14*t+sc))+.00066*sin(13*a-8*t+3.11*cos(21*t+a))
        for t0,c0,s0,q,skew,w,r in falls:
            if abs(m-t0)>.118+abs(skew):continue
            dp=ca*c0+sa*s0
            if (1-dp)*q>2.16:continue
            da=sa*c0-ca*s0
            dt=(m-t0+da*(skew+.014*sc)+.0151*(1-dp))/w
            if abs(dt)>4.68:continue
            k+=r*valley(dt)*exp(-2.776*(1-dp)*q)
        # Draw lines pull up into the captured head, elbows and bound cuff.
        k+=.00183*valley((sa-.363+.626*(m-.4))/.113)*bell((m-.69)/.203)
        k+=.00102*sin(26*a+7*m+2.74*sin(a*3+m*9))*bell((m-.16)/.141)
        k+=.000291*cos(42*a+107*m+2*sin(a*6+m*17))+.000316*sin(219*m+7*a+3.04*cc)
        k*=ease((t-.03)/.107)*(1.-.573*ease((t-.814)/.178))
        k-=.00271*bell((t-.067)/.011)+.00237*bell((t-.797+.021*sa)/.0097)
        # Slightly flattened under-arm, with an open valley under the harness.
        dx=(rw+k+d)*sa
        dx*=1.-.142*ease((-sa-.46)/.514)*ease((t-.489)/.183)
        # The inner edge of the crown is let into the body. A smooth dart
        # tapers it into the back yoke, below the draw-in of the neck seal.
        dart=ease((t-.91)/.093)*ease((sa+.07)/.96)
        # A bias-cut rear tongue returns into the back panel, so that
        # even the rear edge of the crown falls inside the torso envelope.
        hem=ease((t-.934)/.065)*ease((.62-ca)/1.13)
        return V(s*(x+nx*dx-.033*dart-.046*hem),y-(rd+k+d)*ca-.0128*hem,z+nz*dx-.0041*dart-.0022*hem)
    def face(name,fn,m,nu,nv,th=0,flip=None):
        a=surface(name,fn,m,nu,nv,s<0 if flip==None else flip)
        if th:
            mod=a.modifiers.new('Fold under','SOLIDIFY')
            mod.thickness=th;mod.offset=-1;mod.use_even_offset=False
        return a
    face('Sleeve pressure cover',form,cloth,212,355)
    # Shoulder gusset cut to a swept seam. A recessed row of double needles
    # catches the turned edge, it never runs across a free handhold.
    def head(u,v,d=0.):
        t0=.797-.021*sin(D*u)
        return form(u,t0+(.99-t0)*v,.00149+.000352*sin(pi*v)+d)
    face('Shaped shoulder reinforcement',head,faded,186,67,.0012)
    for v in [.012,.883]:
        cord('Set-in seam',[head(q,v,.000066) for q in np.linspace(0.,1.,361)],.00104,stitch)
        seat_seam(multiple,'Two needle top stitch',lambda u,d:head(u,v+.028,d),thread,179,.000236)
    for u0 in (-.105,.224):
        def seam(t,off=0.,d=0.):
            u=u0+.011*sin(t*4.6+.7*s)-.022*bell((t-.386)/.264)+off
            return form(u,.065+.701*t,.000537+d)
        face('Lap seam tape',lambda u,t:seam(t,(u-.5)*.019,.000147),faded,11,227,.00056)
        cord('Turned seam',[seam(a,.00973,.00042) for a in np.linspace(0.,1.,304)],.000827,stitch)
        for u in (-.006,.004):
            running('Felled line',lambda t:seam(t,u,.000483),stitch,135,.000356)
    # Shallow creased webbing grab loop and sewn-on end anchors. Each thread
    # follows the actual handle crown. The loop continues over the sleeve head.
    def grab(u,v,d=0.):
        w=ease(v/.312)*ease((1-v)/.249)
        # A woven extraction loop, roughly 44 mm wide when laid flat. Its
        # loose span kinks and rolls under gravity; the two box-X ends stay flat.
        a=.037+.426*v+.0061*sin(2*pi*u)*sin(pi*v)
        t=.83+.122*u+.006*sin(pi*v)+.008*sin(2*pi*v+.66*s)*w
        f=.00425+.000362*sin(2*pi*u)
        f+=w*(.0107+.0033*cos(pi*3.4*v+.681*s)+.0027*sin(12*v-2.9*u))
        f+=w*(.00162*sin(18*v+s+5*u)+.000994*sin(32*v+2.8*u-.43*s))
        f-=.00068*bell((v-.096)/.014)+.00068*bell((v-.904)/.014)
        f+=.00087*(bell((u-.037)/.031)+bell((u-.963)/.031))
        return form(a,t,f+d+.00137*sin(pi*u)+.00052*cos(pi*4*v))
    face('Extraction handhold',grab,harness,72,211,.00244,s>0)
    for u in (.023,.976):
        cord('Bound webbing edge',[grab(u,v,.00005) for v in np.linspace(0,1,161)],.000715,selvedge)
    for pos in (.041,.91):
        face('Woven safety tracer',lambda u,v:grab(pos+.042*u,v,.000353),selvedge,5,143,0,s>0)
        seat_seam(multiple,'Tracer thread',lambda v,d:grab(pos+.023,v,.000336+d),thread,81,.000196)
    # A few raised guard picks protect a recessed box stitch. The main
    # weave follows the pattern UV, so the sleeping ends do not z-fight it.
    for u in (.090,.101,.891,.903):
        cord('Reinforcing cord',[grab(u,v,.000108) for v in np.linspace(0.,1.,264)],.000178,harness)
    # Fraying is confined to the two working edges of the carry-loop.
    # Short staple ends point down the cut, with an occasional broken strand.
    pile=[]; sr=np.random.default_rng(4726+s)
    for u in (.012,.993):
        for j in range(152):
            y=sr.uniform(.012,.975);q=sr.uniform(.001,.0061)
            rise=sr.uniform(.00043,.00109);du=sr.uniform(.006,.018)*(-1 if u<.1 else 1)
            pile.append([grab(u,y,.00017),grab(u+.392*du,y+.446*q,rise*.84),
                grab(u+du,y+.917*q,rise),grab(u+.912*du,y+q,.618*rise)])
    multiple('Worn webbing selvage',pile,.000052,selvedge)
    for j in range(2):
        for u in (.122,.871):
            seat_seam(multiple,'Reinforced ends',lambda t,d:grab(u,j+(1-2*j)*(.019+t*.076),d+.000036),thread,7,.000236)
        for t in (.019,.095):
            seat_seam(multiple,'Webbing bar',lambda u,d:grab(.122+.749*u,j+(1-2*j)*t,d),thread,15,.000227)
        for dir in (0,1):
            seat_seam(multiple,'Webbing cross',lambda u,d:grab(.122+.749*u,j+(1-2*j)*(.019+.076*(u if dir else 1-u)),d+.000042*dir),thread,17,.000219,dir)
    # Sleeve service pocket: bound zipper, formed bellows, line pull and two
    # reinforced pencil tunnels. Limited to the unpressurised outer layer.
    def pocket(u,v,d=0.):
        a=-.049+.204*u+.011*v+.0026*sin(pi*v)
        t=.479+.208*v+.009*u
        k=ease((1.-abs(2*u-1))/.265)*ease((1.-abs(2*v-1))/.25)
        lift=.0027+k*(.00465+.00236*cos(pi*(u+.183))+(.0041 if s==1 else .00111)*bell((u-.64)/.213))
        return form(a,t,lift+d)
    face('Sleeve stowage bellows',pocket,faded if s>0 else cloth,72,94,.00195)
    for k in (0.,1.):
        cord('Pocket facing',[pocket(k,v,.000148) for v in np.linspace(0.,1.,172)],.000981,stitch)
        cord('Pocket facing',[pocket(u,k,.000148) for u in np.linspace(0.,1.,143)],.001043,stitch)
        seat_seam(multiple,'Pocket stitch',lambda u,d:pocket(u,.031+.938*k,d),stitch,42,.000248)
        seat_seam(multiple,'Pocket stitch',lambda v,d:pocket(.035+.93*k,v,d),stitch,52,.000248)
    face('Utility pocket tape',lambda u,v:pocket(.108+u*.135,.053+.886*v,.001391),night,16,85,.00079)
    for k in (0.,1.):
        cord('Pocket zip',[pocket(.105+.145*k,.056+.88*v,.00162)for v in np.linspace(0,1,147)],.000953,harness)
        multiple('Zip chain',[[pocket(.142+.069*k,.072+.851*(j+.46*k)/42,.00194),pocket(.177,.072+.851*(j+.46*k)/42,.00249)]for j in range(42)],.000837,muted)
    p=pocket(.18,.872,.00436)
    q=pocket(.17,.744,.01129)
    block('Zip top stop',p,(.0094,.00567,.0131),cab,.00173,(.08,.044*s,.041))
    for j in (-1,1):
        tube('Zip runner',p+X*j*.00243+.0023*F,q+X*j*.00347,.00089,anod,14)
    tube('Bottom bar',q-X*.004,q+X*.004,.00139,anod,22)
    cord('Flash resistant pull',bezier4(q-X*.00261,q-.057*Z+.012*F,q-.05*Z-.013*X+.0041*F,q+X*.00223,38),.00116,harness)
    # Retroreflective tab and pen channels, a field repair on one side only.
    if s<0:
        face('Tool flap',lambda u,v:pocket(.321+.591*u,.642+.304*v,.0026+.00213*(1-v)),harness,31,23,.0014)
        for u in (.398,.628):
            face('Tool pouch',lambda a,v:pocket(u+.21*a,.092+.556*v,.00182+.00519*sin(pi*a)),cloth,22,44,.001)
            running('Tool pocket stitch',lambda v:pocket(u,.092+.556*v,.00203),stitch,26,.000317)
        face('Woven silver marker',lambda u,v:pocket(.355+.515*u,.727+.08*v,.00522),retro,33,9,.000722)
    else:
        face('Sleeve loop field',lambda u,v:pocket(.324+.591*u,.444+.447*v,.00194),night,54,47,.00113)
        for y in (.49,.821):
            seat_seam(multiple,'Hook border',lambda u,d:pocket(.366+.498*u,y,.00194+d),thread,26,.000262)
        for x in range(3):
            face('Suit ID marker',lambda u,v:pocket(.42+.148*x+.082*u,.544+.227*v,.002879),[canvas,retro,canvas][x],11,17,.00055)
    def band(u,v,d=0.):
        # The woven band terminates either side of the inset under-arm gusset.
        u=-.1074+.7148*u
        t=.7036+.0431*v+.009*sin(D*u)
        return form(u,t,.00188+.000779*sin(pi*v)+d)
    face('Crew identification band',band,harness,214,22,.00144)
    for v in (.092,.923):
        seat_seam(multiple,'Band stitch',lambda u,d:band(u,v,d),selvedge,176,.000246)
    face('Fire resistant light return piping',lambda u,v:band(u,.676+.151*v,.000647),retro,208,6,.00041)
    # Cuff self-support, compression ring and captive wrist connectors.
    for t0,t1,rad,mat in [(.01,.063,.0021,faded),(.021,.052,.0031,harness)]:
        face('Cuff backing',lambda u,v:form(u,t0+(t1-t0)*v,rad),mat,114,18,.00161)
    cx,y,z,*_=frame(.01);base=V(s*cx,y,z)
    for a,b,r,m in [(-.062,.002,.0546,night),(-.037,-.005,.0645,muted),(-.024,.004,.065,cab),(-.021,-.018,.0653,night),(-.008,-.003,.0661,anod)]:
        annular('Wrist lock',[(.049,a),(r-.002,a),(r,a+.001),(r,b-.001),(r-.001,b),(.049,b),(.049,a)],m,92,base)
    for j in range(10):
        d=V(cos(D*j/10.),sin(D*j/10.),0)
        socket(base+d*.06526-Z*.0133,d,.0021,.00059,muted)

def seat_seam(multiple,name,fn,m,n,r,phase=.24):
    """Lockstitch with a pair of buried ends. fn returns the true cut at
    a given offset normal to the patterned surface. All lengths in metres."""
    rows=[]
    for i in range(n):
        u=(.19+.041*sin(i*4.36+phase))
        span=.843+.026*sin(i*6.03+phase)
        h=r*(.69+.059*cos(i*5.32+phase))
        row=[]
        for a in (0.,.089,.221,.493,.75,.918,1.):
            d=h-(1.67*r)*(1.-ease(min(a,1.-a)/.216))
            row.append(fn((i+.5+(a-.5)*span-.043+u*.227)/n,d))
        rows.append(row)
    multiple(name,rows,r,m)

@lru_cache(maxsize=2)
def yarn_map(tape):
    """Periodic plain web or two-over-one twill. The calculated crossings
    modulate diffuse response and the normal, independently of the larger
    scanned slubs. Wavelengths live in the original cutting pattern."""
    N=1008
    a=np.arange(N,dtype=np.float32)/N
    x=a[None,:];y=a[:,None]
    # Thin irregularities follow the grain. Tile wavelengths divide N.
    xi=x*(96 if tape else 108)+.064*np.sin(D*(x*9+y*6))+.018*np.cos(D*(17*y+29*x))
    yi=y*(144 if tape else 108)+.042*np.sin(D*(y*7-x*6))+.027*np.cos(D*(29*x+19*y))
    u=np.floor(xi);v=np.floor(yi)
    threads=np.maximum(0.,np.cos(pi*(xi-u-.5)))**.643
    picks=np.maximum(0.,np.cos(pi*(yi-v-.5)))**.687
    w=np.random.default_rng(9634)
    upper=(np.mod(v-u,2)==0) if tape else (np.mod(v-u,3)!=0)
    h=np.where(upper,threads+.225*picks,picks+.225*threads)
    h*=.918+.082*np.cos(D*(.5*xi+2.*yi)) if tape else .956+.044*np.cos(D*(3*xi-yi))
    sheen=np.where(upper,1.,.76)*h
    if tape:
        sheen+=.091*np.cos(D*xi*.3333333333333333)+.049*np.cos(D*yi*.1666666666666667)
    slub=.075*w.normal(size=144)[u.astype('i')%144]+.042*w.normal(size=144)[v.astype('i')%144]
    z=np.clip(.117+.785*sheen+slub+.075*w.normal(size=(N,N)),.02,1.).astype('f')
    out=bpy.data.images.new('Webbing filament' if tape else 'Aramid twill',N,N,alpha=False)
    out.colorspace_settings.name='Non-Color'
    out.pixels.foreach_set(np.stack((z,z,z,np.ones_like(z)),axis=-1).ravel())
    out.update()
    return out

def dress(orange,gusset,web):
    # All panels are rectangular cutting grids prior to sewing. Measure the
    # two median arc lengths to retain warp direction across bends and around
    # the arm. A 0.54 mm yarn is visible at the opening macro focus distance.
    textile={}
    for ob in list(bpy.data.objects):
        if ob.type!='MESH' or not ob.data.materials: continue
        m=ob.data.materials[0]
        if m not in (orange,gusset,web):continue
        g=ob.data
        if 'Cut' not in g.uv_layers:continue
        uv=g.uv_layers['Cut']
        idx=np.empty(len(g.loops),'i');g.loops.foreach_get('vertex_index',idx)
        # The second edge of the first quad is the step between rolls.
        n=abs(int(idx[2]-idx[1]))
        if n<2 or len(g.vertices)%n: continue
        xy=np.empty(len(g.vertices)*3,'f');g.vertices.foreach_get('co',xy)
        xyz=xy.reshape(-1,n,3)
        def measure(k):
            a=np.linalg.norm(np.diff(xyz,axis=k),axis=-1).sum(axis=k)
            return float(np.median(a))
        tape=m==web
        dims=np.array([measure(1),measure(0)],dtype='f')
        pitch=.0648 if tape else .05832
        # Preserve initial decal UV. The weft follows the narrow dimension
        # for both the sleeve loop and the long seat restraints.
        a=np.empty(len(idx)*2,'f');uv.data.foreach_get('uv',a)
        b=(a.reshape(-1,2)*dims)/pitch
        if tape and dims[0]>dims[1]:b=b[:,::-1]
        cells=g.uv_layers.new(name='Yardage',do_init=False)
        cells.data.foreach_set('uv',np.ascontiguousarray(b).ravel())
        g.uv_layers.active=uv
        if m not in textile:
            mat=m.copy();nt=mat.node_tree;new=nt.nodes.new
            bs=nt.nodes.get('Principled BSDF')
            bs.inputs['Sheen Roughness'].default_value=.737
            bs.inputs['Sheen Weight'].default_value=.238 if tape else .284
            read=new('ShaderNodeUVMap');read.uv_map='Yardage'
            tex=new('ShaderNodeTexImage');tex.image=yarn_map(tape);tex.interpolation='Linear'
            link(nt,read,0,tex,0)
            diff=bs.inputs['Base Color'].links[0].from_socket
            base=bs.inputs['Normal'].links[0].from_socket
            curve=new('ShaderNodeMath');curve.operation='MULTIPLY_ADD'
            curve.inputs[1].default_value=.697 if tape else .627
            curve.inputs[2].default_value=.668 if tape else .704
            link(nt,tex,0,curve,0)
            result=new('ShaderNodeMixRGB');result.blend_type='MULTIPLY'
            result.inputs[0].default_value=1.
            nt.links.new(diff,result.inputs[1]);link(nt,curve,0,result,2)
            link(nt,result,0,bs,'Base Color')
            relief=new('ShaderNodeBump')
            relief.inputs['Strength'].default_value=.636
            relief.inputs['Distance'].default_value=.000142 if tape else .000115
            nt.links.new(base,relief.inputs['Normal']);link(nt,tex,0,relief,'Height')
            link(nt,relief,'Normal',bs,'Normal')
            textile[m]=mat
        g.materials[0]=textile[m]
