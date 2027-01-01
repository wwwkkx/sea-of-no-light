"""Compute an apparent Kerr plunge for a finite ZAMO camera.

Units are GM/c^2 and GM/c^3.  The unforced emitter has E=1, Lz=Q=0.
We shoot photons back from an observer for each point of the timelike
geodesic. The source, photon and reception event share Boyer-Lindquist
coordinates. The direct branch used here has no radial turning point.
"""
import argparse
from pathlib import Path
import math
import json
import numpy as np
from scipy.integrate import solve_ivp
from scipy.optimize import root

a=.93
a2=a*a
horizon=1+math.sqrt(1-a2)
r0=88.
inc=math.radians(79.3)
st,ct=math.sin(inc),math.cos(inc)
MAXR=13.7
THETA=math.radians(71.8)
PHI0=-.531
S=math.sin(THETA)
Z=math.cos(THETA)
sigmao=r0*r0+a2*ct*ct
do=r0*r0-2*r0+a2
ao=(r0*r0+a2)**2-a2*do*st*st
lapse=math.sqrt(sigmao*do/ao)
frame=2*a*r0/ao
seconds=492.549094764
# Gauss-Legendre on a horizon-resolving logarithmic radial grid.
X,W=np.polynomial.legendre.leggauss(112)


def grid(r,top):
    u,v=math.log(r-horizon),math.log(top-horizon)
    f=.5*(v-u)
    gap=np.exp(f*X+.5*(u+v))
    return gap+horizon,W*gap*f


def source(r):
    radius,dr=grid(r,MAXR)
    delta=radius**2-2*radius+a2
    big=(radius**2+a2)**2-a2*delta*S*S
    root_r=np.sqrt(2*radius*(radius**2+a2))
    tau=dr@((radius**2+a2*Z*Z)/root_r)
    time=dr@(big/(delta*root_r))
    phi=dr@(2*a*radius/(delta*root_r))+PHI0
    return float(tau),float(time),float(phi)


def arrival(r,initial,bundle=False):
    tau,emitted,phi=source(r)
    radius,dr=grid(r,r0)
    delta=radius*radius-2*radius+a2
    def probe(xy,full=False):
        x,y=xy/r0
        ell=-x*st*math.sqrt(ao/sigmao)
        energy=lapse+frame*ell
        lam=ell/energy
        beta=y*math.sqrt(sigmao)/energy
        eta=beta*beta+ct*ct*((lam/st)**2-a2)
        k=(lam-a)**2+eta
        c=a2-lam*lam-eta
        b=radius*radius+a2
        p=b-a*lam
        rr=p*p-delta*k
        if rr.min()<=0 or x*x+y*y>.08:
            if full:raise ValueError('Turning null ray')
            return [1.+abs(y),1.+abs(x)]
        measure=dr/np.sqrt(rr)
        gamma=measure.sum()
        radial_clock=measure@(b*p/delta)
        drag=measure@(a*(2*radius-a*lam)/delta)
        if gamma>3.5:raise ValueError('Mino time outside direct branch')
        def polar(g,v):
            px,py,z,vx,vy,dz,tm=v
            f=c-a2-2*a2*z*z
            return vx,vy,dz,f*px,f*py,(f+a2)*z,a*lam-a2*(1-z*z)
        solution=solve_ivp(polar,(0,gamma),[st,0.,ct,-beta*ct,-lam/st,beta*st,0.],
                        method='DOP853',rtol=3e-12,atol=1e-13)
        if not solution.success:raise ValueError(solution.message)
        px,py,z,vx,vy,dz,angular_clock=solution.y[:,-1]
        arrival=emitted+radial_clock+angular_clock
        target=phi+drag-arrival*frame
        si,co=math.sin(target),math.cos(target)
        error=[co*py-si*px,S*z-Z*(co*px+si*py)]
        if full=='variations':
            # Keep the observer event fixed. Adjacent null rays now hit a
            # timelike constant-r screen at slightly different source times.
            return np.array([-(radial_clock+angular_clock),
                math.acos(z), math.atan2(py,px)-drag, dz])
        if not full:return error
        error.append(1-(S*(co*px+si*py)+Z*z))
        g=r*r+a2
        sig=r*r+a2*Z*Z
        d=g-2*r
        big=g*g-a2*d*S*S
        ut=big/(d*sig)
        uphi=2*a*r/(d*sig)
        ur=-math.sqrt(2*r*g)/sig
        momentum=math.sqrt((g-a*lam)**2-d*k)/d
        shift=1/(energy*(ut-lam*uphi-ur*momentum))
        gg=-(1-2*r/sig)*ut**2-4*a*r*S*S/sig*ut*uphi+sig/d*ur**2+big*S*S/sig*uphi**2
        e=abs(-ut*(-1+2*r/sig)+2*a*r*S*S/sig*uphi-1)
        lz=abs(-2*a*r*S*S/sig*ut+big*S*S/sig*uphi)
        ray=dz*dz-(eta+c*z*z-a2*z**4)
        return dict(radius=r,phi=phi,source_time=emitted,tau=tau,retarded_arrival=float(arrival),
                    x=float(x),y=float(y),g=float(shift),min_polar_z=float(solution.y[2].min()),
                    match=max(abs(q) for q in error),time_norm=abs(gg+1),energy_error=e,
                    lz_error=lz,photon_error=abs(float(ray)),gamma=float(gamma),lambda_z=float(lam),
                    carter=float(eta),energy=float(energy))
    solution=root(probe,np.array(initial),tol=1.e-10)
    vals=probe(solution.x,True)
    if not vals['match']<1.e-8:raise ArithmeticError((r,solution.message,vals['match']))
    if bundle:vals['beam']=jacobi(r,vals,probe)
    return vals,solution.x



def jacobi(r,q,probe):
    """Differential image at fixed reception event for a local emitter.

    Differentiate the time and two angular coordinates of the intersection
    with r = r_source. Convert both connecting vectors into the falling
    tetrad and project onto the screen normal to the outgoing photon.
    """
    eye=np.array([q['x'],q['y'],math.sqrt(1-q['x']**2-q['y']**2)])
    axis=np.cross([0,1,0],eye)
    axis/=np.linalg.norm(axis)
    basis=np.stack([axis,np.cross(eye,axis),eye],1)
    delta=r*r-2*r+a2
    sigma=r*r+a2*Z*Z
    area=(r*r+a2)**2-a2*delta*S*S
    alpha=math.sqrt(delta*sigma/area)
    beta=math.sqrt(1-alpha*alpha)
    frame_s=2*a*r/area
    # X east, Y north, Z inward. ZAMO at rest -> Lz=0 infaller.
    footprint=math.sqrt(area/sigma)*S
    eta=q['carter']; lam=q['lambda_z']; e=q['energy']
    radial=math.sqrt((r*r+a2-a*lam)**2-delta*((lam-a)**2+eta))
    dz=probe(eye[:2]*r0,'variations')[3]
    zamo=e*(1.-lam*frame_s)/alpha
    future=np.array([e*lam/footprint,-e*dz/(S*math.sqrt(sigma)),
        (-e*radial/math.sqrt(delta*sigma)-beta*zamo)/alpha])*q['g']
    assert abs(np.linalg.norm(future)-1.)<1.e-8
    def screen(eps):
        result=[];check=[]
        for k in range(2):
            def ray(w):
                d=eye+w*basis[:,k]
                return probe(d[:2]*r0/np.linalg.norm(d),'variations')
            dt,dtheta,dphi,_=(ray(eps)-ray(-eps))/(2*eps)
            offset=np.array([footprint*(dphi-frame_s*dt),-math.sqrt(sigma)*dtheta,-beta*dt])
            check.append(abs(offset@future-dt))
            result.append(offset-future*(future@offset))
        return np.stack(result,1),max(check)
    D,err=screen(1.e-6)
    D2,err2=screen(.5e-6)
    D=(4*D2-D)/3
    # Polar decomposition separates the local rotation from image shear.
    U,s,V=np.linalg.svd(D,full_matrices=False)
    tangent=U@V
    axes=np.column_stack([tangent,-future])
    assert abs(np.linalg.det(axes)-1)<1e-7
    inv=V.T@np.diag(1/s)@V
    normalized=inv*math.sqrt(float(np.prod(s)))
    error=float(np.linalg.norm(D-D2)/np.linalg.norm(D))
    assert max(err,err2)<.0007 and error<5.e-6,(r,err,err2,error)
    # Unity's lift shader uses the global observer ray frame.
    rot=axes@basis.T
    warp=basis[:,:2]@(normalized-np.eye(2))@basis[:,:2].T
    return dict(local_from_camera=rot.tolist(),image_shear=warp.tolist(),
        radii=s.tolist(),area_scale=float(1/np.prod(s)),aberration=beta,
        screen_residual=float(max(err,err2)),step_error=error)

def generate(n=130,eps=.032):
    # Track the direct primary image until it is optically negligible.
    prev=np.array([-7.96,1.67])
    out=[]
    for r in horizon+np.geomspace(MAXR-horizon,eps,n):
        result,q=arrival(float(r),prev)
        prev=q
        out.append(result)
    return out

def table(dest,report,points=257):
    from scipy.interpolate import CubicSpline
    values=generate(points,2.08-horizon)
    tom=np.array([q['retarded_arrival'] for q in values])
    dt=tom[-1]-tom[0]
    assert min(np.diff(tom))>0 and min(q['min_polar_z'] for q in values)>.18
    cols=['x','y','g','radius','tau','source_time','phi']
    observed=np.array([[row[k] for k in cols] for row in values])
    f=CubicSpline(tom-tom[0],observed)
    # For successive wave crests the ratio of the emitter and receiver
    # proper-time intervals must independently reproduce the photon shift.
    clock_error=float(np.max(abs(f(tom-tom[0],1)[:,4]/lapse-observed[:,2])))
    m=160
    ts=np.linspace(0,dt,m+1)
    sample=f(ts)[:,:4].astype('<f4')
    assert np.min(sample[:,2])>0 and np.max(np.diff(sample[:,2]))<0
    # Test the same uniform Catmull-Rom reconstruction as the runtime.
    ext=np.vstack((3*sample[0]-3*sample[1]+sample[2],sample,
                   3*sample[-1]-3*sample[-2]+sample[-3]))
    dense=np.linspace(0.,dt,6145)
    p=(dense*m/dt).astype('f')
    i=np.minimum(m-1,p.astype(int))
    u=(p-i).astype('f')[:,None]
    w,x,y,z=[ext[i+n] for n in range(4)]
    decoded=x+.5*u*(y-w+u*(2*w-5*x+4*y-z+u*(3*(x-y)+z-w)))
    residual=abs(decoded-f(dense)[:,:4])
    px=float(np.max(residual[:,:2])*2160/(2*np.tan(math.radians(9.6/2))))
    limits={k:float(max(q[k] for q in values)) for k in
            ('match','time_norm','energy_error','lz_error','photon_error')}
    if not (max(limits.values())<1.e-8 and clock_error<1.e-5 and px<.04):
        raise ArithmeticError(dict(**limits,clock=clock_error,px=px))
    checks=dict(verified_rays=points,camera_samples=m+1,screen_tests=len(dense),
        spin=a,mass_solar=100_000_000,metre_per_M=seconds*299792458.,seconds_per_M=seconds,
        camera_radius=r0,camera_degrees=math.degrees(inc),ZAMO_lapse=lapse,
        source_constants=dict(E=1,Lz=0,Q=0,theta_degrees=math.degrees(THETA)),
        ray='direct, monotone radial, backward from locally non-rotating observer',
        time_unit='GM/c^3',first=values[0],last=values[-1],
        time_received_M=float(dt*lapse),time_received_hours=float(dt*lapse*seconds/3600),
        time_aboard_hours=float(observed[-1,4]*seconds/3600),
        max_trajectory_residuals=limits,max_clock_shift_error=clock_error,
        max_interpolation_error_2160p_px=px,max_interpolation_error_r=float(max(residual[:,3])),
        caveats=['Apparent centre follows computed direct photons.',
                 'Craft size optically magnified. Local attitude and lighting are illustrative.',
                 'No secondary image or geodesic deformation of the subpixel hull.',
                 'Finite observing window, ending outside the horizon.'])
    text="""// Generated with tools/dark/navigation/infall.py. Geometrized units.
// Values are uniformly spaced in reception time at a fixed ZAMO site.
using UnityEngine;

namespace Wspace
{
    internal static class Plunge
    {
        internal const float Camera=88,Inclination=79.3f;
        internal const float TimeSpan=%.9ff;
        internal const double ReceptionHours=%.12g;
        // xy are observed direction cosines. z is nu_o/nu_s and w is r/M.
        static readonly Vector4[] Knots={
"""%(dt,checks['time_received_hours'])
    for v in ext:
        text+='            new Vector4('+','.join('%.9ef'%q for q in v)+'),\n'
    text+="""
        };
        internal static Vector4 At(float fraction)
        {
            int count=Knots.Length-3;
            float p=Mathf.Clamp01(fraction)*count;
            int i=Mathf.Min((int)p,count-1);
            float t=p-i;
            var a=Knots[i];
            var b=Knots[i+1];
            var c=Knots[i+2];
            var d=Knots[i+3];
            return b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }
    }
}
"""
    with dest.open('x',encoding='utf8',newline='\n') as q:q.write(text)
    with report.open('x',encoding='utf8',newline='\n') as q:
        q.write(json.dumps(checks,indent=2,ensure_ascii=False,allow_nan=False)+'\n')
    print('Verified',points,'rays','shift residual',clock_error,'interpolation',px,'px')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source',type=Path)
    parser.add_argument('report',type=Path)
    args=parser.parse_args()
    table(args.source,args.report)
