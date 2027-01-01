"""Remove stochastic path noise from a fully ray-traced camera move.
A real reference frame exists at every exposure. Neighbours only estimate
the zero-mean noise residual. No generated frames and no retiming.
"""
import cv2 as cv,numpy as np
from pathlib import Path
import os,time,json,functools,sys
cv.setNumThreads(2)
P=Path(os.environ['SOL_FEATURE'])
src=P/'capture'/'tailor02'/'suit'
out=P/'sewing'/'finish'
out.mkdir(exist_ok=True,parents=True)
gridx,gridy=np.meshgrid(np.arange(2560,dtype='f'),np.arange(1440,dtype='f'))
tile=(960,540)
def optical():
    engine=cv.DISOpticalFlow_create(cv.DISOPTICAL_FLOW_PRESET_FAST)
    engine.setFinestScale(0)
    engine.setVariationalRefinementIterations(2)
    engine.setPatchSize(8)
    engine.setPatchStride(4)
    return engine
dis=optical()
@functools.lru_cache(maxsize=4)
def load(index):
    path=src/f'suit-{index:04d}.png'
    img=cv.imread(str(path))
    assert img is not None and img.shape==(1440,2560,3)
    gray=cv.cvtColor(img,cv.COLOR_BGR2GRAY)
    small=cv.resize(gray,tile,interpolation=cv.INTER_AREA)
    return img,gray,small
@functools.lru_cache(maxsize=5)
def flow(i,j):
    return dis.calc(load(i)[2],load(j)[2],None)
def adjacent(i,j):
    img,y,small=load(i)
    a=flow(i,j);b=flow(j,i)
    gy,gx=np.indices(a.shape[:2],np.float32)
    inv=cv.remap(b,a[:,:,0]+gx,a[:,:,1]+gy,cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
    closure=cv.magnitude(*(cv.split(a+inv)))
    shift=cv.resize(a,(2560,1440),interpolation=cv.INTER_LINEAR)*(2560./tile[0])
    tx=gridx+shift[:,:,0];ty=gridy+shift[:,:,1]
    pred=cv.remap(load(j)[0],tx,ty,cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
    delta=cv.absdiff(pred,img)
    # Reject disocclusions, velocity discontinuities and moving highlights.
    w=cv.resize(np.maximum(0.,1.-1.95*closure**2),(2560,1440),interpolation=cv.INTER_LINEAR)
    w[(tx<.5)|(tx>2558.5)|(ty<.5)|(ty>1438.5)]=0
    maxerr=cv.max(cv.max(delta[:,:,0],delta[:,:,1]),delta[:,:,2])
    neighborhood=cv.blur(maxerr,(5,5))
    w*=np.clip((17.-neighborhood)*.087,0.,1.)
    w*=np.clip((23.-maxerr)*.061,0.,1.)
    return pred,w
def clean(i):
    img,y,small=load(i)
    den=np.zeros_like(y,np.float32)
    residual=np.zeros_like(img,np.float32)
    for j in [i-1,i+1]:
        if 0<=j<186:
            adj,w=adjacent(i,j)
            # At most 55% contribution from the two neighbours together.
            w*=.61
            for k in range(3):
                d=adj[:,:,k].astype('f')-img[:,:,k]
                residual[:,:,k]+=np.clip(d,-11.,11.)*w
            den+=w
    corr=residual/(1.+den[:,:,None])
    diff=np.mean(np.abs(corr))
    result=np.clip(np.rint(corr+img),0,255).astype('u1')
    return result,round(float(diff),4),round(float(np.mean(den/(1.+den))),4)
def run(a,b):
    t=time.perf_counter()
    for i in range(a,b):
        dst=out/f'suit-{i:04d}.png'
        if dst.is_file():
            assert cv.imread(str(dst)).shape==(1440,2560,3)
            continue
        if (out/'HOLD').exists():break
        if not (src/f'suit-{min(i+2,185):04d}.png').exists():break
        result,mae,k=clean(i)
        assert mae<3.,(i,mae)
        tmp=out/f'pending-{i:04d}.png'
        assert cv.imwrite(str(tmp),result,[cv.IMWRITE_PNG_COMPRESSION,0])
        tmp.rename(dst)
        print(i,mae,k,round(time.perf_counter()-t,2),flush=True)
if __name__=='__main__':run(int(sys.argv[1]),int(sys.argv[2]))
