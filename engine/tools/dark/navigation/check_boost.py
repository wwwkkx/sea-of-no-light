"""Validate comoving optics with 1D aberration and Doppler equations."""
from pathlib import Path
import argparse
import hashlib
import json

import numpy as np


def check(path, output=None):
    data = np.fromfile(path, '<f4').reshape(3, 128, 128)
    assert np.all(np.isfinite(data))
    ix, iy = np.meshgrid(np.arange(128), np.arange(128))
    x, y = (ix-63.5)/64, (iy-64.)/64
    camera = np.array([x, 1.74*y, .35+x*y])
    axis = np.array([x*0+.54, .81*y, x*0-.571])
    mu = np.sum(camera*axis, axis=0)/(np.linalg.norm(camera, axis=0)*np.linalg.norm(axis, axis=0))
    beta = np.where((ix%3)==0, .3362326079597373, .84*(y+1)*.5)
    doppler = np.sqrt(1-beta**2)/(1-beta*mu)
    view = (mu-beta)/(1-beta*mu)
    shader = Path(__file__).resolve().parents[3]/'Assets/Solar/Deep/Aberration.hlsl'
    receipt = dict(dispatch='D3D11 compute, 128 x 128 x 3, optimized SM5',
                   shader_sha256=hashlib.sha256(shader.read_bytes()).hexdigest(), rays=mu.size,
                   player_beta_samples=int(((ix%3)==0).sum()),
                   max_doppler_error=float(np.max(abs(data[0]-doppler))),
                   max_cosine_error=float(np.max(abs(data[1]-view))),
                   max_return_error=float(data[2].max()))
    assert max(v for k,v in receipt.items() if k.startswith('max_'))<.00002
    print(json.dumps(receipt,indent=2))
    if output:
        with output.open('x',encoding='utf-8',newline='\n') as f:
            f.write(json.dumps(receipt,indent=2)+'\n')


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('grid',type=Path)
    p.add_argument('--report',type=Path)
    a=p.parse_args()
    check(a.grid,a.report)
