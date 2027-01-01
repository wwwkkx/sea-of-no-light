"""The Far Shore / native-rate final mix.
The user-supplied recording plays once, without stretching or reconstruction.
The only other sources are commissioned fictional English dialogue, sound effects
and a rendered launch pressure field. No film soundtrack or borrowed dialogue.
"""
from __future__ import annotations
import os,sys,math,json,hashlib,subprocess as sp
from pathlib import Path
import soundfile as sf
import numpy as np
from scipy import signal as dsp
from scipy.ndimage import uniform_filter1d,maximum_filter1d
from instruments import BEATS,PERIOD,P
sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
from printfilm import PRESSURE_KEY,ORIGINAL
from take import sha
SR=48000
FRAMES=6885
CLEAN=6165
END=CLEAN*2000
rng=np.random.default_rng(11723)
def samples(s):return int(round(s*SR))
def clock(s):return np.arange(samples(s))/SR
def power(x):return 10**(x/20)
def db(x):return 20*np.log10(np.maximum(1e-9,x))
def rms(x):return np.sqrt(np.mean(np.square(x)))
def edge(x,a=.012,b=.045):
    y=x.copy()
    for sign,dt in [(1,a),(-1,b)]:
        n=min(len(y)//2,samples(dt))
        if n>0:y[::sign][:n]*=np.sin(np.linspace(0,np.pi/2,n))**2
    return y
def strip(x,lo=60,hi=12000,order=3):
    sos=dsp.butter(order,[lo,hi],'band',fs=SR,output='sos')
    return dsp.sosfilt(sos,x,axis=0).astype('f')
def spectral(x,lo,hi,dB):
    y=strip(x,lo,hi)
    return y*(power(dB)/max(rms(y),1.e-6))
def noise(t,lo,hi,level):return spectral(rng.standard_normal(samples(t)).astype('f'),lo,hi,level)
def rail(length,knots):return np.interp(np.arange(length)/SR,*np.array(knots).T).astype('f')
def limiter(x,ceil=-1.77):
    # Linked, look-ahead peak containment. No upward normalisation of the quiet tail.
    peak=np.max(np.abs(x),axis=1)
    m=maximum_filter1d(peak,samples(.053))
    gain=uniform_filter1d(np.minimum(1.,power(ceil)/np.maximum(m,.001)),samples(.016))
    return x*gain[:,None],float(db(gain.min()))
def room(x,amt,decay=.53):
    h=clock(decay)
    k=strip(rng.standard_normal(h.size),140,6400)
    k*=np.exp(-h*6.2/decay)*np.clip((h-.019)/.013,0,1)
    k/=np.sqrt(np.sum(k*k))
    for t,g in [(.009,.462),(.016,.372),(.023,.311),(.041,.176)]:
        k[samples(t+rng.uniform(0,.003))]+=g*rng.choice([-1.,1.])
    return dsp.oaconvolve(x,k*amt)
def compress(x,level=-21.,ratio=.54):
    # Robust active-speech reference. Apply gentle gain riding around the
    # sustained syllables, preserving the relationships between consonants.
    rms=np.sqrt(np.maximum(1e-14,uniform_filter1d(x.astype('d')**2,samples(.065))))
    top=np.percentile(rms,97)
    mult=np.minimum(1.88,(top/np.maximum(.062*top,rms))**ratio)
    mult=uniform_filter1d(mult,samples(.037))
    return (x*mult*power(level)/top).astype('f')
class Mix:
    def __init__(self):
        self.n=2000*FRAMES
        self.bus=np.zeros((self.n,2),dtype='f')
        self.origin={}
        self.notes=[]
        for key,length in dict(receiver=4531244,chief=4896044,seven=5299244,step=1440044,fan=2150444).items():
            matches=[f for f in Path(os.environ['SOL_FOLEY']).glob('*.wav') if f.stat().st_size==length]
            assert len(matches)==1,(key,len(matches))
            f=matches[0];w,sr=sf.read(f,dtype='float32')
            assert w.ndim==2 and w.shape[1]==2 and sr==SR
            self.origin[key]=sha(f)
            setattr(self,key,w)
    def place(self,start,x,level=0.,pan=0.,echo=0.,decay=.68):
        t=samples(start);y=x.astype('f')*power(level)
        assert np.isfinite(y).all() and t>=0
        if y.ndim==2:
            xref=y.mean(1)
        else:
            xref=y
        for k,sign in enumerate((-1,1)):
            tr=(y[:,k] if y.ndim==2 else y)*np.sqrt(1+sign*pan)
            assert t+len(tr)<=END
            self.bus[t:t+len(tr),k]+=tr
            if echo>0:
                ret=room(xref,echo,decay)
                m=min(len(ret),END-t)
                self.bus[t:t+m,k]+=ret[:m]
    def voice(self,who,start,end,offset,target,pan,echo=.143):
        source=getattr(self,who)[samples(start):samples(end)].mean(1)
        y=strip(source,70 if who=='receiver' else 58,13400,2)
        y+=strip(y,1290,3860,2)*.131
        y=compress(y,target,.481)
        self.place(start+offset,edge(y,.054,.088),pan=pan,echo=echo,decay=.63)
        self.notes.append([who,round(start+offset,3),round(end+offset,3)])
    def pulse(self,t,level,pan,bit,tail=False):
        # Receiver transients: noise-gated optical arrivals and amplifier decay.
        n=clock(.157)
        click=noise(.157,576,6180,-12)*np.exp(-n*247)
        ring=np.sin(2*np.pi*n*(1027+81*np.exp(-n*538)))*np.exp(-n*49.1)
        over=.223*np.sin(2*np.pi*n*2887)*np.exp(-n*72.3)
        if tail:ring*=1+.027*np.sin(2*np.pi*n*97)
        self.place(t,edge(ring+click+over,.00047,.03),level,pan,.143,.448)
    def relay(self,t,level,pan):
        n=clock(.218)
        x=noise(.218,113,13231,-13)*np.exp(-138*n)
        x+=noise(.218,318,783,-15)*np.exp(-51*n)
        x+=noise(.218,94,187,-12)*np.exp(-38*n)
        x+=noise(.218,87,1361,-18)*np.exp(-np.abs(n-.037)*172)
        self.place(t,edge(x,.00053,.05),level,pan,.317)
    def hall(self):
        # Stereo air returns and contactor hum. Avoid periodic room-tone loops.
        for t,dur,level,pan in [(0,14.1,-38.5,-.15),(12.82,9.33,-36,-.22),(21.01,15.77,-37,.15),(35.87,6.63,-40,.21)]:
            n=clock(dur)
            x=noise(dur,32,131,level)
            x+=noise(dur,211,687,level-9)
            x+=noise(dur,1040,4272,level-20)
            x+=power(level-2)*np.sin(2*np.pi*(n*99.88+.014*np.sin(n*28.8)))
            x*=.93+.12*np.sin(n*1.13+.6)
            self.place(t,edge(x,.21 if t==0 else .38,.61),pan=pan,echo=.14)
        for t,d in [(.04,9.13),(8.85,11.1),(20.11,8.51),(27.96,9.97)]:
            x=self.fan[:samples(d)].mean(1)
            self.place(t,edge(spectral(x,84,10661,-43),.45,.72),pan=.27,echo=.11)
        for t,db0,n in [(.467,-21.6,0),(2.4045,-32,1),(4.342,-32.5,2),(6.2795,-24,3),(8.217,-28,4),(10.1545,-35.,5),(12.092,-33.,6)]:
            for j,at in enumerate(BEATS):
                self.pulse(t+at,db0+.97*(j%3),-.263+.054*j,j)
        self.relay(1.618,-22,.11);self.relay(7.181,-20,-.32)
        self.relay(13.683,-19,.21);self.relay(21.397,-17,.17)
        self.relay(29.393,-24,-.23);self.relay(33.043,-22,.32)
        # A mechanical air seal and a loose latch. These exist only in the bay.
        for t,g,pan in [(12.627,-30,.514),(18.45,-35,-.141),(20.849,-25,-.623)]:
            n=clock(1.179)
            hiss=noise(1.179,497,8772,g)*np.exp(-n*4.56)
            hiss+=noise(1.179,67,201,g+3)*np.exp(-n*9.6)
            self.place(t,edge(hiss,.063,.241),pan=pan,echo=.23,decay=1.03)
        # Three different corridor paths, attenuated by the closed locker door.
        for t,offset,d,pan,level,low in [(8.993,.105,6.89,-.84,-38.7,2284),(11.033,.0,7.49,.763,-33.1,5180),(14.741,.774,6.216,-.84,-36.9,2871),(19.194,1.539,5.318,.366,-40.,2353)]:
            st=self.step[samples(offset):samples(offset+d)].mean(1)
            step=spectral(st,64,low,level)
            step=step+strip(step,81,179,2)*.35
            p=pan*np.cos(np.linspace(.128,np.pi*1.086,len(st)))
            self.place(t,edge(step,.292,.675),pan=p,echo=.366,decay=.911)
        # Structural air duct power-up, field lock and the open launch range.
        for t,d,lo,hi,lev in [(19.89,2.43,32,87,-28.7),(26.83,3.41,18,62,-28.8),(32.46,5.86,31,126,-33.6),(36.,9.8,53,399,-37.4)]:
            n=clock(d)
            self.place(t,noise(d,lo,hi,lev)*np.sin(np.pi*n/d)**1.38,pan=.12)
        for i in [0,1]:
            self.place(35.86,edge(noise(13.8,274+35*i,1104,-44.2),.4,2.),pan=(i-.5)*1.27)
        self.voice('receiver',.146,5.74,1.55,-19.51,-.098)
        self.voice('chief',.214,2.46,6.79,-19.43,.103)
        self.voice('receiver',7.28,9.08,1.55,-20.,-.083)
        self.voice('chief',3.319,7.799,6.79,-19.66,.091)
        self.voice('receiver',12.761,16.351,1.55,-19.51,-.081)
        self.voice('receiver',16.448,19.497,1.56,-19.78,-.065)
        self.voice('receiver',19.531,23.56,1.901,-20.24,-.041)
        self.voice('chief',9.501,13.234,16.1,-19.31,.06)
        self.voice('chief',13.257,16.774,16.1,-19.3,.039)
        self.voice('chief',16.799,21.142,16.1,-19.33,.036)
        self.voice('chief',21.985,25.422,16.1,-20.03,.0,.169)
    def launch(self):
        # The detector records range pressure delayed by the speed of sound.
        f=P/'pressure.f32le'
        p=np.fromfile(f,'<f4').reshape(-1,2)
        assert len(p)==42*SR
        self.origin['acoustic_field']=sha(f)
        y=p*rail(len(p),PRESSURE_KEY)[:,None]
        self.place(36,y,1.9)
        # Structure-borne effects are time stamped on the mission clock.
        # Keep radio/room randomness independent of changes to the foley.
        from feature import PLAN,shot
        state=rng.bit_generator.state
        def when(i,epoch):
            u=(epoch-PLAN[i][4])/PLAN[i][5]
            assert 0<=u<shot(i).count/24
            return ((864 if i<8 else 1008)+shot(i).offset)/24+u
        self.impacts=[]
        def impact(name,i,epoch,level,pan,mass):
            t=when(i,epoch)
            self.impacts.append([name,i,epoch,round(t,6)])
            def response(pitch):
                n=clock(.738)
                # Damped elastic modes driven by a short broadband impact.
                x=np.zeros_like(n)
                for f,decay,g in [(54,11,.83),(82,15,.91),(147,9,.47),(377,28,.26),(853,36,.15),(1661,44,.126),(4363,115,.085)]:
                    hz=f*pitch*mass**-.237
                    pulse=np.exp(-decay*n/mass**.17)
                    x+=g*np.sin(2*np.pi*hz*n)*pulse
                x+=noise(.738,172,7178,-3)*np.exp(-120*n)
                x+=noise(.738,31,344,-7)*np.exp(-21*n)
                return edge(x,.0012,.091)
            x=response(1.)
            delayed=response(1.062)
            x+=.326*np.roll(delayed,samples(.024*mass**.31))
            x+=.239*np.roll(delayed,samples(.063*mass**.31))
            x+=.134*np.roll(x,samples(.117*mass**.31))
            x=x*(power(level)/np.max(np.abs(x)))
            self.place(t,x,pan=pan,echo=.19,decay=.247)
        impact('stage fasteners',6,165.95,-18.9,-.45,.64)
        impact('stage clearance',6,166.022,-10.41,.01,2.7)
        impact('fairing seam',7,195.986,-15.32,.43,.21)
        impact('fairing hinges',7,196.057,-13.77,-.46,.63)
        impact('cutoff',8,521.,-17.6,.122,2.51)
        impact('release collar',9,523.38,-19.5,-.33,.31)
        impact('release',9,524.,-13.27,.212,1.13)
        impact('docking ring',13,10795.,-11.55,-.173,2.15)
        impact('pull in',13,10795.34,-21.3,.41,.44)
        impact('buffer travel limit',14,10797.,-16.43,-.137,.92)
        impact('latches seated',14,10798.76,-14.,.18,.44)
        # Same quintic as the eight hooks, evaluated separately either side
        # of the half-speed cut. The hydraulic envelope follows piston speed.
        for i in (13,14):
            duration=shot(i).count/24
            t=PLAN[i][4]+clock(duration)*PLAN[i][5]-10795.
            u=np.clip(t*.5,0.,1.)
            v=(1.-u)*(2*(.149+.098*u)-.098*(1.-u))*5*(t>=0.)
            z=np.clip((t-.34)/3.42,0,1)
            stroke=z**3*(10.+z*(-15.+6.*z))
            rate=16*z*z*(1-z)**2
            seal=noise(duration,98,406,-28.8)+noise(duration,473,3936,-38.6)
            signs=np.mod(62.*stroke,1.)
            rolling=rate*(.57+.535*np.exp(-((signs-.32)/.119)**2))
            friction=noise(duration,234,562,-29.5)+noise(duration,861,2517,-34.5)
            self.place(when(i,PLAN[i][4]),edge(seal*v+friction*rolling,.013,.044),pan=-.198,echo=.152,decay=.19)
        impact('departure thrust',15,10800.,-14.6,-.088,2.35)
        # Continuous drive and pump sounds stay inside their respective cuts.
        # The yoke's command is a quintic stroke over 32 s.
        for index in (10,11):
            st=shot(index)
            u=clock(st.count/24)
            a=np.clip((PLAN[index][4]+u-528)/32,0,1)
            vel=16*a*a*(1-a)**2
            drive=noise(st.count/24,162,402,-31.8)+noise(st.count/24,1366,2514,-39.6)
            drive*=vel*(.79+.166*np.sin(2*np.pi*np.cumsum(vel*42)/SR))
            self.place((st.offset+1008)/24,edge(drive,.091,.152),pan=-.15)
        n=clock(2.606)
        pump=noise(2.606,34,117,-24.2)+noise(2.606,142,405,-32.6)
        self.place(when(15,10799.77),edge(pump,.533,.245),pan=.106)
        rng.bit_generator.state=state
        for t,d,l in [(70.89,9.65,-29),(83.871,7.16,-28),(95.12,5.45,-37),(99.47,9.124,-39)]:
            n=clock(d)
            x=noise(d,33,107,l)+noise(d,114,461,l-6)+noise(d,567,1896,l-19)
            x*=.824+.129*np.sin(22.23*n)+.068*np.cos(64.57*n)
            self.place(t,edge(x,.813,.45))
        self.relay(84.571,-33,-.29)
        # Helmet/cabin fan in the 6 s pressure window insert.
        y=strip(self.fan[:samples(6.18)],61,3276)
        self.place(84.263,edge(y.mean(1),.267,.21),31.6,pan=-.21)
    def radio(self):
        # A real band limit and RF dropouts, retaining the quiet last line.
        t0=228.197
        n=clock(31.08)
        f=noise(31.08,681,6376,-47.6)+noise(31.08,154,1601,-45.8)
        f+=noise(31.08,46,117,-39.8)
        f+=power(-37.7)*np.sin(2*np.pi*119.7*n+1.43*np.sin(n*4))
        f+=power(-51)*np.sin(2*np.pi*239.8*n)
        f*=.81+.214*np.sin(n*17)+.128*np.cos(n*87)
        for t,w,level in [(1.02,.49,-25.7),(2.18,.83,-30.1),(3.48,.107,-25),(6.89,.24,-29),
                          (9.72,.628,-28.8),(13.33,.337,-29.8),(18.18,.313,-27.3),(20.192,.49,-28.3),
                          (22.93,.15,-31),(26.09,.252,-35.5),(28.69,.213,-28.6),(29.47,.681,-31.)]:
            i=samples(t)
            a=noise(w,511,5604,level)
            a*=np.exp(-clock(w)*3.84/w)
            f[i:i+len(a)]+=edge(a,.0026,.033)
        self.place(225.471,edge(f,.423,.523),pan=.082)
        # Brown-out on the cabin intercom. The sidebands lose lock twice
        # while the received carrier swings back toward its IF.
        tau=clock(9.62)
        phase=2*np.pi*(119.7*tau-3.91*np.exp(-tau*.38))+.217*np.sin(21.77*tau)
        rf=power(-32.4)*(np.sin(phase)+.42*np.sin(2*phase+.09)+.23*np.cos(4*phase))
        rf+=noise(9.62,340,4600,-40.42)*(.63+.13*np.sin(phase))
        rf+=noise(9.62,68,411,-38.71)
        rf*=rail(len(tau),[[0,0],[.12,.45],[.915,.76],[1.85,.49],[2.55,.92],
              [2.58,.019],[2.87,.14],[3.02,.84],[5.364,1.],[5.407,.072],
              [5.682,.19],[5.94,.83],[7.41,.74],[8.826,.388],[9.616,.0]])
        self.place(218.368,edge(rf,.112,.126),pan=-.134,echo=.11,decay=.178)
        # The wide shot opens on a broken squelch; do not play it over words.
        drift=clock(3.714)
        arc=2*np.pi*(317*drift+31.77*(1-np.exp(-4.4*drift))-.89*drift**2)
        gap=power(-30.4)*(np.sin(arc)+.58*np.sin(2.003*arc)+.19*np.sin(4.01*arc))
        gap+=noise(3.714,336,5607,-27.52)*(.73+.23*np.sin(2*np.pi*119.74*drift))
        gap*=rail(len(gap),[[0,0],[.041,1],[.198,.113],[.366,.223],[.432,.75],[.615,.19],
            [1.02,.34],[1.41,.413],[1.724,.154],[1.769,0],[1.928,.533],[2.01,.36],[3.364,.23],[3.57,.5],[3.68,0]])
        self.place(224.18,edge(gap,.005,.064),level=4.9,pan=.04,echo=.091,decay=.164)
        self.relay(227.72,-21,.17)
        src=self.seven.mean(1)
        # Keep even the breaths in the silences. Ride the breaths less than vowels.
        levels=[[0,1.],[4.19,1.],[5.61,1.15],[8.5,1.46],[11.97,1.63],[12.71,3.13],[14.82,3.96],
                [15.46,2.83],[17.13,2.197],[18.55,1.4],[21.56,1.62],[22.33,3.54],[23.13,5.02],[27.6,6.181]]
        pre=src*rail(len(src),levels)
        n=np.arange(len(src))/SR
        haze=strip(pre,295,3310,4)
        haze+=.172*strip(pre,1060,2610,2)
        dry=.224*strip(pre,91,7191,2)
        x=compress(haze+dry,-18.76,.496)
        x=np.tanh(1.67*x)/1.452
        x*=.963+.023*np.sin(n*44)+.021*np.sin(n*64.26)
        for t,dt,gain in [(1.272,.021,.413),(2.103,.025,.21),(3.052,.013,.47),(6.113,.032,.373),
                          (9.722,.028,.249),(11.628,.05,.61),(13.24,.019,.251),(15.735,.053,.344),
                          (17.6,.06,.267),(19.74,.024,.381),(24.772,.032,.287),(25.773,.026,.4)]:
            x*=1.-gain*np.exp(-((n-t)/dt)**2)
        x=edge(x,.076,.283)
        self.place(t0,x,pan=0.,echo=.044,decay=.199)
        self.place(t0+.0474,x,-28.91,.66)
        self.place(t0+.0683,x,-32.5,-.61)
        self.notes.append(['seven',t0,round(t0+len(x)/SR,3)])
        # Same preamble as the opener heard under the dying carrier.
        for j,s in enumerate(BEATS):
            self.pulse(255.186+s,-26.16-j*.963,.16-.077*j,j,True)
    def music(self):
        src=Path(os.environ["SOL_SCORE"])
        self.origin['music']=sha(src)
        assert self.origin['music']==ORIGINAL
        music,sr=sf.read(src,dtype="float32",always_2d=True)
        assert sr==SR and music.shape==(10313856,2)
        controls=[[0,-2.42],[6,-2.26],[9.6,-1.77],[11.82,-2.53],[14.72,-2.28],[18,-.95],[36,-1.26],[41.461,-1.2],[42.58,-4.31],[48.372,-3.14],[49.125,-1.92],[60,-1.12],
                  [69.221,-1.15],[69.972,-1.66],[70.248,-3.64],[70.797,-2.36],[71.12,-1.77],[74.35,-1.86],[76.328,-1.2],
                  [168,-1.32],[176.31,-2.32],[179.38,-4.11],[181.722,-4.19],[182.16,-10.5],[183.74,-10.21],[185.51,-11.598],[189.939,-11.9],[190.45,-9.69],[191.112,-12.78],
                  [198.901,-11.11],[200.84,-13.1],[204.35,-12.81],[207.79,-14.17],[210.87,-17.22],[212.642,-16.23],[214.46,-2.4]]
        # Gain automation is in dB, on the score's own sample clock.
        g=power(rail(len(music),controls))
        self.place(42.,music*g[:,None])
        self.notes.append(['score',42.,42.+len(music)/SR])
    def write(self,out):
        out.parent.mkdir(parents=True,exist_ok=True)
        self.hall();self.launch();self.radio();self.music()
        mix,reduction=limiter(self.bus)
        assert np.isfinite(mix).all() and np.max(np.abs(mix))<.879
        assert len(mix[END:])==SR*30 and not np.any(mix[END:])
        assert not out.exists()
        sf.write(out,mix,SR,subtype='PCM_24')
        m=dict(file_sha256=sha(out),voices=self.notes,contacts=self.impacts,origins=self.origin,rate=SR,frames=FRAMES,first_clean_sample=END,
               last_nonzero=int(np.nonzero(np.any(mix!=0,axis=1))[0][-1]),min_gain=round(reduction,4),
               sample_peak=round(float(db(np.abs(mix).max())),4))
        print('AUDIO',m['sample_peak'],m['min_gain'],m['last_nonzero']/SR,'s')
        out.with_suffix('.json').write_text(json.dumps(m,indent=2),'utf8')
if __name__=='__main__':Mix().write(Path(sys.argv[1]))
