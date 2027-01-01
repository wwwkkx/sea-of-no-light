"""Generate the instrument image sequences and secondary station readouts.
All displays live on illuminated surfaces in the scene. Times are on the 24 Hz edit.
"""
from pathlib import Path
import sys,os,math,time,datetime,json,hashlib
from functools import lru_cache
import numpy as np,cv2 as cv
from PIL import Image, ImageDraw,ImageFilter
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'signal'))
import instruments as ib
from instruments import Device,font,mix,BEATS,PERIOD,P
cv.setNumThreads(1)
STORES=P/'stores'/'lcd'
STORES.mkdir(exist_ok=True,parents=True)
DIALOG={'pulse':(0,174),'registry':(174,156),'solution':(516,153),'gallery':(669,195)}
STATIONS=['OPTICS','TIMING','RECORDER','POWER','STRUCTURES','CABIN','DATA','COMMS','WEATHER','TRACKING','RANGE','GUIDANCE',
          'PROPULSION','ELECTRICAL','ENVIRONMENT','FLIGHT','DIRECTOR','GNC','BOOSTER','ORBIT','SYSTEMS','THERMAL','OPERATIONS','TRANSFER']
def statpage(j):
    w,h=832,468
    r=np.random.default_rng(367+j)
    d=Device(w,h,2)
    cold=(136,207,199);tan=(240,178,91);aqua=(167,196,216);pale=(228,225,196);rust=(217,107,51)
    isblue=j%7 not in [2,4,6]
    h0=((9,21,27) if isblue else (24,29,33))
    dt=(28,46,53) if isblue else (42,46,50)
    bar=(56,80,89) if isblue else (69,67,61)
    dk=(21,35,41) if isblue else (37,39,39)
    gray=(114,143,149)
    c=[cold,tan,aqua,(138,181,218),(201,210,179),cold][j%6]
    d.box(0,0,w,h,h0)
    d.box(0,0,w,47,dt)
    d.icon(15,14,.46,pale)
    d.tx(88,26,'JC   /   '+STATIONS[j],21,pale,'H','lm',2)
    d.tx(807,26,'AW-07   /   %02d'%(j+1),19,c,'M','rm')
    d.line(0,47,w,47,c,2)
    d.line(0,h-34,w,h-34,bar)
    d.tx(21,h-16,'NET A      1 PPS      PORT %02d'%((j%8)+1),14,gray)
    d.dot(w-120,h-17,4,c)
    d.tx(w-101,h-16,'MODEL' if j>2 else 'TRACK',16,pale,'H','lm',3)
    def grid(x,y,x1,y1,nx,ny):
        d.box(x,y,x1,y1,(5,13,18))
        for k in range(1,nx):d.line(x+(x1-x)*k/nx,y,x+(x1-x)*k/nx,y1,dk)
        for k in range(1,ny):d.line(x,y+(y1-y)*k/ny,x1,y+(y1-y)*k/ny,dk)
        d.line(x,y1,x1,y1,bar);d.line(x,y,x,y1,bar)
        d.line(x,y,x1,y,dt);d.line(x1,y,x1,y1,dt)
    def trace(x,y,x1,y1,color,f0,shift=0.,mode=0):
        t=np.linspace(0,1,int(x1-x)+1)
        if mode==0:yy=.49+.143*np.cos(f0*6.28*t+shift)+.071*np.cos(t*23.86+shift)+r.normal(0,.024,t.size)
        if mode==1:yy=.129+.419/(1+np.exp(-8*(t-.377)))+.059*np.sin(t*f0*4)*np.exp(-t)+r.normal(0,.014,t.size)
        if mode==2:yy=.082+r.random(t.size)**5*.17+.616*np.exp(-((t-.43-.084*shift)/.022)**2)
        yz=y1-(y1-y)*yy
        d.path(list(zip(np.arange(x,x1+1).tolist(),yz.tolist())),color,2)
    if j in [0,9,11,17]:
        cx,cy=211,245
        grid(24,81,399,414,12,9)
        d.tx(21,65,'BORESIGHT  /  TRACK ERROR',14,gray,'M')
        d.target(cx,cy,142,120,bar,c)
        for i in range(4):d.circle(cx,cy,28+28*i,bar)
        d.plus(cx,cy,19,c)
        for m in range(140):
            a=r.normal(-.05,.12);b=r.normal(.11,.084)
            d.dot(cx+273*a,cy-219*b,1 if m>23 else 2,c if m<17 else gray)
        d.corners(cx-41,cy-54,cx+22,cy+3,11,tan,3)
        for k,name in enumerate(['AZ ERROR    / arcsec','EL ERROR    / arcsec']):
            y=77+k*176
            d.tx(433,y-8,name,15,gray)
            grid(432,y+12,804,y+150,12,7);trace(433,y+13,803,y+149,(c,tan)[k],2.7+1.54*k,.4*j)
    elif j in [1,2,7,10]:
        d.tx(24,67,'OPTICAL IF     /     20 MHz SPAN' if j<3 else 'RECEIVE POWER   /   CHANNEL B',15,gray)
        grid(24,82,586,240,16,6)
        trace(25,83,585,239,c,3.,.2,2)
        key=tan[0] if j<5 else 165
        d.line(276,82,276,240,tan)
        d.tx(284,96,'PEAK HOLD',12,tan)
        s,t=np.meshgrid(np.arange(562*d.density)/d.density,np.arange(148*d.density)/d.density)
        noise=.27*r.uniform(size=s.shape)**2
        power=np.clip(.55*np.exp(-((s-251.0+1.7*np.sin(t*.18))/2.69)**2)+noise+
            .25*np.exp(-((s-320)/11)**2)+.055*np.sin(s*.034+t*.044),0,1)
        q=(np.stack([.184*power+.46*power**2,power,.126+power*.86],2)*243).clip(0,255).astype('u1')
        d.im.paste(Image.fromarray(q),d.xy(24,262))
        for k,name in enumerate(['CHANNEL','DELAY / ns','SYMBOL ERR','LEVEL / dB']):
            d.tx(612,88+k*83,name,15,gray)
            d.tx(613,126+k*83,['A  /  04','+3.174','1.4E-5','-31.27'][k],31,(c,c,tan,pale)[k],'T')
            d.line(613,157+k*83,807,157+k*83,bar)
    elif j in [15,16,19,23]:
        d.im.paste(Image.open(STORES/'route-tiny.png').resize(d.xy(782,333),Image.Resampling.LANCZOS),d.xy(25,76))
    else:
        metrics=[['BUS A','BUS B','BAT 1','BAT 2'],['HELIUM','CTRL','RCS','CABIN'],['INLET','SUPPLY','RETURN','EXH'],['FLOW','MASS','RATIO','AUX']]
        unit=['V','kPa','K','kg/s']
        ix={3:0,4:1,5:2,6:0,8:2,12:3,13:0,14:2,18:3,20:1,21:2,22:1}[j]
        for row in range(4):
            x0=21;y=78+row*84
            d.tx(x0,y,metrics[ix][row],14,gray,'T')
            d.tx(x0,y+35,'%.2f'%r.uniform([27.13,97.,290.,21.][ix],[28.48,102.,311.,97.][ix]),26,c if row in [0,1] else pale,'M')
            d.tx(x0+110,y+35,unit[ix],15,gray,'M')
            grid(188,y-6,605,y+57,13,3)
            trace(189,y-5,604,y+56,c if row in [0,1] else tan,1+row*.5,1+j*.7,row%2)
            d.line(20,y+70,606,y+70,dt)
        for k in range(11):
            y=77+k*31
            d.tx(632,y,'CH %02d'%(k+1),14,gray)
            d.bar(698,y-4,100,8,c if k!=6 else tan,float(r.uniform(.22,.9)))
    d.im.save(STORES/f'station-uhd-{j:02}.png',compress_level=2)
def accessories():
    for j,head in enumerate(['DISC / A','REF     01','APD BIAS','CHILLER','FIBER 04','POWER A','SYNC / TC','RX GAIN']):
        im=Image.new('RGB',(640,196),(6,15,20))
        q=ImageDraw.Draw(im)
        c=(160,224,210) if j%3 else (255,162,62)
        q.text((19,39),head,fill=c,font=font(32,'T'),anchor='lm')
        q.text((621,39),'AUTO' if j!=6 else 'UTC',font=font(30,'M'),fill=(102,136,138),anchor='rm')
        q.line((20,63,615,63),fill=(62,78,78),width=1)
        q.text((608,129),['- 0.016 V','10.000  MHz','+14.0  mV','2.109 K','1550.12 nm','27.92 V','02:17:03','12.00 dB'][j],
            fill=c,font=font(76,'M'),anchor='rm')
        im.save(STORES/f'meter-{j}.png')
    for j in range(2):
        im=Image.new('RGB',(662,872),(222,212,188));q=ImageDraw.Draw(im)
        dk=(36,41,42)
        q.text((34,36),['AW-07   /   RECALL','AW-07   /   LAUNCH'][j],fill=dk,font=font(36,'H'))
        q.text((34,88),'OPERATIONS  •  JC   /   REV 04',fill=dk,font=font(23,'M'))
        lines=['SUIT LOOP  /  PRESS','O2 FEED','CREW WATER','CO2 RETURN','FAN MOTOR 1','AIR MASS FLOW','PRIMARY BUS','INVERTER A','INVERTER B','DC LINK','SAFETY LOOP',
                'TANK VENT','FILL','REPLENISH','HANDOVER','RANGE STATUS','SITE CLEAR']
        for k,t in enumerate(lines):
            y=154+k*39
            q.line((32,y-11,624,y-11),dk,1);q.rectangle((37,y,56,y+19),outline=dk,width=1)
            q.text((71,y),f'{k+1:02}   {t}',fill=dk,font=font(19,'T'))
            for i in range(3):q.rectangle((489+i*48,y,505+i*48,y+16),outline=dk)
            if k<14-4*j:q.line((39,y+8,46,y+14,61,y-6),fill=(43,79,113),width=3)
        im.save(STORES/f'card-{j}.png')
def make_feed(shot,seq):
    a,n=DIALOG[shot];folder=STORES/shot;folder.mkdir(exist_ok=True)
    for i in range(n):
        f=folder/f'screen-{i+1:04d}.png'
        if f.exists():
            with Image.open(f) as im:assert im.size==seq.im.size
            continue
        t=(a+i+.5)/24
        im=seq.frame(t)
        ar=np.asarray(im)
        # Diffusion over the subpixel stripe and anti-reflection coating.
        ar=cv.GaussianBlur(ar,(5,5),.69 if a in (0,174) else .72)
        if a>=516:
            # Luminance trim for projector overlaps under the diffuser.
            gain=(1.-.046*np.sin(np.arange(ar.shape[1])*(.002621/seq.density))**2).astype("f")
            ar=(ar*gain[None,:,None]).astype('u1')
        assert cv.imwrite(str(f),cv.cvtColor(ar,cv.COLOR_RGB2BGR),[cv.IMWRITE_PNG_COMPRESSION,2])
        if i%35==0:print('Plate',shot,i,n,flush=True)
if __name__=='__main__':
    p=ib.Optical(2)
    hull=ib.Theater(1.5)
    hull.frame(32.31).resize((2346,1001),Image.Resampling.LANCZOS).save(STORES/'route-tiny.png')
    if not sys.argv[1:] or sys.argv[1] in ('pulse','consoles'):
        for j in range(len(STATIONS)):statpage(j)
        # Static side displays in the identifier close-up were recorded
        # separately. Preserve those two precise instrument states.
        for j in range(2):
            f=f'station-{j:02}.png'
            original=Path(__file__).resolve().parents[4]/'Props/Displays'/f
            if original.is_file():
                with Image.open(original) as im:assert im.size==(1664,936)
                (STORES/f).write_bytes(original.read_bytes())
            elif not (STORES/f).exists():
                (STORES/f).write_bytes((STORES/f'station-uhd-{j:02}.png').read_bytes())
        if sys.argv[1:]==['consoles']:sys.exit(0)
        accessories()
    for shot in sys.argv[1:] or DIALOG:
        make_feed(shot,p if shot in ('pulse','registry') else hull)
    print('Finalised panel states',sum(1 for f in STORES.rglob('*.png')))
