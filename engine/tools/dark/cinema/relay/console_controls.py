"""AresW D-104 flight console and R-87 service keyboard.
The plate, moulded key tops, animation and key tests use one metric layout.
Usage IDs refer to USB HID Page 07. No operating system input is read or sent.
"""
from dataclasses import dataclass
from itertools import combinations
from math import sin,cos,pi
import json
PITCH=19.05
TOTAL=4.0
MAKE=2.0
BREAK=1.62
@dataclass(frozen=True)
class Key:
    index:int
    hid:int
    label:str
    x:float
    y:float
    u:float
    v:float
    row:int
    @property
    def span(self):return (self.u*PITCH-1.24,self.v*PITCH-1.24)
    @property
    def bars(self):
        if self.u>6:return (50.,0.)
        if self.u>=2:return (11.91,0.)
        if self.v>=2:return (0.,11.91)
        return (0.,0.)
    @property
    def slope(self):return (-3.5,-2.,.5,4.,7.,6.)[self.row]
    @property
    def color(self):
        if self.hid==41:return 'oxide'
        if self.hid in (40,88):return 'petrol'
        if (4<=self.hid<=39 or 44<=self.hid<=56 or 89<=self.hid<=99):return 'stone'
        return 'ink'
def keys(full=True):
    units=22.5 if full else 18.25
    start=-units*.5
    a=[]
    def add(hid,s,u,x,y,v=1):
        a.append(Key(len(a),hid,s,(start+x+.5*u)*PITCH,(y+(v-1)*.5-2.75)*PITCH,u,v,int(y)))
    def row(y,x,seq):
        for k in seq:
            if isinstance(k,str):
                assert len(k)==1 and k.isalpha()
                k=(4+ord(k)-65,k)
            hid,text,*dims=k
            u=dims[0] if dims else 1
            add(hid,text,u,x,y,dims[1] if len(dims)>1 else 1)
            x+=u
        return x
    assert row(0,0,[(224,'Ctrl',1.25),(227,'Sys',1.25),(226,'Alt',1.25),(44,' ',6.25),(230,'Alt',1.25),
                    (231,'Sys',1.25),(101,'Menu',1.25),(228,'Ctrl',1.25)])==15
    assert row(1,0,[(225,'Shift',2.25),*'ZXCVBNM',(54,'<\n,'),(55,'>\n.'),(56,'?\n/'),(229,'Shift',2.75)])==15
    assert row(2,0,[(57,'Caps Lock',1.75),*'ASDFGHJKL',(51,':\n;'),(52,'"\n\''),(40,'Enter',2.25)])==15
    assert row(3,0,[(43,'Tab',1.5),*'QWERTYUIOP',(47,'{\n['),(48,'}\n]'),(49,'|\n\\',1.5)])==15
    assert row(4,0,[(53,'~\n'+chr(96)),*((30+i,t+'\n'+str((i+1)%10)) for i,t in enumerate('!@#$%^&*()')),
                    (45,'_\n-'),(46,'+\n='),(42,'Backspace',2)])==15
    add(41,'Esc',1,0,5.5)
    for j in range(12):add(58+j,'F'+str(j+1),1,2+j+(j//4)*.5,5.5)
    row(5.5,15.25,[(70,'Print\nScr'),(71,'Scroll\nLock'),(72,'Pause\nBreak')])
    row(4,15.25,[(73,'Ins'),(74,'Home'),(75,'PgUp')])
    row(3,15.25,[(76,'Del'),(77,'End'),(78,'PgDn')])
    add(82,'↑',1,16.25,1)
    row(0,15.25,[(80,'←'),(81,'↓'),(79,'→')])
    if full:
        row(4,18.5,[(83,'Num\nLock'),(84,'/'),(85,'*'),(86,'-')])
        row(3,18.5,[(95,'7\nHome'),(96,'8\n↑'),(97,'9\nPgUp')])
        row(2,18.5,[(92,'4\n←'),(93,'5'),(94,'6\n→'),(87,'+',1,2)])
        row(1,18.5,[(89,'1\nEnd'),(90,'2\n↓'),(91,'3\nPgDn')])
        row(0,18.5,[(98,'0   Ins',2),(99,'.\nDel'),(88,'Enter',1,2)])
    assert len(a)==len({x.hid for x in a})==(104 if full else 87)
    return tuple(a)
def limit(mm):return max(0.,min(TOTAL,float(mm)))
class Board:
    """Local animation controls. Retains concurrent closures and modifier state."""
    def __init__(self,full=True):
        self.keys=keys(full)
        self.pos={k.hid:0. for k in self.keys}
        self.pressed=set();self.locks={83:False,57:False,71:False}
    def stroke(self,hid,mm):
        if hid not in self.pos:raise KeyError(hid)
        x=self.pos[hid]=limit(mm)
        if hid not in self.pressed and x>=MAKE:
            self.pressed.add(hid)
            if hid in self.locks:self.locks[hid]=not self.locks[hid]
            return (hid,'make')
        if hid in self.pressed and x<=BREAK:
            self.pressed.remove(hid)
            return (hid,'break')
    def report(self):
        mods=sum(1<<(i-224) for i in self.pressed if 224<=i<232)
        held=tuple(sorted(i for i in self.pressed if i<224))
        return bytes((mods,0,*((1,)*6 if len(held)>6 else held+(0,)*(6-len(held)))))
    def check(self):
        gaps=[]
        for a,b in combinations(self.keys,2):
            gaps.append(max(abs(a.x-b.x)-(a.span[0]+b.span[0])*.5,abs(a.y-b.y)-(a.span[1]+b.span[1])*.5))
        assert min(gaps)>1.2
        n=0
        for k in self.keys:
            for _ in range(2):
                events=[self.stroke(k.hid,d) for d in (0,.8,1.99,2.,2.22,4,4.5,2.36,1.84,1.62,1.5,0)]
                assert [v for v in events if v]==[(k.hid,'make'),(k.hid,'break')]
                assert self.pos[k.hid]==0
                n+=1
        assert not any(self.locks.values()) and self.report()==bytes(8)
        self.stroke(224,2.1);self.stroke(225,3.81);self.stroke(4,2.8)
        assert self.report()==bytes((3,0,4,0,0,0,0,0))
        self.stroke(224,0);self.stroke(225,0);self.stroke(4,0)
        for hid in range(4,11):self.stroke(hid,4)
        assert self.report()[2:]==bytes([1]*6)
        for hid in range(4,11):self.stroke(hid,0)
        return dict(units='millimetres',pitch=PITCH,total=TOTAL,make=MAKE,release=BREAK,switch_count=len(self.keys),
            settled=True,cycles=n,minimum_plan_gap=round(min(gaps),4),pairs=len(gaps),usage_page=7,
            modifier_combination=True,boot_record_rollover=True,stabilised=[k.hid for k in self.keys if any(k.bars)],
            keys=[dict(usage=k.hid,pos_xy=[round(k.x,4),round(k.y,4)],units=[k.u,k.v],legend=k.label,
                  profile=k.row,tilt_deg=k.slope,stabiliser_half_span_mm=k.bars) for k in self.keys])
class Pointer:
    """Private simulation state for the mouse, with signed quadrature accumulation."""
    def __init__(self):
        self.button=0;self.phase=0;self.wheel=0;self.remainder=[0.,0.]
    def click(self,channel,closed):
        assert channel in (0,1,2)
        self.button=(self.button&~(1<<channel))|(int(bool(closed))<<channel)
        return self.button
    def move(self,dx_mm,dy_mm,cpi=1000):
        delta=[dx_mm,dy_mm];d=[]
        for n in range(2):
            q=self.remainder[n]+delta[n]*cpi/25.4
            d.append(int(round(q)));self.remainder[n]=q-d[-1]
        return d
    def step(self,n):
        self.wheel+=n;self.phase=(self.wheel%24)*pi/12
        return self.wheel,self.phase
    def check(self):
        assert self.move(25.4,-25.4)==[1000,-1000]
        assert self.click(0,1)==1 and self.click(1,1)==3 and self.click(2,1)==7
        for idx in (2,0,1):self.click(idx,0)
        assert self.button==0 and self.step(24)==(24,0)
        assert self.step(-24)==(0,0)
        return dict(buttons=3,cpi=1000,detents=24,channels_verified=True,dimensions_mm=[62.,113.,38.])
if __name__=='__main__':
    output=dict(full=Board().check(),service=Board(False).check(),pointer=Pointer().check())
    print([(k,v.get('switch_count',v.get('buttons')))for k,v in output.items()])
    import os
    from pathlib import Path
    dest=Path(os.environ['SOL_FEATURE'])/'validation'
    dest.mkdir(exist_ok=True,parents=True)
    (dest/'controls.json').write_text(json.dumps(output,indent=1,ensure_ascii=False),'utf8')
