"""Single-ear console headsets, boom intercom, switches and weather cover."""
from finishes import *
from math import pi
leather=matte('Ear cushion • worn leather','282828',.456,.014,.667,'brown_leather',2.951)
ferric=shade('Nickel','999B94',.273,.784,.449)
cablecoat=shade('Pressed PVC','27292B',.418,.055,.267)
mesh=shade('Microphone foam','272727',.83,0,.621,3.72)
pwrsave=shade('Muted key','A84824',.456,.123,.331)
def commset(b,fine=False):
    # z = 0 at hanger centreline, headband suspended from a mushroom peg.
    # Headband is a smooth beam with variable cross-section and covered spring.
    for x in (-.004,.004):
        pts=[(x,.094*cos(t),.141*sin(t)-.002)for t in np.linspace(0.0,pi,53)]
        b.cable(pts,.00151,ferric)
    for j in (-1,1):
        b.cube((0,.094*j,-.021),(.024,.011,.058),cablecoat,.004,n=2)
        for u in (-1,1):
            b.cylinder((u*.006,.094*j,-.094),(u*.006,.094*j,-.044),.00213,ferric,14)
        for y in (-.019,.012):
            b.cylinder((-.012,.094*j,y-.01),(.012,.094*j,y-.01),.002488,gun,13)
    u,v=np.meshgrid(np.linspace(-.5,.5,8),np.linspace(.492,pi-.492,33))
    b.grid(np.stack((u*.024,.096*np.cos(v),.145*np.sin(v)),2),rubber)
    for o in (-.011,.011):
        b.cable([(o,.096*cos(v),.145*sin(v))for v in np.linspace(.492,pi-.492,43)],.00134,leather)
    b.cube((0,.094,-.084),(.047,.022,.021),key,.008,n=3)
    b.cube((0,.082,-.084),(.062,.019,.029),leather,.009,n=3)
    b.cube((0,-.094,-.091),(.018,.016,.068),rubber,.004)
    center=np.array((0,-.094,-.137))
    for l,u,r,m in [(.006,.018,.043,rubber),(-.009,.006,.0411,key),(-.012,-.009,.04,ferric),
        (-.016,-.012,.0374,soot),(-.019,-.016,.024,cablecoat)]:
        b.cylinder(center+np.array([0,l,0]),center+np.array([0,u,0]),r,m,44,.00131)
    b.hoop(center+.024*np.array([0,1,0]),Y,.032,.0129,leather,56,14)
    b.cylinder(center+.018*np.array([0,1,0]),center+.024*np.array([0,1,0]),.027,mesh,44)
    b.cylinder(center-.023*np.array([0,1,0]),center-.019*np.array([0,1,0]),.015,gun,40,.0012)
    for i in (-1,1):
        b.cable([(i*.009,-.094,-.073),(i*.031,-.095,-.101),(i*.045,-.097,-.137)],.0029,soot)
        b.cylinder((.037*i,-.095,-.136),(.047*i,-.095,-.136),.0062,rail,20,.001)
    end=(-.158,-.057,-.248)
    b.cable(bezier4((0,-.116,-.137),(-.043,-.124,-.182),(-.083,-.085,-.214),end),.0038,cablecoat)
    b.cylinder((-.132,-.067,-.234),(-.149,-.06,-.242),.0051,ferric,20)
    b.cylinder((-.149,-.06,-.242),(-.175,-.052,-.256),.0099,mesh,26,.0041)
    b.cable(bezier4((0,-.104,-.177),(.012,-.119,-.322),(.016,-.027,-.366),(.008,.111,-.366)),.00222,cablecoat)
    if fine:
        for i in range(14):
            b.hoop((0,-.104,-.168-.00377*i),Z,.00311,.00057,rubber,12,5)
def basephone(b,pos,angle):
    t=b.local(pos,rz(angle))
    t.cube((0,0,.016),(.163,.244,.032),rubber,.009,n=2)
    t.cube((0,0,.042),(.161,.239,.054),key,.0134,rx(.113),2)
    t.cube((.029,.061,.075),(.079,.043,.002),unlit,.00088,rx(.113))
    for i in range(4):
        for k in range(4):
            t.cube((.005+k*.017,.009-.019*i,.072-.0021*i),(.014,.016,.0091),ivory if k!=3 else pwrsave,.0015,rx(.113))
    for i in range(5):
        t.cube((.007+.012*i,-.084,.060),(.0033,.017,.00254),soot,.0007,rx(.113))
    for j in [-1,1]:
        t.cube((-.049,.086*j,.089+.009*j),(.058,.063,.067),rubber,.021,n=3)
        t.cube((-.048,.085*j,.073+.009*j),(.061,.062,.023),key,.008,n=2)
    t.cube((-.049,.0,.116),(.039,.16,.023),rubber,.009,rx(.085),3)
    # Droop into a cable well on the stationary side of the handset, then
    # turn through 150 degrees. Both the plug and socket are attached.
    pts=bezier4((-.065,-.113,.083),(-.068,-.154,.067),(-.071,-.144,.023),(-.081,-.143,.0098),20)
    for u in np.linspace(0,1,618):
        v=u*pi*.867
        a=2*pi*31*u
        cc=.00611*cos(a)
        pts.append((-.081-(.061+cc)*sin(v),-.143+(.078+cc)*(1.-cos(v))-.86*cc,.0098+.00614*sin(a)))
    pts+=bezier4(pts[-1],(-.111,.009,.009),(-.097,.014,.022),(-.076,.014,.022),19)[1:]
    t.cable(pts,.001643,cablecoat,False,2)
    t.cylinder((-.083,.014,.022),(-.092,.014,.022),.00477,rubber,21,.000717)
    for j in range(5):
        t.cylinder((-.067+j*.005,-.117,.104),(-.067+j*.005,-.1183,.104),.00112,hole,11)
    # Bell volume, hook switch and low-voltage return.
    t.cube((.032,.096,.078),(.057,.008,.005),soot,.0014)
    t.cube((.041,.096,.081),(.016,.009,.006),rubber,.001)
    t.cable(bezier4((-.022,.118,.023),(-.017,.208,.018),(.06,.159,.006),(.053,.265,.017)),.00204,wire)
    for i in (0,1):
        t.cube((.009+.041*i,.082,.078),(.009,.0028,.001612),standby if i else green,.00041)
def deskmic(b,pos):
    t=b.local(pos)
    t.cube((0,0,.011),(.071,.102,.023),rubber,.0069,n=2)
    t.cube((0,-.026,.024),(.041,.028,.009),key,.0038)
    t.cube((0,-.032,.029),(.012,.0019,.00077),green)
    t.cylinder((0,.023,.018),(0,.023,.053),.01031,soot,24,.00167)
    t.cable(bezier4((0,.023,.051),(0,.023,.274),(.01,-.07,.285),(.008,-.137,.289)),.00466,cablecoat)
    t.cylinder((.008,-.129,.289),(.008,-.171,.292),.0074,soot,26,.00166)
    t.cylinder((.008,-.143,.290),(.008,-.146,.291),.00775,stoplamp,26,.001)
    t.cylinder((.008,-.163,.291),(.008,-.207,.294),.0134,mesh,26,.00588)
