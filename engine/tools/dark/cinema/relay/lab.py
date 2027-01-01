"""Finish a Cycles shot as a closed, constant 24 fps BT.709 reel.
Three existing optical exposures guide very small corrections. No replacement,
warping of the original, speed ramp, synthesised image or subtitle track.
"""
import argparse,sys,os,time,json,hashlib,functools,subprocess as sp,math
from pathlib import Path
import cv2 as cv
import numpy as np
import master as m
cv.setNumThreads(2)
cv.ocl.setUseOpenCL(False)
def path(i):
    return folder/f'{name}-{i:04d}.png'
@functools.lru_cache(maxsize=4)
def load(i):
    f=path(i)
    assert 0<=i<count
    tick=time.monotonic()
    while not f.exists():
        if not watch or (folder/'HOLD').exists() or time.monotonic()-tick>320:
            raise FileNotFoundError(str(f))
        time.sleep(1.)
    image=cv.imread(str(f),cv.IMREAD_COLOR)
    assert image.shape==(h,w,3) and np.max(image)>18
    size=cv.resize(image,mini,interpolation=cv.INTER_AREA)
    return image,cv.cvtColor(size,cv.COLOR_BGR2GRAY)
@functools.lru_cache(maxsize=5)
def field(i,j):return dis.calc(load(i)[1],load(j)[1],None)
def residual(i,j):
    forward=field(i,j)
    inverse=field(j,i)
    mapped=cv.remap(inverse,forward+low,None,cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
    close=cv.magnitude(*cv.split(mapped+forward))
    good=cv.resize(np.clip(1.-2.11*close**2,0.,1.),(w,h))
    warp=cv.resize(forward,(w,h))*(w/mini[0])
    warp+=grid
    around=cv.remap(load(j)[0],warp,None,cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
    reference=load(i)[0]
    delta=cv.absdiff(around,reference)
    a,b,c=cv.split(delta)
    err=cv.max(cv.max(a,b),c)
    good*=cv.LUT(cv.blur(err,(5,5)),mask_area)
    good*=cv.LUT(err,mask_pixel)
    # Only the bounded residual survives the confidence gate.
    good[:3]=0.;good[-3:]=0.;good[:,:3]=0.;good[:,-3:]=0.
    frac=.59 if name in ('window','suit','gallery') else .418
    good*=frac
    return cv.subtract(around,reference,dtype=cv.CV_32F),good
def stock(i):
    img=load(i)[0]
    sumw=np.ones((h,w),np.float32)
    acc=np.zeros((h,w,3),np.float32)
    for j in (i-1,i+1):
        if j<0 or j>=count:continue
        diff,g=residual(i,j);sumw+=g
        np.clip(diff,-10.,10.,out=diff)
        cv.multiply(diff,cv.merge([g,g,g]),dst=diff);acc+=diff
    acc/=sumw[...,None]
    mae=float(cv.mean(cv.absdiff(acc,0.))[0])
    assert mae<2.5
    result=cv.add(img,acc,dtype=cv.CV_8U)
    return result,mae
def print_stock(result,i):
    # The lamp reflection, glass, visor and real instrument movement are in
    # the negative. Only the lens response is added here.
    image=cv.LUT(result,tone)
    seed=cv.resize(image,(w//4,h//4),interpolation=cv.INTER_AREA)
    light=cv.LUT(seed,energy)
    soft=cv.GaussianBlur(light,(0,0),2.136)
    wide=cv.GaussianBlur(cv.resize(light,(w//16,h//16),interpolation=cv.INTER_AREA),(0,0),6.211)
    haze=cv.resize(wide,light.shape[1::-1],interpolation=cv.INTER_LINEAR)
    veil=cv.addWeighted(soft,.58,haze,.411,0.)
    if name in ('window','gallery','pulse'):
        q=cv.GaussianBlur(light,(0,0),sigmaX=21.384,sigmaY=.82)
        veil=cv.addWeighted(veil,1.,q,.192,0.)
    veiling=.138 if name in ('gallery','pulse','registry','window') else .118
    veil=cv.resize(veil,(w,h),interpolation=cv.INTER_LINEAR)
    edge=cv.GaussianBlur(image,(5,5),.891)
    details=.172 if name=='suit' else .213
    result=cv.addWeighted(image,1.+details,edge,-details,0.)
    result=cv.addWeighted(result,1.,veil,veiling,0.)
    # Frame-dependent luminance grain. The thumbnail-sized grain is confined
    # to emulsion, it is unrelated to the noise estimator.
    noise=cv.LUT(load(i)[1],dither)
    seed=np.random.default_rng(98245+i+first)
    grain=seed.standard_normal((h//2,w//2),dtype=np.float32)
    amp=cv.resize(noise,(w//2,h//2))
    grain=cv.multiply(grain,amp)
    grain=cv.resize(grain,(w,h),interpolation=cv.INTER_LINEAR)
    grain=cv.add(grain,falloff)
    result=cv.add(result,cv.merge([grain]*3),dtype=cv.CV_8U)
    if first+i<14:
        t=(first+i+.5)/14.
        result=cv.convertScaleAbs(result,alpha=t*t*(3-2*t))
    return result
def prepare(tag,shot,live):
    global w,h,name,dim,folder,first,count,watch,mask_area,mask_pixel,dis,grid,low,mini,tone,energy,dither,falloff
    load.cache_clear();field.cache_clear()
    name=shot;watch=live
    info=m.script(name);count=info['frames'];first=info['first']
    folder=m.P/'capture'/tag/shot
    capture=m.read(folder/'setup.json')
    w,h=capture['size'];dim=f'{w}x{h}'
    assert capture['length']==count and (w,h)==(3840,2160)
    assert capture['film_gate']==[3840,2160] and capture['percentage']==100
    x=np.arange(256,dtype=np.float32)
    mask_area=np.clip((18.-x)*.089,0.,1.)
    mask_pixel=np.clip((24.-x)*.058,0.,1.)
    mini=(864,486) if w<3200 else (1008,567)
    def flowgrid(w,h):
        yy,xx=np.mgrid[0:h,0:w].astype(np.float32)
        return cv.merge([xx,yy])
    grid=flowgrid(w,h);low=flowgrid(*mini)
    dis=cv.DISOpticalFlow_create(cv.DISOPTICAL_FLOW_PRESET_FAST)
    dis.setFinestScale(0);dis.setVariationalRefinementIterations(2);dis.setPatchSize(8);dis.setPatchStride(4)
    # AgX already contains a highlight shoulder. Protect tiny lettering and black
    # shading around the casters while giving the midtones a little density.
    keys=[0,9,27,54,96,156,208,238,255]
    curves=[1.3,8.5,25.21,54.12,100.36,161.26,210.94,237.,249.]
    if name=='window':curves=[1.,8.6,27.03,54.23,98.13,159.63,207.,235.,248.]
    if name=='gallery':curves=[1.2,8.2,24.9,53.33,99.53,162.6,211.86,238.,249.]
    gray=np.interp(x,keys,curves)
    tint=np.interp(x,keys,[0,.17,1.43,1.88,1.23,0,-1.71,-1.,-.417])
    tone=np.uint8(np.clip(np.rint(np.stack((gray+tint,gray+.117*tint,gray-.7*tint),1)),0,255))[:,None,:]
    energy=np.uint8(np.clip((x-142)*1.215,0,255))
    dither=np.interp(x,[0,22,71,153,224,255],[.28,.971,1.43,1.49,1.14,.52]).astype(np.float32)
    r=(np.linspace(-1.,1.,h,dtype='f')[:,None]**2+np.linspace(-1.,1.,w,dtype='f')[None,:]**2)
    falloff=-.851*r**2
    return info,capture
def print_reel(args):
    info,setup=prepare(args.tag,args.shot,args.watch)
    if args.preview:
        for i in args.preview:
            image,mae=stock(i)
            x=print_stock(image,i)
            assert cv.imwrite(str(m.P/'tests'/f'check-{name}-{i}.jpg'),cv.resize(x,(1280,720),interpolation=cv.INTER_AREA),[1,97])
            print('QA',name,i,mae,flush=True)
        return
    out=m.target(name)
    if out.is_file():m.validate(name);return
    tmp=out.with_suffix('.writing.mp4')
    assert not tmp.exists()
    t=time.monotonic();m.disk(m.REELS)
    vec=['ffmpeg','-nostdin','-xerror','-v','error','-n','-f','rawvideo','-s:v',dim,'-r','24','-pix_fmt','bgr24','-i','pipe:0',
          '-an','-map_metadata','-1','-movflags','+faststart+write_colr','-color_range','tv','-color_primaries','bt709',
          '-colorspace','bt709','-color_trc','bt709','-vf','scale=iw:ih:out_color_matrix=bt709:in_range=full:out_range=tv:flags=accurate_rnd+full_chroma_int,format=yuv420p,setparams=range=tv:color_primaries=bt709:color_trc=bt709:colorspace=bt709',
          '-filter_threads','2','-c:v','libx264','-profile:v','high','-level:v','5.1','-preset','fast','-tune','film',
          '-crf',str(args.crf),'-maxrate','76M','-bufsize','114M','-refs','4','-g','96','-threads:v',str(args.threads),
          '-x264-params','aq-mode=3:aq-strength=0.86:qcomp=0.66:colorprim=bt709:transfer=bt709:colormatrix=bt709',
          '-video_track_timescale','24000',tmp]
    measures=[];negative=hashlib.sha256()
    with sp.Popen(vec,stdin=sp.PIPE) as process:
        try:
            for i in range(count):
                image,mae=stock(i)
                negative.update(load(i)[0])
                display=print_stock(image,i)
                size=process.stdin.write(memoryview(display))
                assert size==w*h*3
                measures.append(mae)
                if i%18==0:print('SCAN',name,i,round(mae,3),round(time.monotonic()-t,2),flush=True)
            process.stdin.close()
            assert process.wait(timeout=120)==0
        finally:
            if process.poll() is None:process.terminate()
    m.c.verify(tmp,count)
    record=dict(info,tag=args.tag,sha256=m.sha(tmp),size=tmp.stat().st_size,
             source_sha256=negative.hexdigest(),native_size=setup['size'],source_format='concatenated BGR8 path traces',gate_percent=setup['percentage'],spatial_resize=False,
             renderer='Cycles '+setup['version'],samples=setup['spp'],exposures=count,
             denoiser=setup['denoiser'],shutter=setup['shutter'],filter_max_mean_residual=max(measures),
             encoder=dict(crf=args.crf,preset='fast',threads=args.threads),seconds=round(time.monotonic()-t,2))
    tmp.rename(out);m.write(out.with_suffix('.json'),record)
    print('PRINTED',name,record['seconds'],record['size'],flush=True)
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('tag')
    ap.add_argument('shot',choices=m.INSERTS)
    ap.add_argument('--crf',type=float,default=13.)
    ap.add_argument('--threads',type=int,default=4)
    ap.add_argument('--watch',action='store_true')
    ap.add_argument('--preview',nargs='+',type=int)
    print_reel(ap.parse_args())
