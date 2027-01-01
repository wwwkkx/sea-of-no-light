"""Measure a small silhouette against Jupiter in the uninterrupted long shot.

Detect dark connected regions surrounded by bright cloud. Link only
detections in consecutive images. No tracking seeds or trajectory data.
This is a screen-space visibility check, not a measurement of orbital
geometry or proof of continuity in space outside the shot.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import subprocess as sp
from statistics import median
import cv2
import numpy as np

FIRST=2017
COUNT=583
W,H=1280,720
cv2.setNumThreads(1)
cv2.ocl.setUseOpenCL(False)


def spots(levels):
    _,labels,regions,centres=cv2.connectedComponentsWithStats((levels<73).astype(np.uint8))
    for i,(x,y,w,h,area) in enumerate(regions[1:],start=1):
        if not (14<=w<=40 and 18<=h<=43 and .14*w*h<=area<=.68*w*h):continue
        if not (6<x<W-w-6 and 6<y<H-h-6):continue
        outer=levels[y-6:y+h+6,x-6:x+w+6]
        edges=np.concatenate((outer[0,:],outer[-1,:],outer[1:-1,0],outer[1:-1,-1]))
        inside=levels[y:y+h,x:x+w][labels[y:y+h,x:x+w]==i]
        # Do not call a dark pixel in space the spacecraft. In particular,
        # exclude the limb, terminator and locations with weak contrast.
        contrast=float(edges.mean()-inside.mean())
        if float(edges.mean())>=108 and (edges<73).mean()<.06 and contrast>=76:
            yield dict(x=round(float(centres[i][0]),3),y=round(float(centres[i][1]),3),
                       width=int(w),height=int(h),pixels=int(area),contrast=round(contrast,3))


def follow(cases):
    active=[]
    best=[]
    for frame,regions in enumerate(cases,FIRST):
        now=[]
        for region in regions:
            def close(path):
                a=path[-1]
                return math.hypot(a['x']-region['x'],a['y']-region['y'])<=7
            previous=max((a for a in active if close(a)),key=len,default=[])
            path=previous+[dict(frame=frame,**region)]
            now.append(path)
            if len(path)>len(best):best=path
        active=now
    return best


def measure(path,whole):
    opts=['ffmpeg','-nostdin','-v','error','-xerror','-threads','2']
    if whole:opts+=['-ss',str(FIRST/24)]
    opts+=['-i',path,'-map','0:v:0','-frames:v',str(COUNT),'-fps_mode','passthrough',
           '-filter_threads','1','-vf',f'scale={W}:{H}:flags=area,format=gray',
           '-f','rawvideo','pipe:1']
    observations=[]
    with sp.Popen(opts,stdout=sp.PIPE,creationflags=sp.CREATE_NO_WINDOW|sp.BELOW_NORMAL_PRIORITY_CLASS) as p:
        try:
            for _ in range(COUNT):
                level=np.frombuffer(p.stdout.read(W*H),np.uint8).reshape(H,W)
                observations.append(list(spots(level)))
            if p.stdout.read(1) or p.wait(timeout=30):raise ValueError('Unexpected number of frames')
        finally:
            if p.poll() is None:p.terminate()
    track=follow(observations)
    if not track:raise ValueError('Review silhouette against clouds')
    a,b=track[0],track[-1]
    result=dict(shot=16,display_size=[W,H],inspected=COUNT,shot_duration_s=round(COUNT/24,6),
        note='Longest unbroken streak of detections on the bright disc. Excludes the darker approach and exit. Apparent size only.',
        first_frame=a['frame'],last_frame=b['frame'],detections=len(track),span_s=round(len(track)/24,6),
        median_width_px=median(t['width']for t in track),median_height_px=median(t['height']for t in track),
        median_percent_width=round(100*median(t['width']for t in track)/W,4),
        dx_px=round(b['x']-a['x'],3),dy_px=round(b['y']-a['y'],3))
    print(result,flush=True)
    if len(track)<120 or result['dx_px']<80:
        raise ValueError('Inspect the transit by eye')
    return dict(**result,track=track)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    mode=cli.add_mutually_exclusive_group(required=True)
    mode.add_argument('--movie',type=Path)
    mode.add_argument('--take',type=Path)
    cli.add_argument('--report',type=Path)
    args=cli.parse_args()
    if args.report and (args.report.exists() or not args.movie):cli.error('New report and final movie required')
    data=measure(args.movie or args.take,bool(args.movie))
    if args.report:
        with args.movie.open('rb')as f:data.update(movie_sha256=hashlib.file_digest(f,'sha256').hexdigest())
        with args.report.open('x',encoding='utf8',newline='\n')as f:
            json.dump(data,f,allow_nan=False,indent=2)
            f.write('\n')
