"""Measure the opening below the departing ship from the adapter camera.

Identify a continuous dark gap at the base of the camera image. Compare
it with the intersection of the rendered mesh and the plane through the
camera at column 660. No optical observations drive the mesh projection.
"""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import subprocess as sp
from tempfile import TemporaryDirectory
import numpy as np

HERE=Path(__file__).resolve().parent
TABLE=HERE.parents[2]/'docs/dark/evidence/physics/launch.csv'
START=1353
FIRST,LAST=1413,1457
SIZE=1280,720


def sha(file):
    with file.open('rb')as f:return hashlib.file_digest(f,'sha256').hexdigest()


def observe(path,whole):
    n=LAST-START+1
    cmd=['ffmpeg','-v','error','-xerror','-nostdin','-threads','2']
    if whole:cmd+=['-ss',str(START/24)]
    cmd+=['-i',path,'-map','0:v:0','-filter_threads','1','-fps_mode','passthrough','-frames:v',n,
          '-vf','scale=1280:720:flags=area,format=gray','-f','rawvideo','pipe:1']
    readings=[]
    with sp.Popen(list(map(str,cmd)),stdout=sp.PIPE,creationflags=sp.CREATE_NO_WINDOW|sp.BELOW_NORMAL_PRIORITY_CLASS)as p:
        try:
            for f in range(START,LAST+1):
                image=np.frombuffer(p.stdout.read(1280*720),np.uint8).reshape(720,1280)
                if f<FIRST:continue
                # The clamp arms sit on either side. Only the fixed centre
                # strip between them is sampled. Ignore dark metal higher up.
                luminance=np.median(image[:,653:668],axis=1)
                edges=np.diff(np.r_[False,luminance<27,False].astype(np.int8))
                segments=[(int(a),int(b)) for a,b in zip(np.flatnonzero(edges==1),np.flatnonzero(edges==-1),strict=True)
                          if 160<a and 628<=b<=667]
                if not segments:raise ValueError(('No gap ending at the adapter',f))
                a,b=max(segments,key=lambda z:z[1]-z[0])
                readings.append(dict(frame=f,upper_boundary=a,lower_boundary=b,measured_px=b-a))
            if p.stdout.read(1) or p.wait(timeout=30):raise ValueError('Decoder error')
        finally:
            if p.poll() is None:p.terminate()
    return readings


def project(maps,scratch):
    with TemporaryDirectory(dir=scratch,prefix='adapter-')as tmp:
        output=Path(tmp)/'edges.csv'
        sp.run(['pwsh','-NoProfile','-File',HERE/'Test-Exposure.ps1','-Maps',maps.resolve(),
                '-Shutter',TABLE,'-Export',output,'-AdapterCamera'],check=True)
        with output.open(encoding='utf-8-sig',newline='')as f:rows=list(csv.DictReader(f))
    if len(rows)!=5*(LAST-FIRST+1):raise ValueError('Incorrect exposure count')
    return rows


def compare(measured,reference):
    with TABLE.open(encoding='utf-8-sig',newline='')as f:flight=list(csv.DictReader(f))
    if len(measured)!=LAST-FIRST+1:raise ValueError('Unexpected image count')
    def num(x):return round(float(x),6)
    for i,reading in enumerate(measured):
        frame=i+FIRST
        block=reference[5*i:5*i+5]
        if reading['frame']!=frame or any(int(s['frame'])!=frame or int(s['sample'])!=j for j,s in enumerate(block)):
            raise ValueError('Non-consecutive images')
        center=block[2]
        if abs(float(center['mission_s'])-float(flight[frame]['flight_s']))>1e-7:
            raise ValueError('Different mission clock')
        space=[float(s['adapter_edge'])-float(s['ship_edge'])for s in block]
        if not np.isfinite(space).all():raise ValueError('Invalid projected height')
        reading.update(model_px=num(space[2]),low_px=num(min(space)),high_px=num(max(space)),
                       travel_m=num(center['axial_m']),difference_px=num(reading['measured_px']-space[2]))
    areas=np.array([s['measured_px']for s in measured])
    delta=np.array([s['difference_px']for s in measured])
    mount=[s['lower_boundary']for s in measured]
    report=dict(shot=10,first_frame=FIRST,last_frame=LAST,display_size=SIZE,
        columns_inclusive=[653,667],strip_luma_below=27,ending_row_range=[628,667],
        note='Count dark rows above the adapter in a fixed vertical strip. Compare with mesh outlines at column 660. Axial displacement is in the upper-stage frame. Its units differ from the visible gap.',
        table_sha256=sha(TABLE),exposures=len(reference),pictures=len(measured),adapter_y_range=[min(mount),max(mount)],
        observed_px=[int(areas[0]),int(areas[-1])],
        axial_m=[measured[0]['travel_m'],measured[-1]['travel_m']],
        median_error_px=num(np.median(abs(delta))),max_error_px=num(np.max(abs(delta))),
        rms_error_px=num(np.sqrt(np.mean(delta**2))),shutter_span_px=num(max(s['high_px']-s['low_px'] for s in measured)))
    print({k:v for k,v in report.items()if k not in ('note','table_sha256')},flush=True)
    if (areas[0]>32 or areas[-1]<395 or max(mount)-min(mount)>4 or
        report['max_error_px']>14 or report['rms_error_px']>8 or np.min(np.diff(areas))<-3):
        raise ValueError('Review the separation image')
    return dict(**report,rows=measured)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    mode=cli.add_mutually_exclusive_group(required=True)
    mode.add_argument('--take',type=Path)
    mode.add_argument('--movie',type=Path)
    cli.add_argument('--maps',type=Path,required=True)
    cli.add_argument('--scratch',type=Path)
    cli.add_argument('--report',type=Path)
    args=cli.parse_args()
    if args.report and (args.report.exists()or not args.movie):cli.error('New report and final movie required')
    result=compare(observe(args.movie or args.take,bool(args.movie)),project(args.maps,args.scratch))
    if args.report:
        result.update(movie_sha256=sha(args.movie))
        with args.report.open('x',encoding='utf8',newline='\n')as f:
            json.dump(result,f,allow_nan=False,indent=2)
            f.write('\n')
