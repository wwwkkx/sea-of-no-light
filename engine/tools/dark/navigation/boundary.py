"""Boundary radiances for the two sides of the interactive Ellis lens.

The first sphere uses the 8192 x 4096 numerical J2000 flux map from NASA
SVS 4851. The other sphere is entirely synthetic. Directions are sampled
before any camera motion or lensing. Both store cube-root encoded linear
light, including a pole-aware mip chain, in desktop BC7 blocks.
"""
import argparse
from pathlib import Path
import hashlib
import json
import math
import numpy as np
import cv2
import ispc_texcomp as bc
import texture2ddecoder as decoder

W,H=4096,2048
SOURCE='https://assets.science.nasa.gov/content/dam/science/cds/svs/a000000/a004800/a004851/starmap_2020_8k.exr'
HASH='dc6c4f413e85707a29a25a9451148154554ecca2c996f84fa8f47b65ef9ff7c4'
CLIP=12.
EPS=1.e-8


def read_icrf(source):
    import OpenEXR
    with source.open('rb') as f:
        if hashlib.file_digest(f,'sha256').hexdigest()!=HASH:
            raise ValueError('Expected the NASA SVS 2020 celestial 8K map')
    # Retain the measured unresolved component, with a gentle black level
    # for the near sky. Hipparcos star images are resolved independently.
    layer=np.zeros((H,W,3),'f')
    with OpenEXR.File(str(source)) as exr:
        stellar=exr.channels()['RGB'].pixels
        if stellar.shape!=(H*2,W*2,3):raise ValueError('Map resolution')
        for j in range(0,H,128):
            flux=stellar[2*j:2*j+256].astype('f')
            if not np.isfinite(flux).all() or flux.min()<0:raise ValueError('Map sample')
            value=flux*(.388+2.715*np.sqrt(flux))
            layer[j:j+128]=value.reshape(128,2,W,2,3).mean(axis=(1,3))
    return layer[::-1].copy()


def sat(x):
    return np.clip(x,0,1)


def smooth(x):
    w=sat(x)
    return w*w*(3-2*w)


def hot(x):
    return np.exp(-np.minimum(29.,x*x))


class Dust:
    def __init__(self,seed):
        self.noise=np.random.default_rng(seed)
        self.lon=((np.arange(W,dtype='f')+.5)/W-.5)*(2*math.pi)
        self.lat=((np.arange(H,dtype='f')+.5)/H-.5)[:,None]*math.pi
        self.s=np.sin(self.lon)
        self.c=np.cos(self.lon)
        self.cos=np.cos(self.lat)
        self.north=np.sin(self.lat)
        self.e=self.cos*self.s
        self.f=self.cos*self.c
        self.u=np.arange(W,dtype='f')[None,:]+.5
        self.v=np.arange(H,dtype='f')[:,None]+.5
        self.cap=smooth((self.cos-.03)*5)

    def noise2d(self,w,warp,level):
        # The fields wrap smoothly in longitude. The remap is restricted
        # to the boundary radiance calculation, independent of any camera.
        noise=self.noise.standard_normal((max(6,w//2),w),dtype='f')
        a,b=warp
        scale=w/W
        dx=level*(1/math.sqrt(w))*scale
        u=np.broadcast_to(self.u*scale+a*dx-.5,(H,W))
        v=np.broadcast_to(self.v*scale+b*dx-.5,(H,W))
        return cv2.remap(noise,u,v,cv2.INTER_CUBIC,borderMode=cv2.BORDER_WRAP)

    def turbulence(self,start,n,falloff,warp=(0.,0.),level=0.):
        result=np.zeros((H,W),'f')
        gain=1
        norm=0
        for i in range(n):
            result+=gain*self.noise2d(start<<i,warp,level)
            norm+=gain*gain
            gain*=falloff
        return result*self.cap/math.sqrt(norm)

    def clumps(self):
        warp=(self.turbulence(14,7,.554),self.turbulence(11,8,.594))
        large=self.turbulence(22,8,.682,warp,224)
        middle=self.turbulence(81,6,.738,warp,177.)
        micro=self.turbulence(518,4,.83,(middle,large),26.)
        self.filaments=large+.59*middle+.262*micro
        self.detail=.561*middle+.834*micro
        self.wind=warp

    def line(self,tilt,bias,bend):
        # Angular height above the warped plane of the stellar disk.
        return (self.north*math.cos(tilt)-self.e*math.sin(tilt)+bias*self.f+
                self.cos*bend*np.sin(self.lon*3+1.8))

    def stellar(self,intensity):
        # Integrate point sources on the sphere in solid angle. A field
        # population is separate from association members and hot knots.
        random=self.noise
        buf=np.zeros((H,W,3),'f')
        for j in range(5):
            n=450000
            x=random.integers(0,W,n)
            y=random.integers(0,H,n)
            ok=random.random(n)<self.cos[y,0]*(.08+.91*intensity[y,x])
            x=x[ok];y=y[ok]
            power=random.power(.283,len(x)).astype('f')
            brightness=(.006+.151*power+.1145*power**8+.96*power**43+8.72*power**386)
            blue=random.random(len(x)).astype('f')
            value=brightness[:,None]*((1-blue[:,None])*np.array([1.14,.797,.515],'f')+
                                       blue[:,None]*np.array([.591,.809,1.22],'f'))
            np.add.at(buf,(y,x),value)
        # A small point spread function leaves broad, faint wings on
        # the brightest lights. It never marks the lens boundary.
        energy=np.maximum(buf-.287,0)
        return (.697*buf+.314*cv2.GaussianBlur(buf,(5,5),.744)+
                .414*cv2.GaussianBlur(energy,(13,13),1.964)+
                .213*cv2.GaussianBlur(energy,(25,25),4.683))

    def sky(self):
        self.clumps()
        d=self.line(.552,.156,.092)
        wind=self.wind[0]
        field=d+.071*wind+.037*self.wind[1]
        light=(.154+.75*hot(field/.315)+.927*hot(field/.123))
        grain=self.noise.standard_normal((H,W),dtype='f')*self.cap
        core=hot((self.f-.135)/.43)*smooth((-self.e+.53)*.99)+.44*hot((self.e-.46)/.37)
        # Old stellar bulge, then hotter young associations and molecular
        # clouds at different inclinations and scale heights. Extinction
        # attenuates blue wavelengths more strongly.
        cloud=self.filaments
        emissivity=np.exp2(np.clip(.743*cloud+.133*grain,-4.,2.895))
        surface=(.017+.084*core)*light*emissivity
        bulge=surface*(.51+hot((field+.078)/.159))*(.387+1.83*core)
        blue=surface*.814*(1+.26*self.detail)*hot((field-.107)/.195)
        color=np.empty((H,W,3),'f')
        for i,(base,k,m) in enumerate(zip([.00047,.00079,.00134],[1,.733,.468],[.316,.612,1.21])):
            color[:,:,i]=base+bulge*k+blue*m
        for j in range(3):
            near=self.turbulence(21+19*j,7-j,.671,self.wind,148.+42*j)
            dust=self.turbulence(72+38*j,6,.696,(cloud,near),83.)
            scale=[.197,.072,.041][j]
            ribbon=field+(.112-.043*j)*near+.019*cloud+.007*(dust-.32*self.detail)
            rim=hot((ribbon-.034*j+.069)/scale)
            clump=.654*near+.53*dust+.285*cloud+.09*self.detail+.11*grain
            column=np.exp2(np.clip(1.68*clump-.513,-5,3.97))
            structure=.148+.86*rim+.248*hot((ribbon+.28)/.196)
            tau=column*structure
            inc=(.05+.392*hot(field/.34))*np.exp2(np.clip(.86*(dust-.42*cloud),-3.75,2.67))
            # Cold foreground dust silhouettes the optically thick disk.
            scattering=(.009+.113*inc)*(.29+.714*core)
            birth=hot((ribbon-.122)/(.091+.014*j))*smooth((near+.181*dust-.39)*.862)
            for i,(absorb,albedo,source) in enumerate(zip([.786,1.,1.194],[.86,.871,1.17],[.13,.234,.376])):
                t=np.exp(-tau*absorb)
                color[:,:,i]=color[:,:,i]*t+scattering*albedo*(1-t)+source*birth*inc
        luminous=sat(.084+(light-.144)*.58+.125*cloud+.214*wind)
        return color+self.stellar(luminous)

def emit(data,name,where):
    w,h=W,H
    settings=bc.BC7EncSettings.from_profile('fast')
    if not np.isfinite(data).all() or data.shape!=(H,W,3):raise ValueError('Sky field')
    field=np.clip(data,0,CLIP)
    levels=[]
    print(name,np.percentile(field[::6,::6],[0,25,50,75,97,99,99.99,100]),flush=True)
    path=where/(name+'.bytes')
    raw=bytearray()
    while True:
        linear=np.pad(field,((0,max(0,4-h)),(0,max(0,4-w)),(0,0)),mode='edge') if min(h,w)<4 else field
        buf=np.empty((max(4,h),max(4,w),4),np.uint8)
        buf[:,:,:3]=np.rint(255*np.cbrt(linear/CLIP)).astype('u1')
        buf[:,:,3]=255
        pixels=bc.RGBASurface(buf.tobytes(),buf.shape[1],buf.shape[0])
        block=bc.compress_blocks_bc7(pixels,settings)
        if len(block)!=buf.shape[0]*buf.shape[1]:raise ValueError('BC7 length')
        raw.extend(block)
        check=np.frombuffer(decoder.decode_bc7(block,buf.shape[1],buf.shape[0]),'u1').reshape(buf.shape)
        error=np.abs(check[:,:,:3][:,:,::-1].astype('f')-buf[:,:,:3])
        if error.mean()>5 or check[:,:,3].min()<224:raise ValueError('Cubature encoding')
        levels.append(dict(w=w,h=h,bytes=len(block),mean_code_error=round(float(error.mean()),5)))
        if w==1 and h==1:break
        # Downsample actual linear radiance, accounting for the solid
        # angle represented by each equirectangular texel.
        weights=np.sin(math.pi*(np.arange(h,dtype='f')+.5)/h)
        h2=max(1,h//2)
        w2=max(1,w//2)
        if h>1:
            aver=weights.reshape(-1,2).mean(1).repeat(2)
            field*= (weights/aver)[:,None,None]
        field=cv2.resize(field,(w2,h2),interpolation=cv2.INTER_AREA)
        w,h=w2,h2
    if len(raw)!=11184848:raise ValueError(('Texture size',len(raw)))
    with path.open('xb') as f:f.write(raw)
    return dict(asset=path.name,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),
                mipmaps=levels)

if __name__=='__main__':
    arg=argparse.ArgumentParser(description=__doc__)
    arg.add_argument('folder',type=Path)
    arg.add_argument('--icrf',type=Path,help='NASA SVS 4851 8K ICRF OpenEXR')
    arg.add_argument('--distant',action='store_true')
    args=arg.parse_args()
    if not (args.icrf or args.distant):raise ValueError('Select a boundary')
    args.folder.mkdir(exist_ok=True,parents=True)
    cv2.setNumThreads(1)
    jobs=[]
    if args.icrf:
        item=emit(read_icrf(args.icrf),'SolCelestial',args.folder)
        jobs.append(dict(source=SOURCE,source_sha256=HASH,**item))
    if args.distant:
        seed=172021835
        jobs.append(dict(seed=seed,**emit(Dust(seed).sky(),'SolFarLight',args.folder)))
    with (args.folder/'boundaries.json').open('x',encoding='utf8',newline='\n') as f:
        json.dump(jobs,f,indent=2,allow_nan=False)
        f.write('\n')
    print('SOL_SKY_OK',len(jobs),flush=True)
