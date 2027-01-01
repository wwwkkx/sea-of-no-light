"""Dry alluvial surface for the Jinchang set. Units are metres, not pixels.

The scene is fictional. Neither the land-use patterns nor individual channels
should be interpreted as a survey. The solver transports an episodic sheet of
runoff eastwards down the fan. Each downstream strip splits discharge between
the cell ahead and its two neighbours, by local gradient. Accumulated flow
cuts the next pass, under a bounded deposition / erosion rule. Fine gravel,
salt stains, compacted tracks and the service roads have separate footprints.
"""
from pathlib import Path
import numpy as np
import cv2
import json,sys,re,hashlib

cv2.setNumThreads(2)
rng=np.random.default_rng(982741)
n=4096
size=2304.
dx=size/n
hi=n//2
def noise(spacing,along=1.,res=n):
    tile=rng.standard_normal((int(size/spacing/along)+3,int(size/spacing)+3),dtype=np.float32)
    return cv2.resize(tile,(res,res),interpolation=cv2.INTER_CUBIC)
def smooth(a,b,p):
    x=np.clip((p-a)/(b-a),0.,1.)
    return x*x*(3.-2.*x)
def smear(x,sigma):
    return cv2.GaussianBlur(x,(0,0),sigma/dx)

def drainage():
    # Work at a coarser spacing, then add sediment texture at plate scale.
    z=.93*noise(132,1.6,hi)+.38*noise(45,2.7,hi)+.089*noise(11,1.8,hi)
    z+=.025*noise(4.3,2.03,hi)
    z+=np.arange(hi,dtype=np.float32)*.0061
    total=np.zeros_like(z)
    flow=np.zeros_like(z)
    rain=.277+.691*smooth(-1,1,noise(129,2.6,hi))
    for j in range(4):
        flow[0]=rain[0]*179
        for k in range(hi-1):
            row=z[k+1]
            left=(row-np.roll(row,1))*(.83+j*.19)+.008
            right=(row-np.roll(row,-1))*(.83+j*.19)-.008
            a=np.exp(np.minimum(3.5,44.*left))
            b=np.exp(np.minimum(3.5,44.*right))
            c=flow[k]/(1.74+a+b)
            flow[k+1]=.9982*(1.74*c+np.roll(a*c,-1)+np.roll(b*c,1))+rain[k+1]
        wet=np.log1p(flow)
        rel=wet-cv2.GaussianBlur(wet,(0,0),9.2)
        total+=.25*rel
        rill=np.minimum(.261,np.maximum(rel-.75,0)*.058)
        z+=cv2.GaussianBlur(rill,(0,0),1.9)*.82-rill
        z=cv2.GaussianBlur(z,(0,0),.575)
    return cv2.resize(total.T,(n,n),interpolation=cv2.INTER_CUBIC)

def build(folder):
    wet=drainage()
    print('Channel quartiles',np.percentile(wet,[0,25,50,75,99.9,100]),flush=True)
    axis=(np.arange(n,dtype=np.float32)+.5-hi)*dx
    x=axis[None,:]
    y=axis[:,None]
    warp=3.62*noise(18.,2)+.72*noise(3.86)+.19*noise(.97)
    a=np.broadcast_to((.79*x-.61*y+size*.5)/dx,(n,n)).astype(np.float32)
    b=np.broadcast_to((.61*x+.79*y+size*.5)/dx,(n,n)).astype(np.float32)
    wet=cv2.remap(wet,a+warp*.86,b+.53*warp,cv2.INTER_CUBIC,borderMode=cv2.BORDER_REFLECT_101)
    del a,b
    flood=smear(np.maximum(wet,0),4.37)
    stream=smooth(.24,3.04,wet)
    grain=noise(.69)
    grit=noise(1.88,.76)
    stone=noise(5.46,1.225)
    fan=noise(57,1.2)
    mineral=noise(243,1.2)
    band=smooth(.28,1.91,noise(18,.82)+fan*.44+grit*.32)
    salt=smooth(.28,1.,flood+grain*.15+stone*.081+.082*fan)
    rough=.43+.07*mineral+.051*fan+.041*stone+.052*grit+.062*grain
    rough+=.15*band+.197*salt-.266*stream+.068*np.minimum(wet,0)
    rough+=.024*noise(.432)
    del grain,stone
    # Compacted shoulder, double tracks, a collector drain and sidecast spoil.
    mx=np.abs(x)-444.
    my=np.abs(y)-321.
    dist=np.hypot(np.maximum(mx,0),np.maximum(my,0))+np.minimum(0,np.maximum(mx,my))-28.
    route=dist-29.82+.227*warp+.219*grit
    wheel=1-smooth(.10,.43,np.abs(np.abs(route)-.931))
    bed=1-smooth(1.76,3.85,np.abs(route))
    ditch=1-smooth(.3,1.82,np.abs(dist-14.9+.824*grit+.12*warp))
    spoil=1-smooth(.21,4.21,np.abs(dist-18.91+.61*grit+.19*warp))
    grading=(1-smooth(15.,93.,dist+1.2*warp))*(.66+.18*fan)
    rough+=grading*.151+.16*bed-.201*wheel-.244*ditch+.125*spoil
    del mx,my,spoil,ditch,route,wheel,bed
    # Broad, imperfect, old tyre marks on the spoil offsets.
    roads=np.zeros((n,n),np.uint8)
    code=(Path(__file__).resolve().parents[3]/'Assets/Solar/Launch/LaunchApproaches.cs').read_text('utf8')
    code=code.split('D3[][] Routes={')[1].split('internal static double RouteHalf')[0]
    routes=[]
    for i,part in enumerate(code.split('new[]{')[1:]):
        vertices=re.findall(r'V\(([-\d.]+),[-\d.]+,([-\d.]+)\)',part.split('}')[0])
        if len(vertices)<2:continue
        p=np.rint(np.array(vertices,dtype=np.float32)/dx+hi).astype(np.int32)
        routes.append(len(p))
        cv2.polylines(roads,[p],False,255,round((16 if i<2 else 10)/dx)+5,cv2.LINE_AA)
    print('Approach points',routes,flush=True)
    if len(routes)<3:raise ValueError('road paths')
    edging=smear(roads,7).astype(np.float32)/255.
    rough+=.28*edging
    # Turnouts by the service corridor. Paired wheel ruts use the same
    # centreline, so they keep the axle spacing through bends.
    for j in range(18):
        x0,y0=rng.uniform(-580,580),rng.choice([-1,1])*rng.uniform(411,598)
        t=rng.uniform(.1,5.67)
        x1,y1=x0+np.cos(t)*rng.uniform(55,321),y0+np.sin(t)*rng.uniform(77,298)
        x2,y2=x0+np.cos(t+.63)*rng.uniform(306,717),y0+np.sin(t+.63)*rng.uniform(317,511)
        s=np.linspace(0,1,140)
        p=(1-s)**2*x0+2*s*(1-s)*x1+s*s*x2
        q=(1-s)**2*y0+2*s*(1-s)*y1+s*s*y2
        r=np.arctan2(np.gradient(q),np.gradient(p))
        for h in (-.875,.875):
            a=np.stack([p+h*np.sin(r),q-h*np.cos(r)],axis=1)
            cv2.polylines(roads,[np.rint(a/dx+hi).astype(np.int32)],False,123,1,cv2.LINE_AA)
    rough-=.105*smooth(.13,.42,roads.astype(np.float32)/255)*(1-edging)
    # Earth moved for the western connection, reconstructed from the same
    # centreline coordinates as the ramp mesh. Riprap is broad at the toes,
    # with a paler bed where dump trucks have repeatedly turned on dry silt.
    paths=(Path(__file__).resolve().parents[3]/'Assets/Solar/Launch/LaunchApproaches.cs').read_text('utf8')
    links=paths.split('Access[] Links={')[1].split('};')[0]
    for i,entry in enumerate(links.split('new Access(')[1:]):
        v=re.findall(r'V\(([-\d.]+),[-\d.]+,([-\d.]+)\)',entry.split('),4.')[0])
        if len(v)<2:v=re.findall(r'V\(([-\d.]+),[-\d.]+,([-\d.]+)\)',entry.split('\n')[0])
        route=np.rint(np.array(v[:2],dtype='f')/dx+hi).astype(np.int32)
        cv2.polylines(roads,[route],False,255,round(14.5/dx),cv2.LINE_AA)
    spread=np.zeros((n,n),np.uint8)
    for cx,cy,wx,wy in [(-646,-368,128,106),(-241,-414,82,59),(-574,-134,87,79),
                        (-286,441,84,62),(395,-419,83,63),(575,-61,89,97),(555,91,83,76)]:
        mid=np.array([cx,cy]);span=np.array([wx,wy])*.5+12.4
        p0=np.rint((mid-span)/dx+hi).astype('i')
        p1=np.rint((mid+span)/dx+hi).astype('i')
        cv2.rectangle(spread,p0,p1,255,-1)
    spread=np.maximum(spread,roads)
    # Unpaved service track. This meanders downwind of the settling tanks;
    # the entry at the graded apron shares the alignment of its side gate.
    mask=np.zeros_like(spread)
    for anchors in [
        [[-620,-275],[-684,-283],[-732,-299],[-753,-353],[-751,-416],
         [-714,-463],[-655,-484],[-565,-469],[-520,-412]],
        [[-377,-433],[-393,-489],[-413,-542],[-454,-587],[-490,-606],
         [-574,-642],[-630,-661],[-714,-672],[-812,-670],[-897,-651]],
        [[-646,-482],[-655,-534],[-711,-576],[-739,-616],[-754,-680]],
        [[-585,-68],[-631,-75],[-714,-88],[-777,-94],[-832,-127],[-925,-196]],
        [[-518,221],[-583,230],[-669,262],[-732,266],[-785,238]]]:
        from scipy.interpolate import CubicSpline
        points=np.array(anchors)
        s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(points,axis=0),axis=1))]
        t=np.linspace(0,s[-1],int(s[-1]*2.3))
        trace=CubicSpline(s,points,axis=0)(t)
        direction=np.gradient(trace,axis=0)
        tangent=direction/np.maximum(1e-6,np.linalg.norm(direction,axis=1,keepdims=True))
        for k in [0,-.97,.97]:
            path=trace+tangent[:,::-1]*np.array([1.,-1.])*(k+.112*np.sin(t/7.4))[:,None]
            uv=np.rint(path/dx+hi).astype('i')
            if k==0:cv2.polylines(spread,[uv],False,178,round(5.4/dx),cv2.LINE_AA)
            else:cv2.polylines(mask,[uv],False,222,2,cv2.LINE_AA)
    bed=smear(spread,2.42).astype('f')/255
    haul=smear(spread,9.85).astype('f')/255
    edging=np.maximum(edging,bed)
    rough+=.16*haul+.29*bed-.27*(mask.astype('f')/255)+.071*bed*grit
    del mask,spread,bed,haul
    # Intermittent braided wash in the SW fan, truncated at the road fills.
    # Wider flats accumulate salt and gravel. Individual channels carry
    # smaller dark particles, the shoulders preserve the bank deposits.
    y0=y+573+.159*(x+664)-41*np.sin((x+711)*.0096)-16*np.sin(x*.0221)
    y0=y0+.439*warp+1.3*grit+4.47*noise(12.,.63)
    width=12.31+6.14*np.cos(x*.012)+3.17*np.sin(x*.041)
    inside=1-smooth(-338,-216,x)
    bulk=(1-smooth(width*.77,width*2.39,np.abs(y0)))*inside
    watercourse=np.zeros_like(fan)
    for k in range(4):
        thread=y0+width*(.68*np.sin(x*(.023+.0051*k)+k*1.57)+.36*np.cos(x*.072-2.75*k))
        strand=1-smooth(.071,1.61+.7*k,np.abs(thread+.46*warp))
        watercourse=np.maximum(watercourse,strand)
    dark=bulk*watercourse
    rough+=.29*bulk-.366*dark+.211*bulk*grit+.066*fan+.027*grit
    stream=np.maximum(stream,dark)
    grading=np.maximum(grading,bulk*.76)
    mineral+=.86*bulk+.38*edging
    del watercourse,bulk,dark,thread,y0
    # R = tonal range, G = lithology, B = runoff index, A = compacted shoulders.
    result=np.empty((n,n,4),np.uint8)
    result[:,:,0]=np.clip(rough*255.,0,255)
    result[:,:,1]=np.clip((.531+.132*mineral+.108*fan+.052*grit+.17*band)*255.,0,255)
    result[:,:,2]=np.clip((.78*stream+.32*salt)*255.,0,255)
    result[:,:,3]=np.clip((grading+edging)*255.,0,255)
    folder.mkdir(exist_ok=True,parents=True)
    data=folder/'fan.bin'
    result.tofile(data)
    (folder/'fan.json').write_text(json.dumps(dict(resolution=n,extentMetres=size,gridMetres=dx,
        drainSpacing=2*dx,passes=4,sha256=hashlib.sha256(data.read_bytes()).hexdigest()),indent=2))
    print(data.name,data.stat().st_size,flush=True)
if __name__=='__main__':build(Path(sys.argv[1]))
