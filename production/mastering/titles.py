"""Original UHD head and tail titles. No retiming or frame interpolation."""
from cut import *
from PIL import Image,ImageDraw,ImageFont
import numpy as np
import moderngl as gl
FONTS=Path(os.environ.get('WINDIR','C:/Windows'))/'Fonts'
W,H=3840,2160
TW,TH=3520,1000
VTX="""#version 330
void main(){ vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); gl_Position=vec4(p*2.-1.,0.,1.); }
"""
def face(file,size):
 return ImageFont.truetype(str(FONTS/file),int(round(size*2)))
def label(text,file,fontsize,y,track=0,words=None,shift=0,stroke=0):
 items=words or [(text,1.,file)]
 glyphs=[];x=0.
 for t,k,font in items:
  f=face(font,fontsize*k)
  for i,char in enumerate(t):
   if i>0:x+=f.getlength(t[i-1:i+1])-f.getlength(t[i-1])-f.getlength(char)
   glyphs.append((char,x,f,k))
   x+=f.getlength(char)+track*2
 length=(x-2*track)/2
 if length>TW-120:raise ValueError((text,length))
 buf=Image.new('L',(TW*2,TH*2));d=ImageDraw.Draw(buf)
 for c,pos,f,k in glyphs:
  # Align optical centres of the uppercase and small-cap pieces.
  bb=f.getbbox('H' ,anchor='ls')
  mid=(bb[3]+bb[1])*.5
  if c=='·':
   xx=TW-length+pos+2*shift+f.getlength(c)/2
   yy=TH+y*2
   r=fontsize*.106
   d.ellipse((xx-r,yy-r,xx+r,yy+r),fill=216)
  else:
   d.text((TW-length+pos+2*shift,TH+y*2-mid),c,anchor='ls',font=f,fill=255,stroke_width=stroke)
 return buf.resize((TW,TH),Image.Resampling.LANCZOS)
ROM='PERTILI.TTF';BOOK='BASKVILL.TTF';EM='GARAIT.TTF'
CREDIT_LEN=138
def cards():
 from PIL import ImageChops
 blank=Image.new('L',(TW,TH))
 def group(*layers):
  a=blank
  for layer in layers:a=ImageChops.lighter(a,layer)
  return a
 def tex(white,brass=blank):return Image.merge('RGBA',[white,blank,brass,blank])
 def cap(text,y):return label(text,ROM,54,y,10,stroke=1)
 def pair(a,b,c,d,sz=101,sz2=101):
  return tex(group(label(b,BOOK,sz*1.064,-88,3.2),label(d,BOOK,sz2*1.064,181,3.2)),group(cap(a,-202),cap(c,69)))
 def one(t,sz=124):return tex(label(t,BOOK,sz,0,3.5))
 return {
  'by':tex(label('AresW',BOOK,161,41,11),label('A FILM BY',ROM,46,-102,14,stroke=1)),
  'title':tex(label('SEA OF NO LIGHT',ROM,239,0,40,[
          ('SEA ',1.,ROM),('OF',.67,ROM),(' NO LIGHT',1.,ROM)],stroke=1)),
  'c0':one('See you on the other side.',132),
  'c1':pair('DIRECTED BY','AresW','DEVELOPMENT TOOLS','OpenAI     /     GPT-6.3 Astra   ·   Codex',128,95),
  'c2':pair('SCENE RENDERING','Unity Technologies     /     Unity 6 HDRP','MODELING','Blender Foundation     /     Blender',94,94),
  'c3':pair('GRAPHICS HARDWARE','NVIDIA GeForce RTX 4060 Laptop GPU','GRAPHICS PLATFORM','Microsoft Windows   ·   DirectX 12',94,97),
  'c4':pair('REAL-TIME EXPLORER','SOL   ·   Asterion','REAL-TIME UPSCALING','NVIDIA DLSS    /    AMD FidelityFX Super Resolution',112,87),
  'c5':pair('ORBITAL DATA','NASA   ·   JPL / Caltech   ·   Horizons','PLANETARY DATA AND IMAGERY','NASA   ·   ESA   ·   USGS   ·   JAXA',102,102),
  'c6':pair('COMPOSITING AND ENCODING','Python   ·   ModernGL   ·   FFmpeg   ·   x264','VOICE SEPARATION','Meta Demucs   ·   Ultimate Vocal Remover',92,92),
  'c7':pair('MUSIC','Abyss Pulse    /    Perihelion Waltz','POETRY BY DYLAN THOMAS','Do not go gentle into that good night',103,96),
  'c8':one('Dedicated to all who explore space.',115),
  'c9':tex(label('',BOOK,120,0,3,[('A tribute to ',1.,BOOK),('Interstellar',1.21,EM),('.',1.,BOOK)]))
 }
def sky():
 rng=np.random.default_rng(430181)
 star=np.zeros((H,W,3),'f')
 for i in range(13584):
  x,y=rng.uniform(15,W-16),rng.uniform(15,H-16)
  # The focus spread is sampled in display pixels, not in whole texels.
  z=rng.random()**6.2
  above=(y/H-.35)/.38
  if rng.random()>.43+.57*math.exp(-above**2):continue
  temp=rng.uniform(-1.,1.)
  c=np.array([.90-.128*temp,.896-.051*abs(temp),.849+.16*temp],'f')
  w=.42+.62*z;sigma=.58+.39*z
  rad=5 if z<.75 else 13
  ix=int(x);iy=int(y)
  q=np.arange(-rad,rad+1,dtype='f')
  r=(q[:,None]-y+iy)**2+(q[None,:]-x+ix)**2
  energy=(.058+.414*z)*rng.uniform(.31,1.)
  core=np.exp(-r/(2.*sigma**2))+.051*np.exp(-r/(12.*sigma**2))
  if i%163==0:energy*=3.02;core+=.077*np.exp(-r/(2.*4.8**2))
  star[iy-rad:iy+rad+1,ix-rad:ix+rad+1]+=core[:,:,None]*c*energy
 return np.uint8(np.clip(star*255+.5,0,255))
def smooth(x):
 x=min(max(float(x),0.),1.)
 return x*x*(3.-2.*x)
def alpha(t,a,b,c,d):
 return smooth((t-a)/(b-a))*(1.-smooth((t-c)/(d-c)))
def design(which,i):
 time=(i+.5)/24
 if which!='coda':
  if i<99:
   key='by';a=alpha(time,.59,1.68,2.965,3.981)
   levels=(a,0.,alpha(time,.377,1.337,2.75,3.731),0.);m=time/4.09;dy=-2.
  else:
   key='title';a=alpha(time,4.17,6.042,9.59,11.1)
   levels=(a,0.,0.,0.);m=(time-4.1)/7.9;dy=-47.
 else:
  j,k=divmod(i,CREDIT_LEN)
  key='c'+str(j)
  s=(k+.5)/24
  m=s/(CREDIT_LEN/24)
  a=alpha(s,.34,1.43,4.18,5.41) if j in (0,8,9) else alpha(s,.31,1.02,4.78,5.55)
  levels=(a,0.,alpha(s,.14,.93,4.56,5.38),0.)
  dy=105. if j not in (0,8,9) else 62.
 return key,levels,(.011*(m-.48),dy-5.*m,m*1.32-.26,0.)
class Optic:
 def __init__(self):
  c=self.c=gl.create_standalone_context(require=330)
  print(c.info['GL_RENDERER'],flush=True)
  self.p=p=c.program(vertex_shader=VTX,fragment_shader=(R/'limb.frag').read_text('utf8'))
  self.va=c.vertex_array(p,[])
  self.stage=c.simple_framebuffer((W,H),components=4,dtype='f1')
  self.stage.use();c.disable(gl.BLEND)
  self.sky=c.texture((W,H),3,sky().tobytes())
  self.sky.filter=(gl.LINEAR,gl.LINEAR);self.sky.use(location=1)
  p['stars']=1;p['lettering']=0;p['texsize']=(TW,TH)
  self.cards={}
  for k,img in cards().items():
   layer=c.texture((TW,TH),4,img.tobytes());layer.filter=(gl.LINEAR,gl.LINEAR)
   layer.repeat_x=layer.repeat_y=False
   self.cards[k]=layer
  print('Prepared 12 optical type passes.',flush=True)
 def render(self,key,i):
  end=key=='coda';p=self.p
  k,levels,motion=design(key,i)
  self.cards[k].use(location=0)
  p['time']=(i+.5)/24;p['frame']=float(i);p['seconds']=OUT/24 if end else 12.
  p['closing']=float(end);p['levels']=levels;p['turns']=motion
  self.va.render(mode=gl.TRIANGLES,vertices=3)
  return self.stage.read(components=3,alignment=1)
 def encode(self,key):
  n=IN if key=='overture' else OUT
  indices=[0,99] if key=='overture' else list(range(0,OUT,CREDIT_LEN))
  path=V/(key+'.writing.mp4')
  filt='scale=iw:ih:out_color_matrix=bt709:in_range=full:out_range=tv:flags=accurate_rnd+full_chroma_int,format=yuv420p'
  args=ff+['-f','rawvideo','-pix_fmt','rgb24','-s','3840x2160','-r','24','-i','pipe:0','-filter_threads','2','-vf',filt]+enc(n,indices,crf=12.8,threads=7,preset='fast')+[str(path)]
  t=time.monotonic()
  with sp.Popen(args,stdin=sp.PIPE) as task:
   for i in range(n):
    px=self.render(key,i)
    assert task.stdin.write(px)==W*H*3
    if i%24==0:print('Frame',key,i,'/',n,round(time.monotonic()-t,2),flush=True)
   task.stdin.close();assert task.wait(90)==0
  confirm(path,n,indices)
  path.replace(V/(key+'.mp4'))
  print('Ready',key,n,round(time.monotonic()-t,2),flush=True)
if __name__=='__main__':
 opt=Optic()
 for job in sys.argv[1:]:
  if job in ('overture','coda'):opt.encode(job)
  else:
   w='overture' if job[0]=='a' else 'coda'
   j=int(job[1:])
   px=opt.render(w,j)
   im=Image.frombytes('RGB',(W,H),px)
   im.resize((1280,720),Image.Resampling.LANCZOS).save(P/(job+'.jpg'),quality=97,subsampling=0)
