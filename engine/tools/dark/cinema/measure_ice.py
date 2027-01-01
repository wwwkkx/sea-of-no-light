"""Measure differential parallax in the fixed-attitude parts of the ice flight.

Use the independently reconstructed object positions and the flight table to
predict image displacements. Compare to a single fitted planar background.
No tracking results are fed back to the renderer or trajectory.
"""
from pathlib import Path
import argparse
import csv
import json
import math
import io
import subprocess as sp
import hashlib
import numpy as np
import cv2

cv2.setNumThreads(1)
cv2.ocl.setUseOpenCL(False)
W,H=1280,720
HALF=np.array([W,H])*.5-.5
F=.5*H/math.tan(math.radians(32))
BASE=3173
COUNT=484

def read_cloud(path):
    replay=sp.check_output(['pwsh','-NoProfile','-File',path],text=True,encoding='utf8')
    audit,lines=replay.split('\n',1)
    retry,tests,minimum,corridor=audit.split(',')
    cloud=np.loadtxt(io.StringIO(lines),delimiter=',')
    if cloud.shape!=(4333,6) or int(tests)!=len(cloud)*(len(cloud)-1)//2:
        raise ValueError('Unexpected population')
    return cloud,dict(objects=len(cloud),relocations=int(retry),all_pairs=int(tests),
        smallest_pair_gap_m=float(minimum),distance_from_route_m=float(corridor))

def rotations(x,y,z):
    x,y,z=np.radians([x,y,z])
    cx,cy,cz=np.cos([x,y,z])
    sx,sy,sz=np.sin([x,y,z])
    ry=[[cy,0,sy],[0,1,0],[-sy,0,cy]]
    rx=[[1,0,0],[0,cx,-sx],[0,sx,cx]]
    rz=[[cz,-sz,0],[sz,cz,0],[0,0,1]]
    return np.array(ry)@rx@rz

def project(pts,i,metres):
    # Only the two constant attitude sections. Each has its own orientation.
    u=(i+.5)/COUNT
    if .137<u<.89:raise ValueError('Attitude changes inside this section')
    end=int(u>=.89)
    R=rotations(-5,4+156*end,-7+18*end)
    z=117-21*end
    rel=z*np.array([(-.152+.256*end)*H/F,(-.065+.144*end)*H/F,1])
    v=R@rel
    origin=np.array([0,0,metres])-v*min(1,61/np.linalg.norm(v[:2]))
    p=(pts-origin)@R
    return HALF+p[:,:2]/p[:,2,None]*[F,-F],p[:,2]

def decode(path,whole,lo,hi):
    opt=['ffmpeg','-nostdin','-xerror','-v','error','-threads','2',
          '-ss',format((lo+(BASE if whole else 0))/24,'.10f'),'-i',path,
          '-map','0:v:0','-frames:v',str(hi-lo+1),'-filter_threads','1',
          '-fps_mode','passthrough','-vf',f'scale={W}:{H}:flags=area,format=gray','-f','rawvideo','pipe:1']
    images=np.frombuffer(sp.check_output(opt,creationflags=sp.CREATE_NO_WINDOW|
                       sp.BELOW_NORMAL_PRIORITY_CLASS),np.uint8).reshape(hi-lo+1,H,W)
    return images

def traces(images):
    def follow(a,b,p):
        return cv2.calcOpticalFlowPyrLK(a,b,p,None,winSize=(17,17),maxLevel=4,
            criteria=(cv2.TERM_CRITERIA_EPS|cv2.TERM_CRITERIA_COUNT,35,.01))
    first=cv2.goodFeaturesToTrack(images[0],1600,.002,5,blockSize=4).reshape(-1,2)
    points=first.copy()
    active=np.ones(len(first),dtype=bool)
    for s,t in zip(images,images[1:]):
        forward,ok,_=follow(s,t,points)
        back,reverse,_=follow(t,s,forward)
        active&=ok[:,0].astype(bool)&reverse[:,0].astype(bool)
        active&=np.linalg.norm(points-back,axis=1)<.75
        active&=(forward[:,0]>9)&(forward[:,0]<W-9)&(forward[:,1]>9)&(forward[:,1]<H-9)
        points=forward
    return first[active].astype(float),points[active].astype(float)

def compare(images,cloud,travel,lo,hi):
    a,b=traces(images)
    xy,z=project(cloud[:,2:5],lo,travel[lo])
    uv,w=project(cloud[:,2:5],hi,travel[hi])
    bound=cloud[:,5]
    radius=bound*F/np.maximum(z,1.)
    visible=(z>bound)&(w>bound)&(radius>4)&(xy[:,0]>0)&(xy[:,0]<W)&(xy[:,1]>0)&(xy[:,1]<H)
    ids=np.flatnonzero(visible)
    d=np.linalg.norm(a[:,None]-xy[ids][None],axis=2)/radius[ids][None]
    # Angular gate uses only the first frame and radius, never flow residuals.
    near=d.argmin(axis=1)
    keep=np.min(d,axis=1)<.66
    group=ids[near]
    craft=HALF+[H*(.104 if lo>400 else -.152),-H*(.079 if lo>400 else -.065)]
    keep&=np.linalg.norm(a-craft,axis=1)>108
    rows=[]
    for k in np.unique(group[keep]):
        ix=keep&(group==k)
        if np.sum(ix)<2:continue
        u,v=a[ix],b[ix]
        pred=uv[k]+(u-xy[k])*z[k]/w[k]
        obs=np.median(v-u,axis=0)
        point=np.median(u,axis=0)
        delta=np.median(pred-u,axis=0)
        rows.append((int(k),int(np.sum(ix)),float(z[k]),point,obs,delta))
    return rows

def stat(values):
    a=np.array(values)
    return dict(median_px=float(np.median(a)),rms_px=float(np.sqrt(np.mean(a*a))),
                p90_px=float(np.percentile(a,90)),maximum_px=float(np.max(a)))

def plane(rows):
    # An arbitrary common projective transform has eight free parameters.
    # Fit using both endpoints, all groups, no outlier rejection. The
    # depth model has no endpoint fit. Both see the same starting features.
    a,b,c=(np.array([r[k]for r in rows]) for k in (3,4,5))
    matrix,_=cv2.findHomography(a,a+b,method=0)
    if matrix is None or not np.isfinite(matrix).all():raise ValueError('Single-plane fit')
    fitted=cv2.perspectiveTransform(a[None],matrix)[0]-a
    return c-b,fitted-b

def sha(p):
    with p.open('rb')as f:return hashlib.file_digest(f,'sha256').hexdigest()

def measure(path,whole,table,script,log=None):
    cloud,world=read_cloud(script)
    if abs(world['distance_from_route_m']-145.05)>.01 or world['relocations']!=265:
        raise ValueError('Check seeded placements against the capture')
    if log is not None:
        raw=log.read_text(encoding='utf8',errors='replace').splitlines()
        markers=['SOL_CORRIDOR separated=true relocations='+str(world['relocations']),
            'SOL_ROCKS id=-4 objects=4333 inputTriangles=905916 clearanceLowerBoundM='+format(world['distance_from_route_m'],'.2f')]
        if not all(x in raw for x in markers):raise ValueError('Check engine placement')
        world['capture_markers']=markers
    with table.open(encoding='utf-8-sig')as f:
        travel={int(r['frame'])-BASE:1000*float(r['two'])for r in csv.DictReader(f) if r['shot']=='20'}
    if sorted(travel)!=list(range(COUNT)):raise ValueError('Bad flight table')
    result=[]
    for label,start,stop in [('approach',0,60),('recession',433,483)]:
        segment=decode(path,whole,start,stop)
        records=[]
        for lo in range(start,stop,10):
            hi=lo+10
            rows=compare(segment[lo-start:hi-start+1],cloud,travel,lo,hi)
            if len(rows)<9:raise ValueError('Too few feature groups at '+str(lo))
            de,pe=plane(rows)
            for (index,n,z,point,obs,expected),err,alt in zip(rows,de,pe):
                records.append(dict(frame=BASE+lo,rock=index,features=n,axial_depth_m=round(z,3),
                    centre_of_features_px=point.round(3).tolist(),flow_px=obs.round(3).tolist(),
                    depth_flow_px=expected.round(3).tolist(),depth_error_px=float(np.linalg.norm(err)),
                    plane_error_px=float(np.linalg.norm(alt))))
        del segment
        d=np.array([a['depth_error_px']for a in records])
        p=np.array([a['plane_error_px']for a in records])
        stats=dict(direction=label,start=BASE+start,end=BASE+stop,groups=len(d),ten_frame_intervals=(stop-start)//10,
            distinct_assigned_rocks=len(set(r['rock']for r in records)),depth=stat(d),plane=stat(p),
            smaller_depth_error=int(np.sum(d<p)))
        print(label,len(records),'groups',stats['smaller_depth_error'],'smaller errors',
              'median depth/plane %.3f / %.3f px'%(np.median(d),np.median(p)),
              'rms %.3f / %.3f px'%(stats['depth']['rms_px'],stats['plane']['rms_px']))
        if not np.isfinite(d+p).all() or not (np.median(d)<np.median(p) and np.mean(d<p)>.5):
            raise ValueError('Check parallax in '+label)
        result.append(dict(**stats,measurements=records))
    return dict(movie_sha256=sha(path),whole_mp4=whole,flight_csv_sha256=sha(table),replay_sha256=sha(script),
        screen_px=[W,H],vertical_fov_deg=64,depth_rule='Each feature assigned the camera-axis depth of its estimated ice centre.',
        caveats='Static centres. Spin, relief, partially hidden silhouettes and incorrect assignments affect residuals. Repeated features are not independent observations.',
        baseline='Single homography per ten-frame interval, least squares over all two-dimensional group medians.',
        passage=world,directions=result)

if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--movie',required=True,type=Path)
    ap.add_argument('--report',type=Path)
    ap.add_argument('--capture-log',type=Path,help='Optional log from the 19-debris capture')
    options=ap.parse_args()
    here=Path(__file__).resolve().parent
    data=measure(options.movie,True,here.parents[2]/'docs/dark/evidence/physics/passage.csv',
                 here/'Check-Corridor.ps1',options.capture_log)
    if options.report:
        with options.report.open('x',encoding='utf8',newline='\n') as f:
            json.dump(data,f,indent=2,allow_nan=False)
            f.write('\n')
