'''Follow the four gate projectors over a one-second interval.
The tracked lamps are the steady running lights. The emergency roof bars
and intentional warning flashes are outside every measurement aperture.
All figures are display-level Y' on a nominal 0..255 scale, not photometry.
'''
from light_check import cv,np,m,sha,write
from take import read
from pathlib import Path
import sys
def test(path,frame,centres):
    import av
    radius=12
    # Preserve full pixel coordinates and 1:1 sharpness at the subpixel probe.
    X,Y=864,1216
    frames={}
    with av.open(str(path)) as file:
        v=file.streams.video[0];v.codec_context.thread_count=3
        expect=frame-radius
        file.seek(round(expect/24/v.time_base),stream=v,backward=True,any_frame=False)
        for f in file.decode(v):
            index=int(round(float(f.time)*24))
            if index<expect:continue
            if index>frame+radius:break
            c=f.to_ndarray(format='bgr24')[Y:2120,X:3520,:]
            assert index==expect and len(c)==2120-Y
            expect+=1
            frames[index]=cv.transform(c,np.array([[.0722,.7152,.2126]],'f4'))
    assert len(frames)==2*radius+1
    local=np.float32(centres)-np.array([X,Y],dtype=np.float32)
    def reg(i,c):
        # Centre of the core with 12 px search radius. Refine the seed
        # using a background-subtracted centroid rather than the brightest pixel.
        n=np.arange(-12,13);x,y=np.meshgrid(n,n);rr=x*x+y*y
        pic=cv.getRectSubPix(frames[i],(25,25),tuple(np.float32(c)))
        a=np.maximum(pic.astype('d')-np.percentile(pic,21),0.)**2*np.exp(-rr/66)
        return np.float32(c+[np.sum(x*a)/max(1,a.sum()),np.sum(y*a)/max(1,a.sum())])
    start=np.float32([reg(frame,p) for p in local])
    rows={frame:(start,np.zeros(4))}
    arg=dict(winSize=(35,35),maxLevel=4,criteria=(3,20,.003),minEigThreshold=.0001)
    for sign in (-1,1):
        p=start
        for j in range(1,radius+1):
            i=frame+j*sign
            a,b=frames[i-sign],frames[i]
            u,ok,_=cv.calcOpticalFlowPyrLK(a,b,p,None,**arg)
            back,good,_=cv.calcOpticalFlowPyrLK(b,a,u,None,**arg)
            error=np.linalg.norm(back-p,axis=1)
            assert np.all(ok) and np.all(good) and np.all(np.isfinite(error))
            p=np.float32([reg(i,k) for k in u])
            assert np.all(p.min(axis=0)>21) and np.all(p.max(axis=0)<np.array([b.shape[1],b.shape[0]])-21)
            rows[i]=(p,error)
    x,y=np.meshgrid(np.arange(-16,17),np.arange(-16,17))
    d=x*x+y*y
    tracks=[]
    for k in range(4):
        line=[]
        for i,(xy,err) in sorted(rows.items()):
            q=xy[k];pic=cv.getRectSubPix(frames[i],(33,33),tuple(q))
            core=pic[d<25];annulus=pic[(d>=121)&(d<=256)]
            line.append([i,*np.round(q.astype(float)+[X,Y],3).tolist(),round(float(err[k]),4),
               round(float(core.mean()),3),round(float(annulus.mean()),3),round(float((core>=253).mean()),4)])
        a=np.array(line)
        highpass=a[1:-1,4]-.5*(a[:-2,4]+a[2:,4])
        tracks.append(dict(index=k,valid_samples=int((a[:,3]<.7).sum()),
            median_core_Y=round(float(np.median(a[:,4])),3),median_surround_Y=round(float(np.median(a[:,5])),3),
            median_abs_core_residual_Y=round(float(np.median(abs(highpass))),3),
            max_forward_back_px=round(float(max(a[:,3])),4),rows=line))
    return dict(sha256=sha(path),anchor_frame=frame,columns=['local_frame','x_px','y_px','tracking_error_px','core_Y','surround_Y','near_clip_fraction'],
       source='Final BT.709 reel. Five-pixel radius tracking aperture over dipped headlights, excludes roof beacons.',tracks=tracks)
if __name__=='__main__':
    meter=read(m.P/'validation/light-gate.json')
    value=test(m.target('00-threshold'),meter['local_frame'],[p['pos']for p in meter['points']])
    assert value['sha256']==meter['sha256']
    for t in value['tracks']:print({k:v for k,v in t.items() if k!='rows'})
    write(m.P/'validation/beam-sweep.json',value)
