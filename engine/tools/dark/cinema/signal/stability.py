"""A/B check on user's problem areas, using decoded frames only.
The probe is a local optical-flow tracker with reversible feature rejection.
It never touches production images. Values are diagnostic, including lighting,
camera motion, registration errors, aliasing and any specular changes.
"""
import os,sys,math,json
from pathlib import Path
import numpy as np
import av,cv2
cv2.setNumThreads(1)
root=Path(os.environ['SOL_FEATURE'])
def decode(path,start,n,roi):
    x,y,w,h=roi
    sample=[]
    with av.open(str(path)) as f:
        v=f.streams.video[0]
        v.thread_count=3
        if start>6:f.seek(int((start-.84)/24/v.time_base),stream=v)
        for frame in f.decode(v):
            i=round(frame.time*24)-start
            if i<0:continue
            if i>=n:break
            assert i==len(sample)
            p=frame.to_ndarray(format='rgb24')[3*y:3*(y+h),3*x:3*(x+w)].copy()
            sample.append(cv2.cvtColor(p,cv2.COLOR_RGB2GRAY))
    assert len(sample)==n
    return sample
def move(a,b,c,span):
    x,y=c
    mask=np.zeros_like(a);r=round(span)
    cv2.circle(mask,(round(x),round(y)),r,255,-1)
    p=cv2.goodFeaturesToTrack(a,mask=mask,maxCorners=130,qualityLevel=.004,minDistance=8,blockSize=7)
    assert p is not None
    cfg=dict(winSize=(43,43),maxLevel=3,criteria=(cv2.TERM_CRITERIA_EPS|cv2.TERM_CRITERIA_COUNT,30,.001))
    q,s1,e1=cv2.calcOpticalFlowPyrLK(a,b,p,None,**cfg)
    r,s2,e2=cv2.calcOpticalFlowPyrLK(b,a,q,None,**cfg)
    ok=(s1[:,0]==1)&(s2[:,0]==1)&(e1[:,0]<32)&(np.linalg.norm(p[:,0]-r[:,0],axis=1)<1.8)
    assert sum(ok)>4,(c,len(p),sum(ok))
    transform,inliers=cv2.estimateAffinePartial2D(p[ok],q[ok],method=cv2.RANSAC,ransacReprojThreshold=1.45,maxIters=800)
    assert transform is not None
    return np.vstack((transform,[0,0,1])),int(inliers.sum())
def measure(frames,loc,anchor,roi,detail,range_px):
    centre=3*(np.array(loc)-np.array(roi[:2]))
    H=[np.eye(3)]*len(frames);features=[]
    for sign in (-1,1):
        for i in range(anchor+sign,len(H) if sign>0 else -1,sign):
            last=H[i-sign]
            xy=(last@np.r_[centre,1])[:2]
            T,n=move(frames[i-sign],frames[i],xy,range_px*3)
            features.append(n);H[i]=T@last
    l,t,ang=detail
    s=math.sin(math.radians(ang));c=math.cos(math.radians(ang))
    mat=np.array([[c,-s,centre[0]-3*l*c+3*t*s],[s,c,centre[1]-3*l*s-3*t*c],[0.,0.,1.]])
    patches=[];trace=[]
    for im,trans in zip(frames,H):
        target=(trans@mat)[:2]
        corners=target@np.array([[0,l*6,l*6,0],[0,0,t*6,t*6],[1,1,1,1]])
        assert (corners>=0).all() and np.all(corners<np.asarray(im.shape[::-1])[:,None]-1),corners
        crop=cv2.warpAffine(im,target,(l*6,t*6),flags=cv2.WARP_INVERSE_MAP|cv2.INTER_LINEAR)
        patches.append(crop)
        trace.append((trans@np.r_[centre,1])[:2]/3)
    raw=np.stack(patches).astype('f')
    mean=raw.mean((1,2));centres=np.stack(trace)
    change=np.abs(np.diff(raw,2,axis=0))
    dr=np.linalg.norm(np.diff(centres,2,axis=0),axis=1)
    metric={'n':len(frames),'min_inliers':min(features),'mean':float(mean.mean()),
        'p95_center_accel_px':float(np.percentile(dr,95)),
        'p95_area_luma_step':float(np.percentile(np.abs(np.diff(mean)),95)),
        'max_area_luma_step':float(np.max(np.abs(np.diff(mean)))),
        'median_abs_pixel_second_diff':float(np.median(change)),
        'mean_abs_pixel_second_diff':float(change.mean()),
        'p95_abs_pixel_second_diff':float(np.percentile(change,95))}
    return {k:round(x,5) for k,x in metric.items()},patches
def track(which,source=None):
    output={}
    for i,stem,offset,start,anchor,count,roi,regions in [
        (6,'06-staging',849,22,42,43,(897,33,383,325),[
           ('stringer',(1121,227),(69,17,-16),88),
           ('service_line',(1068,301),(71,13,-7),79)]),
        (9,'09-release',1269,35,55,38,(326,216,619,470),[
           ('contact_A',(525.2,424.5),(8,2,-29),46),
           ('contact_B',(745.2,384.3),(10,3,5),45)]),
        # Same flight-side recesses seen during soft capture. Only measure
        # while both complete sample patches remain inside the camera gate.
        (13,'13-contact',1658,0,29,74,(555,0,385,720),[
           ('dock_upper',(670.0,47.5),(15,20,-10),60),
           ('dock_lower',(811.0,646.5),(14,16,-10),56)]),
        # Fixed circular yellow insert on the other ring, a control which
        # should stay quiet while the hook folds under load.
        (14,'14-capture',1776,0,29,58,(413,389,238,255),[
           ('hook_reference',(528.0,505.5),(4,3,-9),46)]),
    ]:
        if which=='old':path=Path(os.environ['SOL_OLD_FILM'])
        elif which=='print':path=Path(source);offset+=864 if i==6 else 1008
        elif which=='outbound':
            # The six-second window follows castoff. All four measured
            # negatives now precede it.
            path=Path(source);offset+=864
        else:
            from conform import source as folder
            path=folder(stem)/'take.mkv';offset=0
        frames=decode(path,start+offset,count,roi)
        for name,loc,detail,span in regions:
            row,patch=measure(frames,loc,anchor-start,roi,detail,span)
            print(which,name,row)
            output[name]=row
            strip=cv2.vconcat(patch[::3]);cv2.imwrite(str(root/'validation'/f'{which}_{name}.png'),strip)
    (root/'validation'/(which+'_stability.json')).write_text(json.dumps(output,indent=2))
if __name__=='__main__':
    for check in sys.argv[1:]:
        if check not in ('old','new'):track('print',check)
        else:track(check)
