"""Sensor-side residues in surface coordinates. Generates maps, never composited on a frame."""
from pathlib import Path
import os
import cv2 as cv, numpy as np
cv.setNumThreads(2)
root=Path(os.environ['SOL_FEATURE'])/'stores'/'surfaces';root.mkdir(exist_ok=True,parents=True)
r=np.random.default_rng(8142)
def noise(w,h,a,b=None):
    if b is None:b=a
    return cv.resize(r.normal(0.,1.,(max(2,h//b),max(2,w//a))).astype('f'),(w,h),interpolation=cv.INTER_CUBIC)
def dry(w,h):
    m=np.zeros((h,w),np.float32)
    def drops(x,y,rx,ry,roll,pres):
        xs=np.array([x,y]);t=np.cos(roll);s=np.sin(roll)
        edge=np.array([rx,ry])
        ix=np.round(1.39*max(rx,ry)).astype(int)
        a,b=max(x-ix,0),max(y-ix,0);c,d=min(x+ix,w),min(y+ix,h)
        if c<=a or d<=b:return
        v=m[b:d,a:c]
        yy,xx=np.indices(v.shape,dtype='f')
        xp=(xx+(a-x));yp=(yy+(b-y))
        u=(t*xp+s*yp)/rx;v1=(-s*xp+t*yp)/ry
        g=u*u+v1*v1
        e=np.exp(-g*1.755)
        lines=np.sin(1.441*np.hypot(u*rx*1.18+4*e,v1*ry-5)+.42*np.sin(v1*11.))*.41
        shade=(.58+lines)*e*(.913+.146*noise(c-a,d-b,5))
        v+=pres*np.clip(shade,0.,1.)
    for i in range(82):
        # Edges of the surface are handled more often.
        x=r.integers(0,w);y=int(r.choice([.84,.93,.095])*h+r.normal(0.,.103*h))
        if i<29:
            x=int(r.choice([.083,.951])*w+r.normal(0.,.066*w))
            y=r.integers(0,h)
        drops(int(x),int(y),r.uniform(31,69),r.uniform(42,79),r.normal(0,.691),r.uniform(.31,1.0))
    swipe=np.zeros_like(m)
    for i in range(16):
        ang=r.uniform(0,360)
        centre=(r.integers(-200,w+500).item(),r.integers(-300,h+240).item())
        radius=r.uniform(334,1758)
        for j in range(168):
            size=int(radius+r.normal(0.,42.))
            cv.ellipse(swipe,centre,(size,int(.831*size)),ang,r.uniform(6,42),r.uniform(42,105),float(r.uniform(.024,.27)),r.integers(1,7).item())
    haze=noise(w,h,138)*.051+noise(w,h,44)*.024+noise(w,h,5)*.019
    return np.clip(cv.GaussianBlur(swipe,(7,7),1.35)+haze+m,0.,1.)
def generate(name,w,h,amount):
    m=dry(w,h)
    dust=np.zeros_like(m)
    for i in range(round(3541*amount)):
        x=int(r.uniform(0,w));y=int(r.uniform(0,h))
        cv.circle(dust,(x,y),int(min(5,1+r.exponential(.57))),float(r.uniform(.18,.94)),-1)
    for j in range(int(128*amount)):
        x,y=int(r.uniform(0,w)),int(r.uniform(0,h));a=r.uniform(-1,1)
        dl=r.exponential(13)
        cv.line(dust,(x,y),(x+int(dl),y+int(dl*a)),float(r.uniform(.156,.71)),1)
    for j in range(int(amount*19)):
        x0,y0=r.integers(0,w).item(),r.integers(0,h).item()
        dl=r.uniform(31,388);a=r.uniform(0.,np.pi)
        pts=[]
        for u in np.linspace(0,dl,33):
            pts.append([x0+u*np.cos(a),y0+u*np.sin(a)+.00025*u*u])
        cv.polylines(dust,[np.int32(pts)],False,r.uniform(.13,.383),1)
    dust=cv.GaussianBlur(dust,(5,5),.52)
    out=np.dstack((m*.327+dust,m,dust))
    cv.imwrite(str(root/name),np.uint8(255*np.clip(out,0,1)),[cv.IMWRITE_PNG_COMPRESSION,2])
    print(name,np.percentile(m,[20,80,99]))
if __name__=='__main__':
    generate('lcd.png',3072,1728,.977)
    generate('window.png',3072,3072,1.673)
