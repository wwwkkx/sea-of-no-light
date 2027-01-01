"""Compare both subtitled windows to the editor's picture lock, frame by frame."""
from master import *
import numpy as np
def stream(f,start,n):
 return sp.Popen(['ffmpeg','-xerror','-nostdin','-v','error','-ss',num(start),'-threads:v','4','-hwaccel','cuda','-i',str(f),
   '-map','0:v:0','-an','-vf','scale=640:360:in_range=tv:out_range=full:in_color_matrix=bt709:flags=area,format=gray',
   '-filter_threads','2','-frames:v',str(n),'-fps_mode','passthrough','-c:v','rawvideo','-pix_fmt','gray','-threads:v','1','-f','rawvideo','pipe:1'],stdout=sp.PIPE)
def compare(st,n):
 rows=[]
 with stream(F,st,n) as old,stream(M,IN+st,n) as new:
  for j in range(n):
   i=st+j
   before=np.frombuffer(old.stdout.read(640*360),'u1').reshape(360,640)
   after=np.frombuffer(new.stdout.read(640*360),'u1').reshape(360,640)
   arr=np.maximum(before,after)-np.minimum(before,after)
   safe=arr[:292];caption=arr[296:339,90:550]
   mae=float(safe.mean());psnr=float(-10*np.log10(max((safe.astype('f')**2).mean()/65025.,1e-12)))
   hit=int((caption>36).sum())
   rows.append([i,round(mae,5),round(psnr,4),hit])
   if j%480==0:print('compare',st,j,round(mae,5),round(psnr,4),hit,flush=True)
  assert old.stdout.read(1)==b'' and new.stdout.read(1)==b''
  assert old.wait()==new.wait()==0
 return rows
if __name__=='__main__':
 rows=compare(0,L)+compare(G,FR-G)
 errors=[];miss=[];tv=[];check=cues()
 for i,mae,psnr,hits in rows:
  if mae>3.6 or psnr<29:errors.append([i,mae,psnr])
  if any(a+3<=i<b-3 for a,b,*_ in check) and hits<44:miss.append([i,hits])
  if not any(a-1<=i<b+1 for a,b,*_ in check) and hits>95:tv.append([i,hits])
 report=dict(method='Aligned 640x360 full-range luma from the original and delivered encoding. First 292 rows exclude captions. Text zones tested independently.',checked=len(rows),maximumMeanError=max(v[1] for v in rows),minimumPSNR=min(v[2] for v in rows),medianPSNR=float(np.median([v[2] for v in rows])),pictureErrors=errors,missingSubtitles=miss,unexpectedTitles=tv)
 write(P/'conformity.json',report)
 print(str(report)[:470])
 assert not errors and not miss and not tv
