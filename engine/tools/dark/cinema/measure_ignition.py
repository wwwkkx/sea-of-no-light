"""Verify timing in the fixed under-platform camera, without compositing.

Read shot three, identify changes in the picture first, then join the independent
CSV at shutter centre. Encoded picture levels describe the output only. They
are neither irradiance, water mass nor temperature.
"""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import subprocess as sp

import numpy as np

FIRST=243
COUNT=60
W,H=960,540
TABLE=Path(__file__).resolve().parents[3]/'docs/dark/evidence/physics/launch.csv'
# Normalised left, top, right and bottom. All frames use identical boxes.
FIELD=(.35,.47,.65,.84)
PIER=(.13,.47,.23,.84)


def digest(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()


def patch(image,box):
    x,y,r,b=box
    return image[round(y*H):round(b*H),round(x*W):round(r*W)]


def measure(path,full):
    args=['ffmpeg','-nostdin','-v','error','-xerror','-threads','2']
    if full:args.extend(['-ss',str(FIRST/24)])
    args+=['-i',path,'-map','0:v:0','-frames:v',str(COUNT),'-fps_mode','passthrough',
           '-filter_threads','1','-vf',f'scale={W}:{H}:flags=area',
           '-pix_fmt','rgb24','-f','rawvideo','pipe:1']
    flags=sp.CREATE_NO_WINDOW|sp.BELOW_NORMAL_PRIORITY_CLASS
    rows=[]
    previous=None
    with sp.Popen(args,stdout=sp.PIPE,creationflags=flags) as p:
        try:
            for i in range(COUNT):
                rgb=np.frombuffer(p.stdout.read(W*H*3),np.uint8).reshape(H,W,3).astype('f')
                levels=.2126*rgb[:,:,0]+.7152*rgb[:,:,1]+.0722*rgb[:,:,2]
                f=patch(levels,FIELD)
                out=dict(frame=FIRST+i,field=round(float(f.mean()),5),
                    bright_percent=round(100*float((f>215).mean()),5),
                    pier=round(float(patch(levels,PIER).mean()),5))
                if previous is not None:
                    diff=np.abs(levels-previous)
                    out.update(field_diff=round(float(patch(diff,FIELD).mean()),5),
                        pier_diff=round(float(patch(diff,PIER).mean()),5))
                previous=levels
                rows.append(out)
            if p.stdout.read(1) or p.wait(timeout=20):raise ValueError('Unexpected image count')
        finally:
            if p.poll() is None:p.terminate()
    return rows


def first_run(values,count=3):
    for i in range(len(values)-count+1):
        if all(values[i:i+count]):return FIRST+i
    return None


def analyse(rows):
    base=rows[:7]
    initial=np.mean([r['field'] for r in base])
    step=first_run([r['field']>=initial+15 for r in rows])
    white=first_run([r['bright_percent']>=5 for r in rows])
    with TABLE.open(encoding='utf-8',newline='')as f:
        table=list(csv.DictReader(f))
    for row in rows:
        ref=table[row['frame']]
        if int(ref['frame'])!=row['frame']:raise ValueError('Incorrect row order')
        for col in ('flight_s','feed_kg_s','evaporating_kg_s','booster','inner','outer_even','outer_odd','cradle_N'):
            row[col]=float(ref[col])
    engine=first_run([r['booster']>0 for r in rows])
    release=first_run([r['cradle_N']==0 for r in rows])
    def mean(chunk,col):
        return round(float(np.mean([s[col]for s in chunk])),5)
    summary=dict(camera='Fixed under-platform camera, shot 3',frame_window=[FIRST,FIRST+COUNT-1],
        size=[W,H],field=FIELD,pier=PIER,basis='0..255 display-code luma, fixed regions, no stabilisation',
        initial_field=round(float(initial),5),initial_field_motion=mean(base[1:],'field_diff'),
        initial_pier_motion=mean(base[1:],'pier_diff'),final_field=mean(rows[-7:],'field'),
        final_bright_percent=mean(rows[-7:],'bright_percent'),
        initial_feed_kg_s=mean(base,'feed_kg_s'),first_command=engine,first_rise_15=step,
        first_bright_area_5pct=white,first_unsupported=release)
    print(summary,flush=True)
    if any(r['feed_kg_s']<=0 or r['booster']!=0 for r in base):
        raise ValueError('Missing flow before ignition')
    if None in (step,white,engine,release) or not engine<=step<=white<release:
        raise ValueError('Inspect the order of the visible ignition, thrust command and release')
    if min(r.get('field_diff',1) for r in rows)<=.05:
        raise ValueError('Near-duplicate field')
    return summary


if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    group=ap.add_mutually_exclusive_group(required=True)
    group.add_argument('--movie',type=Path)
    group.add_argument('--take',type=Path)
    ap.add_argument('--report',type=Path)
    args=ap.parse_args()
    if args.report and (not args.movie or args.report.exists()):ap.error('New report and final movie required')
    rows=measure(args.movie or args.take,bool(args.movie))
    data=analyse(rows)
    if args.report:
        data.update(movie_sha256=digest(args.movie),table_sha256=digest(TABLE),rows=rows)
        with args.report.open('x',encoding='utf-8',newline='\n') as f:
            json.dump(data,f,allow_nan=False,indent=2)
            f.write('\n')
