"""Material channels for stored hardware. No view-space textures.
R/G: calibrated contrast and oxidation of an architectural metal scan.
B/A: dry mineral residue on vertical skins, rub marks on machined metal.
"""
import hashlib,json,sys
from pathlib import Path
import numpy as np
import cv2 as cv
from scipy.ndimage import gaussian_filter as gaussian
cv.setNumThreads(2)
rng=np.random.default_rng(7099)
N=2048
def source(folder):
    name='metal_plate_02'
    fp=folder/(name+'_Diffuse.jpg')
    assert hashlib.md5(fp.read_bytes()).hexdigest()=='519b43cf88b4b6ea74bd259e976f2170'
    b,g,r=cv.split(cv.imread(str(fp)).astype(np.float32))
    # Do not transfer the shape of a panel joint to a round pipe.
    # Keep only the contrast on scales below the architectural seams.
    l=(r+g+b)/3
    wash=np.clip(.5+(l-gaussian(l,13,mode='wrap'))/47,0,1)
    oxide=np.clip((r-b-7)/44,0,1)
    return wash,oxide
def noise(sy,sx):
    return cv.resize(rng.normal(0,1,(sy,sx)).astype('f'),(N,N),interpolation=cv.INTER_CUBIC)
def stains():
    residue=np.zeros((N,N),'f')
    # Incremental downslope transport in the standing, stored orientation.
    # Droplets lose volume from evaporation and leave contact lines behind.
    wall=gaussian(noise(110,134),2,mode='wrap')*.12+noise(22,192)*.24+noise(278,270)*.023
    count=730
    x=rng.uniform(0,N,count); y0=rng.integers(0,N,count)
    v=rng.lognormal(1.48,1.17,count).clip(1,59)
    d=np.zeros_like(x)
    mult=rng.uniform(.25,.91,count)
    for step in range(966):
        w=np.where(v>0)[0]
        if not len(w):break
        y=(y0[w]+step)%N; u=x[w].astype(int)%N
        d[w]=.894*d[w]+.091*(wall[y,(u+3)%N]-wall[y,(u-3)%N])+rng.normal(0,.034,len(w))
        x[w]+=np.clip(d[w],-.725,.725)
        radius=.89+np.sqrt(v[w])*.978
        amount=mult[w]*(.55+.38/(1+v[w])+.11*wall[y,u])
        for k in (-1,1):
            left=x[w]+k*radius
            z=np.floor(left).astype(int); a=left-z
            np.add.at(residue,(y,z%N),amount*(1-a))
            np.add.at(residue,(y,(z+1)%N),amount*a)
        np.add.at(residue,(y,u),.192*amount*radius)
        v[w]-=.0316+.0141*radius
    residue=gaussian(residue,.81,mode='wrap')*1.7+gaussian(residue,3.81,mode='wrap')*1.45
    # Pinned solute at the perimeter of dried drops.
    spots=np.zeros_like(residue)
    for _ in range(6600):
        i,j=map(int,rng.integers(0,N,2))
        r=round(np.clip(rng.lognormal(.96,.768),1,28))
        tone=float(rng.random()**1.6)
        cv.ellipse(spots,(i,j),(r,max(1,round(r*rng.uniform(.8,1.42)))),float(rng.uniform(-24,24)),0,360,tone,1)
    residue+=gaussian(spots,.62,mode='wrap')*.91+gaussian(spots,2,mode='wrap')*.81
    residue+=np.maximum(0,.12*noise(6,18)+.073*noise(15,91)+wall*.15)
    return 1-np.exp(-residue*1.22)
def scratches():
    matte=np.zeros((N,N),'f')
    for batch in range(1083):
        u,v=rng.uniform(0,N,2)
        a=rng.normal(0,.25)+rng.integers(0,2)*1.57
        length=np.clip(rng.lognormal(3.18,1.04),3,330); value=rng.uniform(.18,1.)
        for j in range(rng.integers(1,6)):
            h=rng.normal(0,.037)+a
            x,y=np.array([u,v])+rng.normal(0,5,2)
            l=length*rng.uniform(.342,1.05)
            cv.line(matte,(int(x),int(y)),(int(x+l*np.cos(h)),int(y+l*np.sin(h))),float(value*rng.uniform(.42,1.)),1)
    matte=gaussian(matte,.43,mode='wrap')
    return np.clip(.48+matte+.055*noise(39,47)+.053*noise(134,107)+rng.normal(0,.049,matte.shape),0,1)
if __name__=='__main__':
    root=Path(__file__).resolve().parents[4]
    out=root/'Assets/Solar/Resources/SolPatina.bytes'
    rgb=np.stack((*source(Path(sys.argv[1])),stains(),scratches()),2).astype('f')
    maps=cv.resize(rgb,(1024,1024),interpolation=cv.INTER_AREA)
    data=np.clip(maps*255+.5,0,255).astype('u1').tobytes()
    out.write_bytes(data)
    print(out.name,hashlib.sha256(data).hexdigest(),maps.mean((0,1)))
