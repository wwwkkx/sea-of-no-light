"""Sea of No Light. All edit points on the original 24 fps time base."""
from pathlib import Path
import sys,os,subprocess as sp,hashlib,json,time,math,shutil
P=Path(os.environ['SOLSTICE']);F=Path(os.environ['SOL_FILM']);B=F.parents[1]
A=P/'sound';V=P/'shots';R=Path(__file__).resolve().parent
FPS=24; IN=288; OUT=1380; FR=6885; T=IN+FR+OUT
L=1003; G=5476
SOURCE='a1962713fa41307a07b34ba70bcb4a1eacb3df585a8bf69348149dfbcd98895c'
poem_at=6182/24
def read(path):return json.loads(path.read_text('utf-8-sig'))
def write(path,data):path.write_text(json.dumps(data,ensure_ascii=False,indent=1)+'\n','utf8')
def sha(path):
 with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def run(args,**kw):
 print('>', ' '.join(map(str,args))[:311],flush=True)
 sp.run(args,check=True,**kw)
ff=['ffmpeg','-v','warning','-nostdin','-xerror','-hide_banner','-y']
def num(frame):return '%.9f'%(frame/24)
# In and out times exclude breaths that do not introduce a new thought.
speech=[
 (2.01,4.74,'','Director, we’re getting a distress call.'),
 (4.89,7.02,'','It’s coming in on a beam of light.'),
 (7.20,9.08,'','Whose beacon?'),
 (9.23,10.66,'','Seven’s.'),
 (10.71,14.28,'','Seven’s been in storage for thirty years.'),
 (14.60,17.86,'','Same serial number. Every time.'),
 (18.36,20.93,'','Look where it’s coming from.'),
 (21.66,25.43,'','A wormhole, just beyond the Kuiper Belt.'),
 (25.92,29.12,'','The wells ran dry last winter.'),
 (29.79,32.85,'','That’s the last ship on Earth.'),
 (33.04,36.93,'','Everything we’ve got left is in her.'),
 (38.55,41.38,'','Find us a home.'),
 (228.77,230.74,'','Control, this is Seven.'),
 (230.99,232.48,'','We’re through.'),
 (233.54,236.16,'','Where’s the planet?'),
 (236.98,240.10,'','I’m not getting a single return.'),
 (240.94,243.04,'','There’s nothing here.'),
 (243.96,246.03,'','Just a black hole.'),
 (246.96,249.55,'','I’m so sorry.'),
 (252.72,255.59,'','There’s nowhere to take them.')]
# Only the complete passage actually present in the supplied recording.
verse=[
 (4.30,7.87,'','Though wise men at their end know dark is right,'),
 (8.08,11.32,'','Because their words had forked no lightning they'),
 (11.45,15.14,'','Do not go gentle into that good night.'),
 (15.68,17.55,'','Rage, rage'),
 (17.61,19.99,'','against the dying of the light.')]
def cues():
 out=[]
 for k,table,offset in [('dialogue',speech,0),('voice',verse,poem_at)]:
  for a,b,cn,en in table:
   left=round((a+offset)*24);right=round((b+offset)*24)
   assert left<right<=FR and (not out or out[-1][1]<=left)
   out.append((left,right,cn,en,k))
 return out
def asstime(n):
 c=round(n*100/24)
 return f'{c//360000}:{c//6000%60:02d}:{c//100%60:02d}.{c%100:02d}'
def stamp(n):
 c=round(n*1000/24)
 return f'{c//3600000:02d}:{c//60000%60:02d}:{c//1000%60:02d},{c%1000:03d}'
def titles():
 rows=[]
 for i,(a,b,cn,en,k) in enumerate(cues()):
  rows.append(f'{i+1}\n{stamp(a+IN)} --> {stamp(b+IN)}\n{en}\n\n')
 (P/'Sea of No Light.en.srt').write_text(''.join(rows),encoding='utf-8-sig')
 for name,start,stop in [('signal',0,L),('silence',G,FR)]:
  h=['[Script Info]','ScriptType: v4.00+','PlayResX: 3840','PlayResY: 2160','ScaledBorderAndShadow: yes','WrapStyle: 2','YCbCr Matrix: TV.709','',
  '[V4+ Styles]','Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding',
  'Style: English,Segoe UI Semibold,99,&H00E5ECEF,&H00E5ECEF,&H32040302,&H60000000,0,0,0,0,100,100,0.75,0,1,2.85,3,5,10,10,0,1','',
  '[Events]','Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text']
  for a,b,cn,en,k in cues():
   if not start<=a<stop:continue
   assert b<=stop
   # Pre-roll the .ass times by a fraction of a frame to avoid rounding drift.
   for style,txt,y in [('English',en,1920)]:
    for i,shape in enumerate([r'\1a&HAC&\3a&H66&\4a&H90&\bord5\blur12\shad4',r'\blur0.7\shad2.6']):
     tag=r'{\an5\pos(1920,'+str(y)+')'+shape+(r'\fad(73,104)' if k=='voice' else r'\fad(37,60)')+'}'
     h.append(f'Dialogue: {i},{asstime(a-start-.25)},{asstime(b-start-.25)},{style},,0,0,0,,{tag}{txt}')
  (V/(name+'.ass')).write_text('\n'.join(h)+'\n',encoding='utf-8-sig')
def enc(n,keys,crf=13.0,threads=8,preset='fast'):
 return ['-an','-frames:v',str(n),'-fps_mode','passthrough','-pix_fmt','yuv420p','-color_range','tv','-color_primaries','bt709','-colorspace','bt709','-color_trc','bt709','-map_metadata','-1','-c:v','libx264','-profile:v','high','-level:v','5.1','-preset',preset,'-tune','film','-crf',str(crf),'-maxrate','91M','-bufsize','126M','-refs','4','-g','96','-threads:v',str(threads),'-x264-params','aq-mode=3:aq-strength=0.83:qcomp=0.66:colorprim=bt709:transfer=bt709:colormatrix=bt709','-force_key_frames',','.join(num(i) for i in sorted(set([0]+keys))),'-video_track_timescale','24000','-movflags','+faststart+write_colr']
def confirm(path,n,keys=()):
 import av
 assert path.is_file() and path.stat().st_size>20000
 with av.open(str(path)) as f:
  v=f.streams.video[0];assert (v.width,v.height)==(3840,2160) and v.average_rate==24
  pts=[];idt=set()
  for q in f.demux(v):
   if not q.size:continue
   t=q.pts*v.time_base*24;assert t.denominator==1
   pts.append(int(t))
   if q.is_keyframe:idt.add(int(t))
 assert sorted(pts)==list(range(n)) and set(keys)<=idt,(path,n,len(pts),sorted(set(keys)-idt))
 return sorted(idt)
def shoot(name):
 st,en={'signal':(0,L),'silence':(G,FR),'transfer':(L,G)}[name]
 ks=[s['first']-st for s in read(P/'print.json')['cuts'] if st<=s['first']<en]
 if not 0 in ks:ks.insert(0,0)
 n=en-st
 common=ff+['-ss',num(st),'-threads:v','4','-i',str(F),'-map','0:v:0','-an']
 dest=V/(name+'.mp4');tmp=V/(name+'.writing.mp4')
 t=time.monotonic()
 if name=='transfer':
  args=common+['-c:v','copy','-frames:v',str(n),'-map_metadata','-1','-video_track_timescale','24000','-movflags','+faststart+write_colr']
 else:
  args=common+['-filter_threads','2','-vf','ass='+name+'.ass','-progress',name+'-time.txt','-stats_period','3']+enc(n,ks)
 run(args+[str(tmp)],cwd=V)
 actual=confirm(tmp,n,ks);tmp.replace(dest)
 print(name,n,len(actual),round(time.monotonic()-t,2),dest.stat().st_size,flush=True)
def proofs():
 titles()
 for i,name in [(89,'signal'),(706,'signal'),(6403,'silence'),(6619,'silence')]:
  pos=i-(0 if name=='signal' else G)
  filt=f'setpts=PTS-STARTPTS+{pos}/(24*TB),ass={name}.ass,scale=1152:648:flags=lanczos'
  run(ff+['-ss',num(i),'-threads:v','4','-i',str(F),'-an','-vf',filt,'-frames:v','1','-fps_mode','passthrough','-threads','1','-q:v','2',str(P/f'proof{i}.jpg')],cwd=V)
if __name__=='__main__':
 for job in sys.argv[1:]:
  if job=='proofs':proofs()
  elif job=='titles':titles()
  else:shoot(job)
