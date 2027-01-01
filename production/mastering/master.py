"""Final assembly. Media path is kept distinct until the new edition is verified."""
from cut import *
import struct
D=Path(os.environ['SOL_RELEASE'])
M=D/'Sea of No Light - International.mp4'
coda_keys=list(range(0,OUT,138))
def get_decisions():
 ds=[('overture',IN,[0,99]),('signal',L,[0]),('transfer',G-L,[0]),('silence',FR-G,[0]),('coda',OUT,coda_keys)]
 table=read(P/'print.json')['cuts']
 keypoints=[IN+s['first'] for s in table]+[0,99,IN+G,*[IN+FR+n for n in coda_keys]]
 assert sum(r[1] for r in ds)==T==8553
 return ds,sorted(keypoints)
def mux():
 t=time.monotonic();units,keypoints=get_decisions()
 M.parent.mkdir(parents=True,exist_ok=True)
 assert read(A/'mix.json')['original']==SOURCE
 files=['ffconcat version 1.0']
 for name,n,keys in units:
  path=V/(name+'.mp4')
  confirm(path,n,keys)
  files.extend(["file '"+path.name+"'",'duration '+num(n)])
 manifest=V/'assembly.ffconcat'
 manifest.write_text('\n'.join(files)+'\n','ascii')
 scratch=M.with_suffix('.pending.mp4')
 run(ff+['-f','concat','-safe','1','-i',str(manifest),'-i',str(A/'mix.wav'),'-map','0:v:0','-map','1:a:0',
  '-c:v','copy','-c:a','aac','-b:a','320k','-ar','48000','-ac','2','-af',f'atrim=end_sample={T*2000},asetpts=N/SR/TB',
  '-map_metadata','-1','-metadata','title=Sea of No Light','-metadata','artist=AresW','-metadata','album=Sea of No Light',
  '-metadata','date=2027','-metadata','comment=A film by AresW  /  International edition  /  English',
  '-metadata:s:a:0','language=eng','-metadata:s:v:0','handler_name=Sea of No Light','-metadata:s:a:0','handler_name=Stereo Mix',
  '-video_track_timescale','24000','-movflags','+faststart+write_colr',str(scratch)])
 keys=confirm(scratch,T,keypoints)
 scratch.replace(M)
 print('ASSEMBLED',T,len(keys),M.stat().st_size,time.monotonic()-t,flush=True)
def vcl(path,n):
 import av
 prog=[None]*n;keys=[]
 with av.open(str(path)) as f:
  v=f.streams.video[0]
  assert v.codec_context.extradata[4]&3==3
  for chunk in f.demux(v):
   if not chunk.size:continue
   num=chunk.pts*v.time_base*24
   assert num.denominator==1 and 0<=num<n
   i=int(num);data=memoryview(chunk);z=hashlib.sha256();a=0;slices=0
   while a<len(data):
    L=struct.unpack_from('>I',data,a)[0]
    assert L>0 and a+L+4<=len(data)
    b=a+L+4;k=data[a+4]&31
    if 1<=k<=5:
     if k==5:keys.append(i)
     slices+=1;z.update(data[a:b])
    a=b
   assert slices and prog[i] is None;prog[i]=z.digest()
 assert None not in prog
 return prog,set(keys)
def check():
 from score import track
 import soundfile as sf
 import numpy as np
 probe=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_format','-of','json',str(M)]))
 v,a=probe['streams']
 assert [v['codec_type'],a['codec_type']]==['video','audio']
 assert v['width']==3840 and v['height']==2160 and v['avg_frame_rate']=='24/1' and int(v['nb_frames'])==T
 assert v['color_space']=='bt709' and v['pix_fmt']=='yuv420p' and v['codec_name']=='h264'
 assert a['sample_rate']=='48000' and a['channels']==2 and a['tags']['language']=='eng'
 assert probe['format']['tags']['title']=='Sea of No Light' and probe['format']['tags']['artist']=='AresW'
 assert all(abs(float(s['start_time']))<.001 and abs(float(s['duration'])-T/24)<.0012 for s in (a,v))
 original,keys=vcl(F,FR)
 received,intra=vcl(M,T)
 units,need=get_decisions()
 assert set(need)<=intra
 assert received[IN+L:IN+G]==original[L:G]
 idx=0
 for name,n,ks in units:
  if name!='transfer':
   pixels,sync=vcl(V/(name+'.mp4'),n)
   assert received[idx:idx+n]==pixels
  idx+=n
 assert idx==T
 print('PICTURE',T,'frames in order,',G-L,'source packet signatures preserved.',flush=True)
 info=read(A/'mix.json')
 mixed=track(M);ref,sr=sf.read(A/'mix.wav',dtype='float32',always_2d=True)
 assert sr==48000 and T*2000<=len(mixed)<T*2000+1024 and len(ref)==T*2000
 mixed=mixed[:len(ref)]
 assert np.isfinite(mixed).all() and abs(mixed).max()<.964
 snr={}
 for label,x,y in [('overture',0,IN*2000),('dialogue',IN*2000,(IN+L)*2000),('score',(IN+L)*2000,(IN+G)*2000),
   ('seven',(IN+G)*2000,(IN+6165)*2000),('poetry',info['speech_start'],info['speech_end']),('coda',info['coda_at'],len(ref))]:
  dry=ref[x:y];actual=mixed[x:y]
  snr[label]=round(float(10*np.log10(np.mean(dry**2)/np.mean((actual-dry)**2))),3)
  assert snr[label]>22,(label,snr[label])
  if label=='poetry':
   assert abs(actual[:,0]-actual[:,1]).max()<.01
   assert abs(mixed[y+4096:info['coda_at']-4096]).max()<1e-6
   assert abs(mixed[(IN+6165)*2000+4096:x-4096]).max()<1e-6
 print('DUB',snr,flush=True)
 loud=sp.run(['ffmpeg','-nostdin','-v','info','-nostats','-i',str(M),'-map','0:a:0','-af','ebur128=peak=true:framelog=verbose','-f','null','-'],check=True,stdout=sp.PIPE,stderr=sp.PIPE)
 r128=loud.stderr.decode('utf-8',errors='replace').rsplit('Summary:',1)[-1].split('[out#')[0].strip()
 print(r128,flush=True)
 info=dict(title='Sea of No Light',artist='AresW',original=SOURCE,sha256=sha(M),bytes=M.stat().st_size,fps=24,frames=T,seconds=T/24,
   nativeResolution=[3840,2160],headFrames=IN,tailFrames=OUT,frameShift=IN,checkpoints=need,sourceVCLMatched=G-L,
   captionCount=len(cues()),streamedPCMFrames=len(ref),encodedMixSNR=snr,decodedPeak=float(abs(mixed).max()),loudness=r128)
 write(P/'master.json',info)
 print('CHECKED',info['sha256'],flush=True)
if __name__=='__main__':
 for cmd in sys.argv[1:]:
  if cmd=='mux':mux()
  elif cmd=='check':check()
  else:raise ValueError(cmd)
