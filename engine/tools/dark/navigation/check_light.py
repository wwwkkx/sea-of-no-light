"""Independent references for the D3D11 null characteristic probes."""
from pathlib import Path
import argparse
import hashlib
import json
import numpy as np
from scipy.special import ellipk, ellipkinc


def ellis(l, k):
    # Legendre integrals from SciPy, independent of GPU Carlson duplication.
    side = np.where(l < 0, -1., 1.)
    q = (1+l*l)*(1-k*k)
    passed = q < 1
    result = np.empty_like(q)
    side[passed] = np.sign(k[passed])
    b, angle = q[passed], np.arctan(l[passed])
    result[passed] = np.sqrt(b)*(ellipk(b)-side[passed]*ellipkinc(angle, b))
    b, r = q[~passed], l[~passed]
    angle = np.arccos(np.sqrt(b-1)/np.abs(r))
    result[~passed] = ellipk(1./b)-np.sign(k[~passed]*r)*ellipkinc(angle, 1./b)
    return result*side


def capture(x, y):
    # Solve for ALL radial turning points by locating the stationary
    # points of the separated quartic. No time integration or GPU code.
    a, r, th = .93, 90., np.radians(78.)
    s, c = np.sin(th), np.cos(th)
    sigma = r*r+a*a*c*c
    delta = r*r-2*r+a*a
    A = (r*r+a*a)**2-a*a*delta*s*s
    scale = np.sqrt(r*r+x*x+y*y)
    l = -s*np.sqrt(A/sigma)*x/scale
    energy = np.sqrt(delta*sigma/A)+2*a*r*l/A
    l = l/energy
    q = (y/scale)**2*sigma/energy**2+c*c*((l/s)**2-a*a)
    k = (l-a)**2+q
    coeff = a*a-q-l*l
    roots = 9*k*k+8*a*a*q*coeff
    limit = 1/(1+np.sqrt(1-a*a))
    def potential(u):
        return (1+(a*a-a*l)*u*u)**2 - k*u*u*(1-2*u+a*a*u*u)
    minimum = np.minimum(potential(1/r), potential(limit))
    for factor in [-1, 1]:
        z = (3*k+factor*np.sqrt(np.maximum(roots, 0)))/(4*a*a*q)
        valid = (roots >= 0) & (z > 1/r) & (z < limit)
        minimum = np.where(valid, np.minimum(minimum, potential(z)), minimum)
    return np.where(minimum>0, 1, -1)


def check(path, out=None):
    data = np.fromfile(path, '<f4').reshape((3, 128, 128))
    assert np.all(np.isfinite(data))
    x, y = np.meshgrid((np.arange(128)-63.5)/64, (np.arange(128)-64.)/64)
    angle = ellis(12*y, x)
    truth = capture(x*12, y*10)
    result = dict(dispatch='D3D11 compute, 128 x 128 x 3, optimized SM5',
                  null_rays_sha256=hashlib.sha256(
                    (Path(__file__).resolve().parents[3]/'Assets/Solar/Deep/NullRays.hlsl').read_bytes()).hexdigest(),
                  signed_sweep_max_rad=float(abs(data[0]-angle).max()),
                  signed_sweep_p99_rad=float(np.quantile(abs(data[0]-angle), .99)),
                  side_errors=int((np.sign(data[0]) != np.sign(angle)).sum()),
                  kerr_spin=.93, inclination_deg=78, zamo_radius_M=90, step=.087,
                  ray_count=int(truth.size), captured=int((truth==1).sum()),
                  wrong_outcomes=int((truth!=data[1]).sum()), unresolved=int((data[1]==0).sum()),
                  max_invariant_residual=float(data[2].max()),
                  p99_invariant_residual=float(np.quantile(data[2], .99)))
    print(json.dumps(result, indent=2))
    assert result['signed_sweep_max_rad'] < .003 and result['side_errors']==0
    assert result['wrong_outcomes'] <= 2 and result['max_invariant_residual'] < .002
    if out:
        with out.open('x', encoding='utf8', newline='\n') as f:
            f.write(json.dumps(result, indent=2)+'\n')
    return result


if __name__=='__main__':
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('grid', type=Path)
    ap.add_argument('--report', type=Path)
    a = ap.parse_args()
    check(a.grid,a.report)
