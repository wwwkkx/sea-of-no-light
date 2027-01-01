"""Mix only the owner's original feature, recording and supplied music.
The recitation is dry and centre-panned. No music plays under it.
"""
from cut import *
import numpy as np, soundfile as sf
from scipy import signal as s
from scipy.ndimage import uniform_filter1d,gaussian_filter1d,maximum_filter1d
SR=48000
def smooth(x):
 u=np.clip(x,0.,1.);return .5-.5*np.cos(u*np.pi)
def window(t,a,b,insec,outsec):
 return smooth((t-a)/insec)*smooth((b-t)/outsec)
def filt(x,f,kind,n=2,fs=44100):
 return s.sosfiltfilt(s.butter(n,f,fs=fs,btype=kind,output='sos'),x,axis=0)
def gain(db):return np.power(10.,np.asarray(db)/20.)
def stats(x):
 return [round(float(np.max(np.abs(x))),5),round(float(20*np.log10(np.mean(x*x)**.5+1e-10)),2)]
def dry():
 source=Path(os.environ['SOL_VOICE'])
 voice,sr=sf.read(source,dtype='float32')
 assert sr==SR and len(voice)==round(15.77*SR)
 m=np.zeros(20*SR,dtype='f')
 m[round(4.19*SR):round(19.96*SR)]=voice
 return m
def track(src):
 a=sp.check_output(['ffmpeg','-loglevel','error','-nostdin','-xerror','-i',str(src),'-map','0:a:0','-vn','-ac','2','-ar','48000','-f','f32le','pipe:1'])
 return np.frombuffer(a,dtype='<f4').reshape(-1,2)
def main():
 m=dry()
 prior=track(F)[:FR*2000];assert len(prior)==FR*2000
 assert abs(prior[6165*2000:]).max()<1e-7
 score=Path(os.environ['SOL_OST'])
 end=Path(os.environ['SOL_EPILOGUE'])
 assert sha(score)==read(P/'print.json')['sound']['origins']['music']
 mix=np.zeros((T*2000,2),dtype='f')
 a=IN*2000;mix[a:a+len(prior)]=prior
 # A pre-echo of the original cue, ending before the receiver comes on.
 intro,rate=sf.read(score,stop=a,dtype='float32',always_2d=True)
 assert rate==SR
 time=np.arange(a)/SR
 st=int(.34*SR)
 intro=np.pad(intro,((st,0),(0,0)))[:a]
 intro=filt(intro,7600.,'lowpass',2,fs=SR)
 intro*=window(time,.302,11.965,.145,2.44)[:,None]
 intro*=gain(-5.3)*min(1.,.14/max(.00001,np.sqrt(np.mean(intro*intro))))
 mix[:a]=intro
 i=a+round(poem_at*SR)
 assert not np.any(mix[i:i+len(m)])
 mix[i:i+len(m)]=m[:,None]
 # Leave one unaccompanied breath after "light", then use the owner's
 # final piano cadence. The tail naturally resolves to silence.
 post=track(end)
 length=round(SR*(OUT/24+7.69))
 k=len(mix)-length
 assert k-i-len(m)>SR*.7
 t=np.arange(length)/SR
 outro=post[-length:].copy()
 outro*=window(t,0.,length/SR-.15,3.4,1.48)[:,None]
 outro*=gain(np.interp(t,[0,6,15,29,48,65.19],[-7.0,-5.6,-5.3,-4.7,-4.1,-5.9]))[:,None]
 mix[k:]=outro
 assert np.array_equal(mix[a:a+6165*2000],prior[:6165*2000])
 assert abs(mix).max()<.986 and np.isfinite(mix).all()
 start=i+round(4.19*SR);last=i+round(19.96*SR)
 assert np.array_equal(mix[start:last,0],mix[start:last,1])
 info=dict(rate=SR,samples=len(mix),speech_start=start,speech_end=last,
     original=sha(F),dry=sha(Path(os.environ['SOL_VOICE'])),
     score=sha(score),coda=sha(end),coda_at=k,levels={key:stats(x)for key,x in [('opening',intro),('old',prior),('recital',mix[start:last]),('ending',outro),('all',mix)]})
 sf.write(A/'mix.wav',mix,SR,subtype='FLOAT')
 print(info,flush=True);write(A/'mix.json',info)
if __name__=='__main__':main()
