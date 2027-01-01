using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // Close-range fittings, in metres. The counterbore, washer and
        // internal hexagon are different surfaces and take their own shadow.
        void CapScrew(D3 p,D3 n,double r,uint finish,bool safety=false)
        {
            n=Unit(n);
            D3 axis=r*n;
            Pipe(p-.075*axis,p+.16*axis,r*1.27,DarkMetal,12,true);
            Pipe(p+.146*axis,p+.317*axis,r*1.144,Steel,12,true);
            Pipe(p+.314*axis,p+.774*axis,r,finish,12);
            Tube(p+.774*axis,p+.867*axis,r,.899*r,finish,12);
            var top=p+.867*axis;
            Flange(top,n,.9*r,.46*r,finish,12);
            Tube(p+.47*axis,top,r*.467,r*.467,Iron,6,false,0,Tau,true);
            Disc(p+.471*axis,n,.471*r,Charcoal,6);
            if(safety){
                var side=Ortho(n);var right=Cross(n,side);
                // Torque stripe across head and witness washer.
                Rect(top+.665*r*side,.237*r*side,.077*r*right,.011*axis,Orange);
                Rect(top-.256*axis+.993*r*side,.022*r*side,.076*r*right,.234*axis,Orange);
                Rect(p+.318*axis+1.061*r*side,.097*r*side,.077*r*right,.009*axis,Orange);
            }
        }
        void Ferrule(D3 p,D3 n,double r,uint cover)
        {
            n=Unit(n);
            D3 a=r*n;
            Pipe(p-.032*a,p+.229*a,r*1.63,Steel,16,true);
            Pipe(p+.206*a,p+.74*a,r*1.46,cover,6,true);
            Pipe(p+.729*a,p+1.29*a,r*1.221,Nickel,12,true);
            for(int k=0;k<3;k++)
                Pipe(p+(.79+.18*k)*a,p+(.832+.18*k)*a,1.243*r,Iron,12);
            Tube(p+1.27*a,p+1.6*a,1.22*r,r*.963,cover,12);
        }
        // Trunnions and the link for the sealed position transducer turn
        // with the hooks. The centre of the hardened pad is the load path.
        void CaptureLink()
        {
            var tip=V(-.063,.661,0);
            foreach(int j in new[]{-1,1}){
                var side=j*Ez;
                var pivot=tip+.142*side;
                Pipe(pivot-.052*side,pivot+.018*side,.061,Iron,18,true);
                CapScrew(pivot+.018*side,side,.037,Nickel,true);
                var edge=tip-.129*Ex+.128*side;
                Pipe(edge-.048*side,edge+.013*side,.037,Steel,16,true);
                CapScrew(edge+.013*side,side,.021,Iron);
                // Lightening recesses in each side of the rotating clevis.
                var a=.143*side+.153*Ey-.015*Ex;
                var b=.143*side+.491*Ey-.047*Ex;
                var along=Unit(b-a);
                var cross=Unit(Cross(along,side));
                Cover(.5*(a+b)-.005*side,.026*cross,.144*along,.017,.007,0x02434B55u,Steel);
                for(int k=0;k<3;k++){
                    var q=a+(.068+.102*k)*along;
                    Pipe(q,q+.005*side,.019,Iron,14,true);
                    Disc(q+.0053*side,side,.013,0x02101417u,12);
                }
                var spindle=.243*side;
                Flange(spindle,side,.118,.078,Titanium,24);
                Pipe(spindle-.01*side,spindle+.009*side,.084,Steel,20,true);
                var stop=V(-.021,.336,.032*j);
                Pipe(stop-.072*Ey,stop+.064*Ey,.018,DarkMetal,14,true);
                Pipe(stop-.041*Ey,stop+.023*Ey,.019,Silver,14);
            }
            Box(-.179,.701,0,.127,.009,.208,Titanium);
            for(int j=-1;j<=1;j+=2)CapScrew(V(-.175,.705,.062*j),Ey,.019,Iron,true);
            Duct(.008,0x00242B30u,9,V(-.043,.497,.016),V(.055,.512,.018),
                V(.083,.437,.018),V(.041,.194,.015),V(.064,.13,.015),V(.064,.068,.015));
        }
        void ReceiverDetail()
        {
            // Split spring energiser, narrow sealing lands, and a series of
            // radial contamination grooves inside the 2.15 m guide sleeve.
            Ring(-.025*Ey,Ey,2.139,.006,Nickel,112,6);
            Band(-.114,2.131,.017,CarbonCloth,112);
            Band(-.139,2.134,.012,DarkMetal,112);
            for(int j=0;j<32;j++){
                double a=Tau*(j+.5)/32;
                var d=RadiusAt(a);var e=Tangent(a);
                var b=2.122*d-.061*Ey;
                Cover(b,.147*e,.023*Ey,.011,.012,j%4==0?0x02AC9561u:0x027B8385u,Iron);
                for(int k=-1;k<=1;k+=2)Stud(b+.012*d+.108*k*e,d,.0095,Charcoal);
            }
        }
        void ApproachDetail()
        {
            Band(-.077,2.301,.019,Charcoal,96);
            Ring(-.06*Ey,Ey,2.286,.011,0x02B19868u,96,6);
            Ring(-.277*Ey,Ey,2.296,.019,0x0220262Cu,96,6);
            for(int i=0;i<16;i++){
                var a=Tau*(i+.5)/16;
                var d=RadiusAt(a);var x=Tangent(a);
                var c=2.417*d-.636*Ey;
                // Terminal block catches the paired signal and reference leads.
                Rect(c-.089*d,.066*Ey,.17*x,.063*d,Iron);
                Cover(c-.048*d,.202*x,.079*Ey,.023,.061,0x02737A79u,Charcoal);
                Cover(c+.015*d,.081*x,.045*Ey,.012,.011,0x021F2528u,Iron);
                var u=2.317*d-.32*Ey;
                for(int k=-1;k<=1;k+=2){
                    var f=c+.131*k*x;
                    Pipe(f-.037*d,f+.029*d,.044,Steel,16,true);
                    Ferrule(f+.021*d,Ey,.017,Iron);
                    var t=u+.084*k*x+.079*d;
                    Ring(t,d,.033,.0041,Nickel,16,5);
                    CapScrew(u-.122*k*x+.128*Ey+.03*d,d,.017,DarkMetal);
                    CapScrew(c+.173*k*x+.014*d,d,.014,Titanium);
                }
                if((i&1)!=0)continue;
                var panel=2.317*d-.454*Ey;
                // Ground strap and bonded crimp connectors.
                var a1=panel+.162*x+.012*d;
                var a2=c+.046*x+.031*d;
                Loom(a1,a2,.077*d,.007,0x02AE8457u,8);
                CapScrew(a1,d,.013,Silver);
                CapScrew(a2,d,.012,Titanium);
            }
            for(int i=0;i<8;i++){
                var a=Tau*i/8;
                var d=RadiusAt(a);var x=Tangent(a);
                var trunnion=2.476*d-.321*Ey;
                for(int j=-1;j<=1;j+=2){
                    var outside=j*x;
                    var p=trunnion+.343*outside;
                    Pipe(p-.013*outside,p+.009*outside,.083,DarkMetal,20,true);
                    CapScrew(p+.009*outside,outside,.042,0x02949386u,true);
                    var baseP=2.587*d-.472*Ey+.301*outside;
                    CapScrew(baseP,d,.019,Iron,true);
                    var shoe=2.206*d-.576*Ey;
                    var start=shoe+.159*outside-.059*Ey+.127*d;
                    var end=3.996*d-3.73*Ey+.159*outside;
                    var axis=Unit(end-start);
                    Pipe(start,end,.017,j<0?0x021A2023u:0x02626967u,12,true);
                    Ferrule(start,axis,.018,Nickel);
                    Ferrule(end,-1*axis,.018,Iron);
                    for(int k=0;k<4;k++){
                        double h=.21+.214*k;
                        var p1=Lerp(start,end,h);
                        var inner=Lerp(2.185*d-.57*Ey,4.05*d-3.78*Ey,h);
                        Beam(p1,inner,.049,.034,axis,0x026A747Au);
                        Pipe(p1-.022*axis,p1+.022*axis,.026,Steel,12);
                    }
                }
            }
        }
        void ServiceCollarDetail()
        {
            // Keep the face of the passive coupling clear. The strain gauges
            // live beside each shoe, inside the radially swept clamp envelope.
            Band(-6.793,2.161,.019,DarkMetal,104);
            Ring(-7.009*Ey,Ey,2.154,.009,Nickel,104,6);
            Band(-6.748,2.148,.014,Nickel,104);
            for(int i=0;i<8;i++){
                double a=i*Tau/8;
                var d=RadiusAt(a);var x=Tangent(a);
                var shoe=2.352*d-6.848*Ey;
                for(int k=-1;k<=1;k+=2){
                    var c=shoe+.158*k*x-.002*d;
                    CapScrew(c,d,.022,0x02949A99u,true);
                    var e=2.126*d+.314*k*x;
                    var probe=e-6.623*Ey;
                    Cover(probe,.068*x,.05*Ey,.019,.035,0x02686C69u,DarkMetal);
                    var end=probe+.039*d+.018*k*x;
                    CapScrew(end,d,.021,Titanium);
                    var lower=2.153*d-6.69*Ey+.231*k*x;
                    Loom(end,lower,.065*d,.007,Black,7);
                    Pipe(lower-.01*d,lower+.043*d,.016,Nickel,10,true);
                }
                double mid=a+Tau/16;
                var outD=RadiusAt(mid);var outX=Tangent(mid);
                var terminus=2.192*outD-.279*outX-6.319*Ey;
                Pipe(terminus-.04*outD,terminus+.051*outD,.055,Iron,16,true);
                Ferrule(terminus+.033*outD,Unit(outD+.96*Ey),.029,Steel);
                // Tie down the heater leads beside the service blankets.
                for(int k=0;k<3;k++){
                    var p=2.136*outD+(k-1)*.291*outX-6.322*Ey;
                    if(k==0)continue;
                    var y=p+.175*Ey;
                    Pipe(y-.053*outD,y+.042*outD,.021,Steel,14,true);
                    CapScrew(y+.042*outD,outD,.014,DarkMetal);
                }
                for(int m=-1;m<=1;m+=2){
                    var anchor=2.101*outD-.512*outX-4.566*Ey+(.787-.119*m)*Ey+.073*m*outX;
                    Pipe(anchor-.284*outD,anchor+.033*outD,.042,Iron,12,true);
                    Ferrule(anchor,-1*Ey,.019,Nickel);
                }
                var line=2.101*outD-.418*outX-4.566*Ey;
                foreach(double y in new[]{.719,1.297}){
                    var tip=line+y*Ey;
                    Pipe(tip-.181*outD,tip+.028*outD,.038,0x026D767Eu,12,true);
                }
            }
            // Replace polygonal lip silhouettes with intersecting turned
            // nozzle forgings. The thermal discolouration follows the bells.
            for(int k=0;k<6;k++){
                double a=k*Tau/6;
                var d=RadiusAt(a);var x=Tangent(a);
                var p=1.634*d-7.86*Ey;
                Ring(p,Ey,.262,.027,0x1A9B6340u,42,9);
                Tube(p+.028*Ey,p+.34*Ey,.269,.155,0x1A817467u,40);
                Tube(p+.012*Ey,p+.24*Ey,.242,.148,0x1A392C24u,40,false,0,Tau,true);
                for(int i=0;i<5;i++)Ring(p+(.054+i*.039)*Ey,Ey,.258-i*.0142,.0061,
                    i==0?0x1ABC9170u:0x1A826E59u,36,5);
                for(int m=-1;m<=1;m+=2){
                    var t=p+.133*m*x+.419*Ey;
                    Pipe(t-.059*Ey,t+.268*Ey,.024,Steel,12,true);
                    Ferrule(t+.21*Ey,Ey,.022,0x027B6E57u);
                }
            }
        }
    }
}
