"""Parallel screen / emitter lighting transform for the final long lenses.
Run from the project root after regenerating Plunge.cs.
"""
from pathlib import Path
import re,math, json, argparse,sys
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'navigation'))
from infall import arrival,r0,a,a2,seconds,horizon,frame,THETA,source,lapse,MAXR
from scipy.integrate import quad
def tortoise(r):
    m=2-horizon
    return r+(horizon*math.log(r-horizon)-m*math.log(r-m))/(horizon-1)

def generate(target,check):
    text=Path('Assets/Solar/Deep/Plunge.cs').read_text(encoding='utf-8-sig')
    knots=re.findall(r'new Vector4\(([^)]*)\)',text)[1:-1]
    assert len(knots)==161
    data=[];reports=[]
    for i,k in enumerate(knots):
        x,y,shift,r=[float(t.strip('f')) for t in k.split(',')]
        state,sol=arrival(r,[x*r0,y*r0],bundle=True)
        assert abs(state['g']-shift)<1.e-6 and max(abs(state['x']-x),abs(state['y']-y))<1.e-6
        beam=state['beam']
        m=np.array(beam['local_from_camera'])
        shear=np.array(beam['image_shear'])
        assert abs(np.linalg.det(m)-1.)<1e-7 and abs(np.linalg.det(np.eye(3)+shear)-1)<1e-8
        if i==0:
            t0=state['retarded_arrival']
            loc0=tortoise(r0)
        scene_time=state['source_time']-t0+loc0-tortoise(r)
        phi=state['phi']-frame*state['retarded_arrival']
        packed=np.zeros((6,4),'<f')
        packed[:3,:3]=m
        packed[3:,:3]=shear
        packed[:,3]=[r,beam['aberration'],scene_time,phi,shift,i/160.]
        data.append(packed)
        reports.append(dict(r=r,arrival=state['retarded_arrival']-t0,g=shift,
            screen=beam['screen_residual'],step=beam['step_error'],
            linear_ratio=max(beam['radii'])/min(beam['radii'])))
    z=math.cos(THETA)
    tau=seconds*quad(lambda r:(r*r+a2*z*z)/math.sqrt(2*r*(r*r+a2)),horizon,MAXR,epsabs=1e-12)[0]
    # Proper time is regular on the falling clock. The external arrival
    # time is not used to infer a finite final crossing frame.
    inward=seconds*quad(lambda r:(r*r+a2*z*z)/math.sqrt(2*r*(r*r+a2)),horizon,2.08,epsabs=1e-12)[0]
    summary=dict(observations=len(data),max_step_error=max(row['step'] for row in reports),
        max_null_screen_residual=max(row['screen'] for row in reports),
        max_semiaxis_ratio=max(row['linear_ratio'] for row in reports),outer_horizon_M=horizon,
        seconds_aboard_to_horizon=tau,seconds_aboard_after_last_visible_epoch=inward,
        reception_seconds_to_last_plate=reports[-1]['arrival']*seconds*lapse)
    assert np.all(np.isfinite(data))
    with target.open('xb') as f:np.asarray(data,dtype='<f').tofile(f)
    check.write_text(json.dumps(dict(summary=summary,samples=reports),indent=2),encoding='utf8')
    print(summary)
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('table',type=Path)
    parser.add_argument('audit',type=Path)
    args=parser.parse_args()
    generate(args.table,args.audit)
