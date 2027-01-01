using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // The common vehicle frame is the centre of the separation plane,
        // 79.1 m over the site datum at hold down. The first-stage bells
        // extend to -64 m. +Y is the thrust axis. No source vehicle mesh.
        void CoreStage()
        {
            const int n=84;
            const double r=4.6;
            Sleeve(-61.18,-58.6,4.68,r,Carbon,n,true);
            Cylinder(-58.6,-6.38,r,Rolled,n);
            Cylinder(-58.58,-55.44,r+.022,DarkMetal,n);
            Cylinder(-55.44,-52.83,r+.022,Shield,n);
            Cylinder(-40.62,-38.96,r+.022,Shell,n);
            Sleeve(-37.7,-36.88,r+.022,r+.022,Red,n);
            Cylinder(-23.09,-22.93,r+.022,Orange,n);
            Cylinder(-13.36,-6.39,r+.05,Shield,n);
            Cylinder(-9.04,-8.79,r+.075,Steel,n);
            Cylinder(-6.39,-4.68,r,DarkMetal,n,true);
            Band(-5.68,r+.016,.22,Red,n);
            // Rolled welds are metric in the skin. Only wide joints and the
            // thermally isolated stiffening rings have separate geometry.
            BoosterCrown();
            foreach(double h in new[]{-52.34,-38.074,-25.13,-14.02}){
                Band(h,r+.024,.116,Fastened,n);
                Band(h-.078,r+.021,.023,Iron,n);
            }
            foreach(double h in new[]{-60.73,-58.61,-55.44,-52.85,-40.6,-38.95,-36.87,-13.36,-6.49,-4.70}){
                Band(h,r+.091,.133,Titanium,n);
                Band(h-.098,r+.09,.050,Iron,n);
            }
            // Reinforcing stringers on the two skirts.
            for(int k=0;k<72;k++){
                double a=Tau*k/72;
                var x=Tangent(a);var d=RadiusAt(a);
                Rect(4.645*d-59.89*Ey,.045*x,1.18*Ey,.060*d,k%4==0?Steel:Iron);
                Rect(4.651*d-10.66*Ey,.043*x,2.48*Ey,.053*d,Iron);
                if(k%3==1){
                    Rect(4.671*d-7.2*Ey,.205*x,.19*Ey,.06*d,Fog);
                    Rect(4.76*d-7.2*Ey,.137*x,.12*Ey,.035*d,Black);
                }
            }
            // Open lattice bay. The upper bells enter from above.
            for(int j=0;j<30;j++){
                D3 p=4.51*RadiusAt(Tau*j/30),q=4.51*RadiusAt(Tau*(j+.5)/30);
                Beam(p-4.70*Ey,p-.10*Ey,.18,.19,Steel);
                Pipe(p-4.64*Ey,q-.22*Ey,.067,DarkMetal,6);
                Pipe(q-.22*Ey,4.51*RadiusAt(Tau*(j+1)/30)-4.64*Ey,.067,DarkMetal,6);
                if(j%3==0){
                    D3 radial=RadiusAt(Tau*j/30);
                    var tangent=Tangent(Tau*j/30);
                    Rect(4.65*radial-.32*Ey,.18*tangent,.18*radial,.31*Ey,Iron);
                    Rect(4.82*radial-.36*Ey,.12*tangent,.05*radial,.1*Ey,Ochre);
                }
            }
            Band(-4.37,4.684,.47,Steel,n);
            Band(-.28,4.69,.50,Steel,n);
            Flange(-.02*Ey,Ey,4.69,4.33,Iron,n);
            Band(-.36,4.70,.088,Orange,n);
            Band(-.142,4.703,.048,Silver,n);
            // Four grid-fin pivot bosses.
            for(int j=0;j<4;j++){
                var d=RadiusAt(Tau*(j+.5)/4);
                var x=Tangent(Tau*(j+.5)/4);
                Rect(4.66*d-9.73*Ey,1.45*x,1.05*Ey,.28*d,Iron);
                Rect(4.94*d-9.73*Ey,1.19*x,.56*Ey,.16*d,Silver);
                Pipe(4.5*d-9.73*Ey,5.51*d-9.73*Ey,.42,Titanium,18,true);
            }
            // External feed ducts on two sides under segmented fairings.
            for(int j=0;j<2;j++){
                double a=Tau*(.233+.5*j);
                var d=RadiusAt(a);var x=Tangent(a);
                Rect(4.62*d-32.4*Ey,.49*x,.13*d,25.88*Ey,Steel);
                for(int k=-1;k<=1;k++){
                    var o=4.79*d+k*.282*x;
                    double rad=k==0?.124:.081;
                    Pipe(o-58*Ey,o-6.55*Ey,rad,k==0?Silver:Iron,9);
                    for(int h=0;h<10;h++){
                        var e=o+(-56.66+h*5.34)*Ey;
                        Pipe(e,e+.178*Ey,rad+.035,Steel,9);
                    }
                }
                for(int k=0;k<36;k++){
                    double h=-57.6+k*1.435;
                    Rect(4.85*d+h*Ey,.5*x,.058*Ey,.095*d,k%5==3?Charcoal:Titanium);
                }
            }
        }
        void FillInterface(int level)
        {
            var y=LaunchSite.FeedLevels[level]-LaunchTrajectory.StackMount;
            var center=V(4.432,y,.18);
            Box(center,.55,1.33,1.311,Shield);
            Pipe(center,center+.268*Ex,.631,Titanium,20);
            Pipe(center+.264*Ex,center+.338*Ex,.664,Steel,20,true);
            Pipe(center+.34*Ex,center+.393*Ex,.452,Carbon,16,true);
            for(int k=0;k<12;k++){
                var a=Tau*k/12;
                var pin=center+.338*Ex+.578*(Math.Cos(a)*Ey+Math.Sin(a)*Ez);
                Pipe(pin,pin+.032*Ex,.035,Silver,6,true);
            }
        }
        void BoosterDetails()
        {
            FillInterface(0);
            FillInterface(1);
            for(int k=0;k<24;k++){
                double angle=Tau*k/24;
                var r=RadiusAt(angle);var side=Tangent(angle);
                if(k%4==3){
                    Rect(4.85*r-60.39*Ey,.403*side,.24*Ey,.265*r,Iron);
                    Rect(5.115*r-60.39*Ey,.276*side,.183*Ey,.017*r,Orange);
                }
                else Rect(4.72*r-60.39*Ey,.215*side,.24*Ey,.14*r,k%3==1?Orange:Iron);
                Pipe(4.69*r-57.12*Ey,4.97*r-57.12*Ey,.127,Steel,8,true);
                if(k%3!=1)continue;
                // External autogenous pressurisation manifolds, disconnect
                // housings and pressure monitoring junctions.
                var top=-18.5+Math.Sin(2*angle)*9;
                var p=4.6*r;
                Duct(.076,Steel,7,p-59*Ey,4.93*r-58.71*Ey,4.93*r-57.79*Ey,
                    4.87*r+.41*side-56.2*Ey,4.87*r+.41*side-53.6*Ey,4.67*r+.32*side-52.9*Ey,
                    4.67*r+.32*side+top*Ey,p+top*Ey);
                for(int i=0;i<8;i++){
                    double y=Mix(-53,top,i/8.0);
                    Rect(4.73*r+.32*side+y*Ey,.132*side,.059*Ey,.072*r,Titanium);
                }
                Rect(4.69*r+top*Ey,.22*side,.39*Ey,.17*r,Fog);
                Rect(4.87*r+top*Ey,.17*side,.27*Ey,.026*r,Iron);
                Rect(4.90*r+(top+.11)*Ey,.11*side,.028*Ey,.01*r,Orange);
            }
            // Opposed gas thruster pairs establish and arrest the
            // free-booster turn after the main propulsion valves close.
            for(int m=-1;m<=1;m+=2)for(int j=0;j<2;j++){
                var q=V(4.71*m,j==0?-7.17:-55.91,0);
                Box(q,.271,.913,.886,Steel);
                Box(q+.163*m*Ex,.176,.754,.737,Iron);
                var outward=m*Ex;
                Tube(q+.186*outward,q+.477*outward,.083,.186,Nickel,12);
                Disc(q+.47*outward,outward,.174,Carbon,12);
                Ring(q+.471*outward,outward,.179,.023,Copper,13,4);
            }
            for(int i=0;i<7;i++){
                double y=-55+i*6.72;
                var a=RadiusAt(2.65+i*.11);
                Pipe(4.55*a+y*Ey,4.68*a+y*Ey,.32,Iron,18,true);
                Pipe(4.68*a+y*Ey,4.705*a+y*Ey,.264,Titanium,18,true);
                for(int j=0;j<8;j++){
                    var tip=4.72*a+y*Ey+.285*(Math.Cos(j*Tau/8)*Ey+Math.Sin(j*Tau/8)*Tangent(2.65+i*.11));
                    Pipe(tip-.05*a,tip,.036,Silver,5,true);
                }
            }
        }
        // Engine regeneratively cooled bells, recesses, support castings and
        // a dark cylindrical hot-gas path. The lighting disk carries the
        // engine's actual throttle, so a cut-off nozzle stays cold.
        void Bell(D3 exit,double r,double h,double throat,int n,bool large)
        {
            D3 P(double s)=>exit+s*h*Ey;
            // Smooth, shared normal extension on both sides of the lip. A
            // separate dark throat avoids a bright seal on a shut engine.
            double R(double t){
                double m=t/.52;
                return r-(r-throat)*(.492*m+.508*m*m);
            }
            int steps=large?11:7;
            for(int side=-1;side<=1;side+=2){
                uint metal=side<0?0x1A51463D:Annealed;
                double wall=side<0?.036*r:0;
                for(int k=0;k<=steps;k++){
                    double m=(double)k/steps;
                    var p=P(.52*m);
                    double radius=R(.52*m)-wall;
                    double slope=(r-throat)*(.492+1.016*m)/(.52*h);
                    double scale=side/Math.Sqrt(1+slope*slope);
                    for(int j=0;j<=n;j++){
                        var d=RadiusAt(Tau*j/n);
                        int v=Add(p+radius*d,scale*(d+slope*Ey),metal,r*Tau*j/n,m*.52*h);
                        if(k*j==0)continue;
                        if(side==1)Quad(v-n-2,v-n-1,v,v-1);
                        else Quad(v-n-2,v-1,v,v-n-1);
                    }
                }
            }
            Ring(exit,Ey,r*.979,.026*r,Annealed,n,5);
            Disc(P(.518),-1*Ey,throat-.016*r,Engine,n);
            Tube(P(.52),P(.66),throat,throat*1.06,Copper,n);
            Tube(P(.66),P(.79),throat*1.06,throat*1.82,Steel,n);
            Pipe(P(.79),P(1),throat*1.82,Charcoal,n,true);
            int count=large?8:5;
            for(int j=0;j<count;j++){
                double t=.017+.384*j*j/((count-1.0)*(count-1)),t1=t+.009;
                double delta=(j==0||j==count-1?.023:.012)*r;
                Tube(P(t),P(t1),R(t)+delta,R(t1)+delta,j==0?Iron:0x1A726B66,n);
            }
            Pipe(P(.482),P(.493),R(.482)+.026*r,Brass,n);
            Pipe(P(.58),P(.62),throat*1.39,Silver,n);
            Pipe(P(.83),P(.87),throat*2.0,Iron,n);
            // Visible plumbing changes direction at the thrust frame. Each
            // actuator rod nests into a return cylinder with a collar.
            for(int j=0;j<(large?4:2);j++){
                double a=j*Tau/(large?4:2)+.34;
                D3 d=RadiusAt(a);
                D3 bottom=P(.32)+R(.32)*d, high=P(.985)+.87*r*d;
                Pipe(bottom,high,.054*r,Silver,7);
                Pipe(Lerp(bottom,high,.38),Lerp(bottom,high,.74),.097*r,Iron,8);
                Pipe(Lerp(bottom,high,.36),Lerp(bottom,high,.403),.109*r,Steel,8);
                Pipe(P(.72)+r*.68*d,P(.96)+r*.68*d,.16*r,Titanium,7,true);
                if(!large)continue;
                var x=Tangent(a);
                Pipe(bottom-.084*r*x,bottom+.084*r*x,.052*r,Steel,10,true);
                for(int k=-1;k<=1;k+=2)
                    Loom(P(.703)+.705*r*d+.105*r*k*x,P(.333)+R(.333)*d+.076*r*k*x,
                        .144*r*d+.028*r*k*x,.013*r,k<0?Black:Copper,7);
                var c=P(.804)+.821*r*d;
                Rect(c,.046*r*d,.121*r*x,.024*h*Ey,Fog);
                for(int k=-1;k<=1;k+=2)
                    Stud(c+.036*r*d+k*.083*r*x,d,.021*r,Iron);
                for(int i=0;i<3;i++){
                    var g=RadiusAt(a+.38+i*.31);
                    var q=P(.077)+R(.077)*g;
                    Loom(q,P(.401)+R(.401)*g,.061*r*g,.011*r,Annealed,4);
                }
            }
            Duct(r*.041,Brass,6,P(.91)-.93*r*Ez,P(.76)-.89*r*Ez,P(.62)-.6*r*Ez,
                 P(.39)-.62*r*Ez,P(.30)-.71*r*Ez,P(.02)-r*Ez);
        }
        void EngineBay()
        {
            EngineThrustBay();
            for(int j=0;j<18;j++){
                var d=RadiusAt((j+.25)*Tau/18);
                Bell(3.43*d-64*Ey,.561,2.82,.164,16,false);
            }
            for(int k=0;k<=8;k++){
                var offset=k==8?default:1.827*RadiusAt((k+.125)*Tau/8);
                var socket=offset-61.238*Ey;
                Pipe(socket+.016*Ey,offset-61.18*Ey,.354,Iron,18,true);
                Tube(socket-.027*Ey,socket+.016*Ey,.349,.354,Titanium,18);
                Flange(socket-.027*Ey,-1*Ey,.349,.314,Copper,18);
                Ring(offset-61.306*Ey,Ey,.648,.034,Steel,20,6);
                for(int j=0;j<4;j++){
                    var lug=offset+.648*RadiusAt(Tau*(j+.5)/4);
                    Pipe(lug-61.306*Ey,lug-61.18*Ey,.031,Silver,6);
                }
            }
            Ring(-61.29*Ey,Ey,4.42,.084,Iron,48,6);
        }
        // Local X points away from the booster. Fin incidence is independent
        // of the roll of its pivot. All lattice slots are open geometry.
        void GridFin()
        {
            const double width=2.58,length=4.22;
            Rect(.28*Ex,.38*Ex,.18*Ey,.46*Ez,Titanium);
            for(int j=-1;j<=1;j+=2){
                Pipe(.08*Ex+j*.26*Ez,1.21*Ex+j*.96*Ez,.145,Steel,18);
                Box(.6+length*.5,0,width*.5*j,length+.15,.65,.12,Iron);
            }
            for(int x=0;x<=10;x++)
                Web((.6+length*x/10)*Ex,.5*width*Ez,x==0||x==10?.0575:.029,.321,0x025A5E60);
            for(int z=1;z<7;z++)
                Web((.6+length*.5)*Ex+width*(z/7.0-.5)*Ez,.5*length*Ex,.0275,.315,0x02717777);
            for(int m=-1;m<=1;m+=2){
                var edge=m*width*.5*Ez;
                var pivot=.61*Ex+m*.816*Ez;
                Pipe(pivot-.352*Ey,pivot+.352*Ey,.183,Annealed,14,true);
                Disc(pivot+.358*Ey,Ey,.121,Charcoal,14);
                Stud(pivot+.356*Ey,Ey,.062,Steel);
                Beam(edge+.61*Ex,pivot-.164*Ex,.133,.176,Steel);
                for(int i=0;i<=10;i++){
                    var o=edge+(.6+length*i/10)*Ex;
                    Rect(o+.062*m*Ez,.037*Ex,.322*Ey,.016*Ez,0x1B71787A);
                    Stud(o+.32*Ey,Ey,.034,Silver);
                }
                var hinge=.31*Ex+m*.491*Ez;
                Pipe(hinge-.076*Ez,hinge+.108*Ez,.273,Annealed,16,true);
                Pipe(hinge+.107*Ez,hinge+.137*Ez,.222,DarkMetal,16,true);
                Loom(pivot-.143*Ey,hinge-.137*Ey,-.122*Ey,.026,Black);
            }
        }
        void UpperStage()
        {
            FillInterface(2);
            FlankHardware();
            FlightInstruments();
            OrbitLight(V(-3.16,29.77,-2.327),V(-1.3,36,-1.42),V(-3.191,29.49,-2.341),Lamp);
            OrbitLight(V(2.10,29.69,3.234),V(1.19,37,1.36),V(2.138,29.467,3.312),Flood);
            const int n=84;
            Cylinder(.015,.86,4.61,Iron,n,true);
            Band(.219,4.659,.128,Steel,n);
            Cylinder(.86,6.88,4.58,Shield,n);
            Cylinder(6.88,28.46,4.58,Shell,n);
            Band(7.38,4.61,.358,Titanium,n);
            Band(7.946,4.61,.642,Red,n);
            Band(8.55,4.618,.15,Orange,n);
            Band(24.6,4.612,.186,Silver,n);
            Band(28.142,4.61,.635,Shield,n);
            Sleeve(28.46,29.46,4.59,4.221,Nickel,n,true);
            Sleeve(29.46,30.27,3.77,3.46,Carbon,n);
            Sleeve(30.24,31.67,3.478,2.36,Titanium,n);
            Band(31.65,2.39,.11,Ochre,n);
            Sleeve(31.66,32.068,2.353,2.213,DarkMetal,64);
            Band(31.91,2.292,.074,Steel,64);
            Flange(32.068*Ey,Ey,2.22,2.013,Iron,64);
            for(int k=0;k<8;k++){
                var d=RadiusAt(Tau*k/8);var e=Tangent(Tau*k/8);
                Rect(2.443*d+31.473*Ey,.233*d,.069*Ey,.289*e,Iron);
                for(int j=-1;j<=1;j+=2){
                    Rect(2.523*d+31.599*Ey+j*.265*e,.119*d,.149*Ey,.026*e,Iron);
                    Pipe(2.569*d+31.706*Ey+j*.228*e,2.569*d+31.706*Ey+j*.308*e,.112,Titanium,10,true);
                }
            }
            foreach(double y in new[]{.936,4.991,6.88,9.881,15.684,20.832,23.012,27.767}){
                Band(y,4.589,.116,y<7?Fastened:0x1BD8DAD6,n);
                Band(y+.076,4.588,.019,y<7?Iron:Framed,n);
            }
            for(int i=0;i<24;i++){
                double a=Tau*i/24;
                var d=RadiusAt(a);var e=Tangent(a);
                Rect(4.614*d+3.06*Ey,.055*d,.035*e,2.48*Ey,Iron);
                if(i%3==1){
                    var c=4.63*d+26.19*Ey;
                    Rect(c,.068*d,.41*e,.44*Ey,Fog);
                    Rect(c+.092*d,.046*d,.32*e,.33*Ey,Carbon);
                    for(int j=-1;j<=1;j+=2){
                        var o=c+j*.16*Ey+.18*d;
                        Tube(o,o+.147*d,.07,.142,Titanium,12);
                        Disc(o+.132*d,d,.119,Charcoal,12);
                    }
                }
                if(i%6==2){
                    d=RadiusAt(a+39*Rad);e=Tangent(a+39*Rad);
                    var p=4.7*d;
                    Pipe(p+1.1*Ey,p+28.44*Ey,.097,0x0290999D,32);
                    Pipe(p+1.1*Ey+.194*e,p+28.44*Ey+.194*e,.066,0x02536063,28);
                    for(int j=0;j<10;j++){
                        var line=p+(1.32+2.94*j)*Ey;
                        Rect(line+.10*e,.147*d,.245*e,.062*Ey,0x02636B6F);
                        Cover(line+.145*d+.10*e,.242*e,.059*Ey,.021,.011,0x02959799,Iron);
                        foreach(int side in (j==0?new[]{1}:new[]{-1,1})){
                            CapScrew(line+.156*d+(.10+.193*side)*e,d,.027,Iron,j%3==1);
                            double s=side;
                            var seat=line+.11*s*Ey;
                            Pipe(seat-.034*Ey,seat+.034*Ey,.105,0x023F4343,22);
                            Ring(seat+.036*s*Ey,Ey,.103,.006,Steel,26,6);
                        }
                        if((j&1)==0 && j<9){
                            var baseP=line+.836*Ey;
                            Pipe(baseP-.093*Ey,baseP+.093*Ey,.104,DarkMetal,28);
                            for(int k=-1;k<=1;k+=2){
                                var m=baseP+.116*k*Ey;
                                Pipe(m-.037*Ey,m+.037*Ey,.119,0x02767976,12,true);
                                Tube(m+.035*k*Ey,m+.08*k*Ey,.113,.098,Nickel,26);
                                Ring(m+.007*Ey,Ey,.117,.005,0x02A49679,24,5);
                                var v=baseP+.194*e+.069*k*Ey;
                                Pipe(v-.033*Ey,v+.033*Ey,.081,0x02868F92,24,true);
                            }
                            for(int k=-4;k<=4;k++)Ring(baseP+.015*k*Ey,Ey,.105,.007,Titanium,28,7);
                        }
                    }
                }
                Rect(3.2*d+29.83*Ey,.206*d,.149*e,.36*Ey,Steel);
                Pipe(3.5*d+29.88*Ey,2.3*d+31.74*Ey,.034,Silver,5);
            }
            // Reusable vehicle flank. Dark ceramic skirt under a bright
            // raceway, with manually placed vents and inspection disks.
            for(int i=0;i<4;i++){
                double a=Tau*(i+.13)/4;
                D3 d=RadiusAt(a),e=Tangent(a);
                Rect(4.622*d+14.36*Ey,.12*d,.264*e,9.86*Ey,Iron);
                Rect(4.735*d+14.36*Ey,.04*d,.244*e,9.82*Ey,Silver);
                for(int j=0;j<7;j++)Rect(4.773*d+(5.52+j*2.86)*Ey,.022*d,.25*e,.05*Ey,Steel);
                for(int j=0;j<3;j++){
                    var p=4.61*d+(.66+j*.22)*e+18.4*Ey;
                    Disc(p,d,.079,Iron);
                }
            }
            for(int side=0;side<2;side++){
                double a=130*Rad+side*Math.PI;
                AresW(4.607*RadiusAt(a)+16.97*Ey,Ey,Tangent(a),2.317,BlackInk,Signal,-4.607);
            }
            // Four small aft vanes, anchored above the skirt.
            for(int i=0;i<4;i++){
                double a=Tau*(i+.5)/4;
                var p=RadiusAt(a);var side=Tangent(a);
                D3 a0=4.55*p+1.21*Ey,a1=5.5*p+1.78*Ey,a2=5.5*p+2.39*Ey,a3=4.55*p+5.43*Ey;
                foreach(int j in new[]{-1,1}){
                    D3 h=j*.094*side;
                    Sheet(a0+h,a1+h,a2+h,a3+h,Carbon);
                }
                Beam(a1,a2,.19,.19,Steel);Beam(a2,a3,.17,.17,Iron);
            }
        }
        void UpperEngines()
        {
            for(int j=0;j<5;j++){
                var d=RadiusAt(Tau*(j+.08)/5);
                Bell(2.65*d-3.25*Ey,1.336,3.265,.273,32,true);
            }
            Cylinder(-.022,.015,.582,Steel,24,true);
            Sleeve(-.073,-.022,.571,.582,Iron,24);
            Flange(-.073*Ey,-1*Ey,.571,.531,Copper,24);
            Ring(-.104*Ey,Ey,1.093,.055,Steel,28,6);
            for(int j=0;j<8;j++){
                var lug=1.093*RadiusAt(Tau*(j+.5)/8);
                Pipe(lug-.104*Ey,lug+.015*Ey,.042,Titanium,7);
            }
        }
        void PayloadRetainer()
        {
            ClampHardware(.72,.086,.124);
            Pipe(-.228*Ez,.228*Ez,.089,Steel,10,true);
            for(int j=-1;j<=1;j+=2){
                var q=.124*j*Ez;
                var r=q-.086*Ex+.72*Ey;
                Beam(q,r,.104,.137,Ez,Steel);
                Beam(r,r-.23*Ex,.098,.107,Ez,Ochre);
            }
            Box(-.289,.72,0,.154,.128,.348,Iron);
            for(int s=-1;s<=1;s+=2){
                var q=-.086*Ex+.72*Ey+.124*s*Ez;
                var n=s*Ez;
                Pipe(q-.031*n,q+.071*n,.068,DarkMetal,20,true);
                CapScrew(q+.073*n,n,.039,Steel,true);
                CapScrew(q-.128*Ex+.054*Ey,Ey,.023,Iron,true);
            }
            Pipe(-.256*Ex+.737*Ey-.196*Ez,-.256*Ex+.737*Ey+.196*Ez,.06,Titanium,9,true);
        }
        // Half of an aeroshroud. Both curved surfaces, edge strips and
        // separating rails are visible as the shell rotates away.
        void ShellPanel()
        {
            const double start=-Math.PI*.5,arc=Math.PI;
            SkinPanels();
            void Section(double a,double b,double r,double t,uint colour){
                Tube(a*Ey,b*Ey,r,t,colour,48,false,start,arc);
                Tube(a*Ey,b*Ey,r-.16,t-.16,Blanket,48,false,start,arc,true);
                for(int side=-1;side<=1;side+=2){
                    D3 x=side*Ez;
                    Beam(.079*Ex+a*Ey+(r-.09)*x, .079*Ex+(b>46?b-.058:b)*Ey+(t-.09)*x,.144,.195,Ex,Brass);
                }
                Flange(b*Ey,Ey,t,t-.183,Iron,48,start,arc);
            }
            Flange(29.5*Ey,-1*Ey,4.52,4.295,Titanium,48,start,arc);
            Section(29.5,32.6,4.52,4.57,Shell);
            Section(32.6,33.1,4.57,4.57,Red);
            Section(33.1,42.7,4.57,4.57,Shell);
            Section(42.7,45.02,4.57,4.22,Shell);
            Section(45.02,46.55,4.22,3.77,Ceramic);
            for(int i=0;i<12;i++){
                var d=RadiusAt(start+arc*(i+.5)/12);
                Pipe(4.378*d+30.02*Ey,4.378*d+42.76*Ey,.075,Iron,6);
                Pipe(4.378*d+42.73*Ey,3.582*d+46.46*Ey,.077,Iron,6);
                if(i%2==0){
                    var position=4.56*d+(i%4==0?41.6:34.4)*Ey;
                    Pipe(position,position+.051*d,.181,Steel,12,true);
                    Disc(position+.054*d,d,.116,Slate);
                }
            }
            for(int n=0;n<5;n++){
                double y=31.36+n*2.89;
                Tube(y*Ey,(y+.062)*Ey,4.39,4.39,Copper,44,false,start,arc,true);
                for(int i=-1;i<=1;i+=2){
                    Rect(.166*Ex+y*Ey+i*4.541*Ez,.135*Ex,.214*Ey,.061*Ez,Steel);
                    Rect(.167*Ex+y*Ey+i*4.608*Ez,.085*Ex,.11*Ey,.016*Ez,Iron);
                }
            }
            // Flush access hatches, split-line fasteners, pyro cable tray and
            // pressure equalisation vents leave the insulation panels visible.
            for(int k=0;k<22;k++){
                double angle=start+arc*(k+.5)/22;
                var d=RadiusAt(angle);var e=Tangent(angle);
                foreach(double height in new[]{32.241,33.423,42.459}){
                    var q=4.571*d+height*Ey;
                    Pipe(q-.028*d,q+.022*d,.042,Nickel,6,true);
                    Disc(q+.024*d,d,.016,Iron,5);
                }
                if(k==2||k==6||k==11||k==17)Inspection(4.558*d+35.957*Ey,e,Ey,.354,.516,Shell,k==11);
                if(k%5==2){
                    var p=4.579*d+41.711*Ey;
                    for(int m=-1;m<=1;m++)Rect(p+.086*m*Ey,.021*d,.252*e,.019*Ey,Iron);
                }
            }
            for(int k=0;k<2;k++){
                double height=k==0?37.127:40.168;
                Tube(height*Ey,(height+.017)*Ey,4.578,4.578,Framed,48,false,start,arc);
            }
            // The articulated tunnel docks with the pressure hatch at
            // the forward end of the capsule. Both halves have escape doors.
            var hatch=V(4.538,44.679,0);
            Pipe(hatch-.764*Ex,hatch-.065*Ex,.964,Shell,40,true);
            Pipe(hatch-.091*Ex,hatch-.047*Ex,.917,Steel,40,true);
            Pipe(hatch-.065*Ex,hatch-.035*Ex,.831,Ceramic,40,true);
            Ring(hatch-.028*Ex,Ex,.776,.028,DarkMetal,40,6);
            Ring(hatch-.032*Ex,Ex,.711,.018,Silver,40,6);
            Pipe(hatch-.049*Ex,hatch-.023*Ex,.423,Titanium,32,true);
            Disc(hatch-.012*Ex,Ex,.342,Glazed,32);
            Ring(hatch-.019*Ex,Ex,.359,.019,Iron,32,6);
            for(int k=0;k<18;k++){
                double phi=Tau*k/18;
                var v=Math.Cos(phi)*Ey+Math.Sin(phi)*Ez;
                var cap=hatch+.877*v;
                Pipe(cap-.052*Ex,cap-.031*Ex,.034,DarkMetal,7,true);
                if(k%6==2){
                    var edge=Cross(Ex,v);
                    Rect(hatch+.573*v-.028*Ex,.024*Ex,.042*v,.083*edge,Orange);
                }
            }
            var vent=V(4.27,36.13,-1.862);
            Box(vent,.38,.651,.733,Steel);
            Pipe(vent+.13*Ex,vent+.423*Ex,.261,Titanium,15,true);
            Pipe(vent+.332*Ex,vent+.482*Ex,.297,DarkMetal,15,true);
            Disc(vent+.484*Ex,Ex,.218,Black,15);
            const double mark=-48*Rad;
            AresW(4.593*RadiusAt(mark)+39.159*Ey,-1*Tangent(mark),Ey,1.127,BlackInk,Signal,4.593);
            for(int i=0;i<6;i++){
                double angle=.22+i*.189;
                var d=RadiusAt(angle);
                Rect(4.578*d+39.63*Ey,.066*Tangent(angle),1.88*Ey,.024*d,i==0?Red:Paper);
            }
        }
        void AbortTower()
        {
            EscapeDetails();
            Sleeve(46.56,48.4,3.76,2.91,Shell,76);
            Sleeve(48.4,50.3,2.91,1.24,Shell,76);
            Band(48.392,2.959,.080,Steel,72);
            Sleeve(50.26,50.76,1.24,.693,Carbon,56,true);
            Cylinder(50.76,55.3,.698,Shell,42,true);
            Sleeve(55.3,57.64,.698,.038,Red,42,true);
            Cylinder(57.64,57.96,.041,Iron,8,true);
            Band(51.04,.724,.25,Red,48);
            Band(54.74,.731,.197,Red,48);
            for(int k=0;k<4;k++){
                double a=Tau*(k+.23)/4;
                var d=RadiusAt(a);
                var side=Tangent(a);
                var p=.54*d+52.46*Ey;
                var q=1.58*d+51.27*Ey;
                Tube(p,q,.114,.437,Iron,16);
                Disc(q+.018*Unit(q-p),Unit(q-p),.392,Engine,16);
                Ring(q,Unit(q-p),.423,.035,Steel,16,5);
                Rect(.716*d+53.16*Ey,.106*d,.098*side,1.42*Ey,Steel);
                var x=3*d+48.2*Ey;
                Pipe(x,x+.118*d,.175,Glass,12,true);
            }
        }

        // Instrument housings are rigidly bolted to the upper stage. The
        // virtual entrance pupil sits ahead of the protective window. For
        // the adapter, the film camera is 1.49 m further up/out along its
        // virtual mount. The hardware stays below the departing shell.
        void OpticalStation(D3 eye,D3 aim,double setback)
        {
            var a=Unit(aim-eye);
            var d=Unit(V(eye.X,0,eye.Z));
            var e=Cross(Ey,d);
            var s=Unit(Cross(a,d));
            var h=Cross(a,s);
            var window=eye-setback*a;
            var body=window-.228*a;
            var heel=body-.197*a;
            var foot=4.536*d+(body.Y-.331*a.Y)*Ey;
            Cover(foot,.307*e,.441*Ey,.134,.116,Charcoal,Titanium);
            Cover(foot+.114*d,.24*e,.374*Ey,.097,.053,Framed,Steel);
            for(int k=-1;k<=1;k+=2){
                var f=foot+.161*d+.152*k*e;
                for(int t=-1;t<=1;t+=2)Stud(f+.297*t*Ey,d,.029,Iron);
                Beam(f-.12*a,heel+.119*k*e,.054,.068,e,Steel);
                Beam(f-.24*a,body+.119*k*e,.061,.094,e,Titanium);
                Beam(f+.25*a,body+.102*k*e,.047,.093,e,Composite);
                Loom(f+.276*a,body+.082*k*e,-.154*a+.042*k*e,.018,k<0?Copper:Black,5);
            }
            var yoke=body-.128*a;
            Rect(yoke,.153*s,.131*h,.092*a,Iron);
            Pipe(yoke-.181*s,yoke+.181*s,.088,Titanium,12,true);
            Cover(heel,.153*s,.132*h,.047,.175,Ceramic,Framed);
            Tube(body-.033*a,body+.122*a,.138,.113,Shield,16);
            Pipe(window-.124*a,window-.033*a,.112,Iron,16);
            Pipe(window-.033*a,window,.122,Silver,16);
            Disc(window+.001*a,a,.119,Charcoal,16);
            Disc(window+.003*a,a,.089,Glazed,20);
            Ring(window+.005*a,a,.094,.006,Nickel,18,4);
            for(int j=0;j<3;j++){
                var p=yoke+(.029*j-.033)*a;
                Rect(p+.136*h,.139*s,.014*h,.007*a,DarkMetal);
            }
        }

        // Quarter-turn latches along an elastomer gasket. Used on pressure
        // ports, avionics panels and the shroud checkout recesses.
        void Inspection(D3 p,D3 x,D3 y,double w,double t,uint face,bool grille)
        {
            var n=Unit(Cross(x,y));
            double r=Math.Min(w,t)*.284;
            Cover(p,w*x,t*y,r,.038,Titanium,Charcoal);
            Cover(p+.038*n,(w-.021)*x,(t-.021)*y,.92*r,.009,Iron,Steel);
            Cover(p+.047*n,(w-.041)*x,(t-.041)*y,.86*r,.015,face,Steel);
            p+=.062*n;
            for(int k=-1;k<=1;k+=2){
                for(int j=-1;j<=1;j+=2)Stud(p+(w-.081)*j*x+(t-.112)*k*y,n,.0155,Iron);
                if(!grille){
                    var f=p+(t-.128)*k*y-.041*x;
                    SheetAt(f+.003*n,.291*w*x,.037*y,DarkMetal);
                    Rect(f+.013*n,.189*w*x,.009*y,.012*n,Steel);
                }
            }
            if(!grille)return;
            var b=p+.006*n;
            SheetAt(b,.638*w*x,.505*t*y,Charcoal);
            for(int j=-3;j<=3;j++){
                var q=b+.143*t*j*y;
                SheetAt(q+.021*n,.628*w*x,.041*t*y+.019*n,Steel);
            }
        }

        void FlankHardware()
        {
            OrbitLight(V(-5.45,27.13,-3.3),V(-4.20,21.87,-2.34),V(-5.181,27.312,-3.101),Flood);
            OpticalStation(V(-5.377,26.86,-3.24),V(-33.19,-52.76,-20.58),.118);
            OpticalStation(V(-6.4,10.32,-2.75),V(-9.85,-23.72,-7.13),.124);
            OpticalStation(V(-1.5,13.96,-6.1),V(-1.61,39.3,-2.65),.115);
            OpticalStation(V(-4.13,28.47,-2.51),V(.17,39.13,.72),.102);
            // Left-hand instrumentation bay. A close grazing view from an
            // adjacent station should resolve conduits, strain relief at the
            // connector, recesses, stand-offs and staggered fairing seams.
            foreach(double angle in new[]{98.1,149.6,245.4}){
                var d=RadiusAt(angle*Rad);
                var x=Tangent(angle*Rad);
                var panel=4.61*d;
                var pipe=4.73*d;
                for(int k=-1;k<=1;k+=2){
                    var o=panel+.147*k*x;
                    Rect(o+14.92*Ey,.021*x,11.59*Ey,.048*d,Steel);
                    Rect(o+14.92*Ey,.047*x,11.59*Ey,.011*d,Iron);
                    var q=pipe+.081*k*x;
                    Pipe(q+3.42*Ey,q+26.33*Ey,k==1?.072:.044,k==1?0x02898D8Eu:DarkMetal,24);
                    Duct(.042,Steel,6,q+26.33*Ey,q+26.81*Ey,q+.236*k*x+27.853*Ey,q+.249*k*x+28.28*Ey,q+.249*k*x+28.28*Ey-.229*d);
                }
                for(int k=0;k<13;k++){
                    var q=pipe+(3.479+k*1.891)*Ey;
                    Rect(q,.181*x,.048*Ey,.094*d,k%4==1?Charcoal:Titanium);
                    // See UmbilicalFairings for the paired washer and screw sets.
                    if((k+1)%4==0){
                        D3 tee=q+.083*x+.291*Ey;
                        Pipe(tee-.093*x,tee+.261*x,.059,Steel,9);
                        var p=tee+.49*x-.071*d;
                        Cover(p-.065*d,.243*x,.364*Ey,.084,.126,Fog,Iron);
                        Cover(p+.062*d,.193*x,.278*Ey,.053,.046,Steel,DarkMetal);
                        Pipe(p+.051*d,p+.144*d,.091,Charcoal,10,true);
                        Disc(p+.145*d,d,.064,Copper,10);
                        Loom(tee-.121*x,p-.312*Ey+.106*d,.211*d-.219*Ey,.0245,Black);
                    }
                }
                Inspection(panel-.03*d+2.627*Ey,x,Ey,.339,.484,Framed,true);
                for(int j=0;j<2;j++)
                    Inspection(4.562*RadiusAt((angle-7.72)*Rad)+(j==0?1.731:22.51)*Ey,
                        Tangent((angle-7.72)*Rad),Ey,.41,.569,j==0?Shield:Shell,j!=0);
            }
            // The vehicle skin is close to the original rolled shell, with a
            // slight paint difference between adjacent access covers.
            for(int i=0;i<36;i++){
                double a=(i+.5)*Tau/36;
                var d=RadiusAt(a); var e=Tangent(a);
                SheetAt(4.592*d+3.844*Ey,.014*e,2.941*Ey,DarkMetal);
                SheetAt(4.594*d+27.137*Ey,.008*e,1.516*Ey,Fog);
                if(i%3!=0)continue;
                var p=4.61*d+.492*Ey;
                Cover(p,.235*e,.178*Ey,.052,.091,Titanium,Iron);
                Pipe(p+.058*d,p+.107*d,.095,Charcoal,12,true);
                Stud(p+.108*d,d,.051,Silver);
                var c=4.579*d+25.147*Ey;
                Rect(c,.212*e,.091*Ey,.024*d,Fog);
                SheetAt(c+.026*d,.176*e,.069*Ey,Charcoal);
                for(int k=-1;k<=1;k+=2)SheetAt(c+.036*d+.031*k*Ey,.166*e,.012*Ey+.01*d,Steel);
            }
            // Upper separation interface. Overlapping heat shields at the
            // shoulder line, ribs and a pair of redundant wiring looms.
            for(int k=0;k<24;k++){
                double a=(k+.5)*Tau/24;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=3.803*d+29.49*Ey;
                var q=2.717*d+31.282*Ey;
                Beam(p,3.519*d+30.271*Ey,.031,.067,e,Steel);
                Beam(3.519*d+30.271*Ey,q,.029,.061,e,Iron);
                if(k%3==0){
                    var c=3.532*d+30.188*Ey;
                    for(int j=-1;j<=1;j+=2){
                        var u=.091*j*e;
                        Loom(c+u,p+u,.108*d+.054*Ey,.027,j==1?Black:Ochre,6);
                        Loom(c+u,q+u,.198*d+.247*Ey,.026,j==1?Titanium:Charcoal,7);
                        Stud(p+u,Ey,.037,Silver);
                    }
                    Cover(c,.202*e,.087*Ey,.026,.145,Charcoal,Steel);
                }
            }
            Ring(29.575*Ey,Ey,3.955,.057,DarkMetal,64,4);
            Ring(29.553*Ey,Ey,4.187,.043,Copper,64,4);
            Band(29.98,3.598,.116,Fastened,78);
            Band(31.844,2.32,.116,Fastened,56);
        }

        void BoosterCrown()
        {
            // The closure is deliberately lower than the five vacuum bells
            // which recess inside this truss. A newly exposed dome, lift lugs,
            // feed elbows and independent release seats remain with the core.
            Sleeve(-4.675,-4.379,4.172,3.739,Annealed,60);
            Sleeve(-4.379,-4.092,3.739,3.074,Rolled,60);
            Sleeve(-4.092,-3.866,3.074,2.119,Rolled,60);
            Sleeve(-3.866,-3.762,2.119,.817,Titanium,60);
            Cylinder(-3.779,-3.735,.818,Charcoal,32,true);
            Ring(-3.717*Ey,Ey,.623,.039,Steel,32,5);
            Ring(-4.661*Ey,Ey,4.162,.078,Iron,64,5);
            for(int k=0;k<15;k++){
                double a=Tau*(k+.5)/15;
                var d=RadiusAt(a);var e=Tangent(a);
                D3 p=4.119*d-4.564*Ey;
                Beam(p,3.076*d-4.092*Ey,.079,.094,e,Titanium);
                Beam(3.076*d-4.092*Ey,2.119*d-3.866*Ey,.073,.071,e,Steel);
                Beam(2.119*d-3.866*Ey,.817*d-3.762*Ey,.069,.057,e,Silver);
                Stud(.683*d-3.743*Ey,Ey,.046,Iron);
                if(k%3==0){
                    var q=2.087*d-3.846*Ey;
                    Tube(q,q+.137*Ey,.203,.179,Charcoal,12,true);
                    Pipe(q+.129*Ey,q+.171*Ey,.194,Silver,12,true);
                    Duct(.033,Iron,7,q+.035*Ey,q+.25*Ey,q+.763*d+.194*Ey,4.088*d-4.177*Ey,p);
                    for(int j=-1;j<=1;j+=2){
                        var b=p+j*.269*e;
                        CylinderAt(b,.242,.159,.073);
                        Loom(b+.17*Ey,q+.164*e,.241*Ey,.026,j<0?Brass:Steel);
                    }
                }
                // Closed sections above and below the ventilated ring are
                // lined. The brace occupies the structural web in the middle.
                var z=4.592*d;
                Rect(z-.347*Ey,.116*d,.149*e,.289*Ey,Steel);
                var c=4.718*d-.402*Ey;
                Cover(c,.173*e,.227*Ey,.048,.052,Iron,Steel);
                for(int j=-1;j<=1;j+=2){
                    var h=c+.061*d+j*.14*Ey;
                    Stud(h,d,.042,Silver);
                    var b=4.448*d-.369*Ey+j*.181*e;
                    Loom(b,b-.102*d-.719*Ey,.142*j*e-.061*d,.015,Black,5);
                }
                var inner=4.473*d-2.68*Ey;
                Beam(inner+.674*e,inner-.674*e,.077,.063,d,Steel);
                if(k%3==1){
                    var b=4.364*d-3.63*Ey;
                    Pipe(b-.53*Ey,b+.44*Ey,.202,Charcoal,9,true);
                    Pipe(b+.401*Ey,b+.467*Ey,.212,Silver,9,true);
                    Duct(.049,Brass,6,b+.47*Ey,b+.72*Ey,b+.613*e+.878*Ey,b+.613*e+2.839*Ey,b+3.213*Ey);
                }
            }
            Sleeve(-4.601,-4.139,4.315,4.315,Iron,70);
            Sleeve(-.51,-.025,4.333,4.333,Composite,70);
            Flange(-4.138*Ey,Ey,4.683,4.318,DarkMetal,70);
            Flange(-.523*Ey,-1*Ey,4.683,4.328,DarkMetal,70);
            Band(-4.43,4.687,.116,Fastened,84);
            Band(-.247,4.706,.116,Fastened,84);
            void CylinderAt(D3 pos,double h,double r,double cap){
                var q=pos+h*Ey;
                Tube(pos,q,r*.73,r,Iron,8);
                Pipe(q,q+cap*Ey,r,Steel,8,true);
            }
        }
        void EngineThrustBay()
        {
            // Thick annular fire barrier, served by overlapping removable
            // panels. Service runs terminate at the existing engine mounts.
            Ring(-61.283*Ey,Ey,2.576,.072,Steel,48,6);
            Ring(-61.358*Ey,Ey,4.482,.074,Annealed,64,6);
            Band(-61.294,4.657,.226,Annealed,84);
            Flange(-61.407*Ey,-1*Ey,4.657,4.422,Annealed,84);
            for(int k=0;k<36;k++){
                double a=Tau*(k+.746)/36;
                var d=RadiusAt(a); var e=Tangent(a);
                var wall=4.301*d-61.272*Ey;
                var t=4.453*d-61.383*Ey;
                Beam(wall-.037*Ey,t-.113*d,.128,.147,e,Iron);
                Stud(t,-1*Ey,.041,Titanium);
                var p=3.43*RadiusAt((k*.5+.25)*Tau/18)-61.282*Ey;
                if(k%2==1){
                    var q=2.682*RadiusAt((k*.5+.25)*Tau/18)-61.268*Ey;
                    Beam(wall,q,.066,.096,e,Annealed);
                    continue;
                }
                Pipe(p,p+.10*Ey,.367,DarkMetal,13);
                Flange(p,-1*Ey,.367,.304,Annealed,13);
                Duct(.044,Iron,6,p,p-.196*Ey,wall-.177*Ey,wall);
                var cap=wall-.093*Ey;
                Pipe(cap,wall+.072*Ey,.153,Titanium,8,true);
                Disc(cap-.007*Ey,-1*Ey,.089,Charcoal,8);
            }
        }

        void SkinPanels()
        {
            // Separate radially cut composite skins. The lap seams are only
            // a few millimetres proud of the base surface. The split halves
            // have machined lands, paired latches and a flush cable recess.
            const double start=-Math.PI*.5;
            for(int j=0;j<8;j++){
                double a=start+Math.PI*j/8;
                if(j%3==0)
                    Tube(33.124*Ey,42.665*Ey,4.574,4.574,j==0?0x01DDDFD9u:0x01E1E1DCu,6,false,a,Math.PI/8);
                if(j==0)continue;
                double gap=j==1||j==6?.009:.004;
                var d=RadiusAt(a);var x=Tangent(a);
                SheetAt(4.576*d+37.922*Ey,gap*x,4.742*Ey,j==1?Steel:0x01BEC3C4);
                Beam(4.572*d+42.72*Ey,4.216*d+45.036*Ey,.012,.021,x,Framed);
                if(j%2==0)continue;
                var n=Unit(d+.151*Ey);
                var up=Cross(n,x);
                var c=4.381*d+43.906*Ey;
                Cover(c,.307*x,.192*up,.093,.028,Nickel,DarkMetal);
                Cover(c+.028*n,.281*x,.165*up,.078,.013,Shell,Steel);
                for(int m=-1;m<=1;m+=2){
                    Stud(c+.041*n+.216*m*x,n,.024,Iron);
                    var s=.088*m*up;
                    SheetAt(c+.043*n+s,.113*x,.014*up,Slate);
                }
            }
            for(int m=-1;m<=1;m+=2){
                var a=86.155*Rad*m;
                var d=RadiusAt(a);var x=Tangent(a);
                var g=4.58*d;
                SheetAt(g+37.83*Ey,.103*x,4.659*Ey,Framed);
                SheetAt(g+.002*d+37.83*Ey,.081*x,4.659*Ey,Charcoal);
                var p=g+.015*d+.131*m*x;
                Pipe(p+31.27*Ey,p+42.717*Ey,.031,DarkMetal,7);
                var q=g+.023*d-.14*m*x;
                Pipe(q+33.173*Ey,q+42.717*Ey,.014,Copper,6);
                const double first=33.58;
                for(int k=0;k<10;k++){
                    var o=g+(first+.947*k)*Ey;
                    Rect(o,.185*x,.034*Ey,.053*d,Nickel);
                    Rect(o+.051*d,.081*x,.047*Ey,.009*d,Iron);
                    for(int t=-1;t<=1;t+=2)
                        Stud(o+.053*d+.132*t*x,d,.015,Charcoal);
                }
                for(int k=0;k<3;k++){
                    double y=34.477+3.792*k;
                    var b=g-.312*m*x+y*Ey;
                    Cover(b-.052*d,.167*x,.209*Ey,.058,.086,Steel,Framed);
                    Cover(b+.034*d,.125*x,.176*Ey,.027,.023,Charcoal,Iron);
                    Pipe(b+.042*d,b+.079*d,.088,Titanium,12,true);
                    Stud(b+.079*d,d,.055,Charcoal);
                    Loom(b+.14*m*x+.061*d,p+(y+.518)*Ey,.113*d+.097*Ey,.017,Iron);
                }
                var h=3.853*d+46.162*Ey;
                Beam(p+42.701*Ey,4.246*d+45.042*Ey,.056,.058,x,Titanium);
                Beam(4.246*d+45.042*Ey,h,.056,.061,x,Titanium);
            }
            // Recessed vent stacks and a gas sample tap. Narrow slats cast
            // genuine grazing-angle shadows; blank space is left for the mark.
            var r=RadiusAt(-57*Rad);
            var ventEdge=Tangent(-57*Rad);
            var vent=4.557*r+41.184*Ey;
            Inspection(vent,ventEdge,Ey,.364,.289,Shell,true);
            var port=4.57*RadiusAt(-27.388*Rad)+40.762*Ey;
            var f=RadiusAt(-27.388*Rad);
            var tangent=Tangent(-27.388*Rad);
            Pipe(port-.036*f,port+.041*f,.212,Steel,24,true);
            Pipe(port+.039*f,port+.052*f,.178,Shield,22,true);
            Tube(port+.048*f,port+.073*f,.129,.112,Silver,18);
            Disc(port+.075*f,f,.114,DarkMetal,18);
            Stud(port+.075*f,f,.056,Steel);
            for(int j=0;j<8;j++){
                double a=j*Tau/8;
                Stud(port+.043*f+.194*(Math.Cos(a)*tangent+Math.Sin(a)*Ey),f,.012,Iron);
            }
            for(int k=0;k<6;k++){
                double y=32.343+k*2.009;
                uint c=k==0||k==5?Fastened:0x1BCED1D0;
                Tube(y*Ey,(y+.116)*Ey,4.581,4.581,c,48,false,start,Math.PI);
                if(k!=0&&k!=5)continue;
                Tube((y-.023)*Ey,(y-.008)*Ey,4.579,4.579,Steel,48,false,start,Math.PI);
            }
            for(int j=0;j<12;j++){
                double a=start+Math.PI*(j+.5)/12;
                var n=RadiusAt(a);var u=Tangent(a);
                var o=4.436*n+43.184*Ey;
                Pipe(o-.036*n,o+.082*n,.117,Nickel,12,true);
                Disc(o+.086*n,n,.093,Iron,12);
                var lip=4.537*n+30.046*Ey;
                Rect(lip,.249*u,.097*Ey,.044*n,Steel);
                for(int k=-1;k<=1;k+=2)
                    Stud(lip+k*.181*u+.043*n,n,.027,Iron);
            }
            // Insulated interior quilt, retaining battens and crossed
            // tension stays resolved through the exposed side of a half.
            for(int i=0;i<12;i++){
                double a=start+i*Math.PI/12;
                if(i%3==0){
                    Tube(30.016*Ey,32.535*Ey,4.347,4.359,0x10B5AE9A,4,false,a,Math.PI/12,true);
                    Tube(32.614*Ey,42.677*Ey,4.391,4.391,0x10CEC4AB,4,false,a,Math.PI/12,true);
                }
                if(i==0)continue;
                var d=RadiusAt(a);var e=Tangent(a);
                Beam(4.368*d+30.166*Ey,4.38*d+42.652*Ey,.031,.036,e,Iron);
                if(i%2==0)continue;
                for(int z=0;z<4;z++){
                    double y=31.421+z*2.88;
                    var x=4.369*RadiusAt(a-.112);
                    var q=4.369*RadiusAt(a+.112);
                    Beam(x+y*Ey,q+(y+2.791)*Ey,.027,.03,e,Steel);
                    Beam(q+y*Ey,x+(y+2.791)*Ey,.028,.027,e,Iron);
                }
            }
        }

        void EscapeDetails()
        {
            Band(54.183,.702,.116,Fastened,48);
            Band(52.656,.708,.116,Fastened,48);
            Band(51.361,.712,.116,Fastened,48);
            Band(46.674,3.726,.116,Fastened,78);
            Ring(48.394*Ey,Ey,2.918,.055,Titanium,74,4);
            Flange(46.56*Ey,-1*Ey,3.756,3.528,Charcoal,76);
            Sleeve(46.562,48.399,3.534,2.696,Blanket,54);
            Sleeve(48.399,50.255,2.701,1.116,Blanket,54);
            for(int j=0;j<12;j++){
                double a=Tau*(j+.24)/12;
                var d=RadiusAt(a);var e=Tangent(a);
                var b=3.747*d+46.592*Ey;
                var q=2.913*d+48.378*Ey;
                Beam(b,q,.034,.032,e,Framed);
                Beam(q,1.269*d+50.28*Ey,.037,.042,e,Steel);
                if(j%2!=0)continue;
                Beam(3.542*d+46.59*Ey,2.696*d+48.425*Ey,.074,.079,e,Iron);
                Beam(2.696*d+48.425*Ey,1.088*d+50.281*Ey,.072,.081,e,DarkMetal);
                var p=2.982*d+48.244*Ey;
                var n=Unit(d+.462*Ey);
                Cover(p-.03*n,.267*e,.114*Cross(n,e),.051,.086,Steel,Iron);
                for(int k=-1;k<=1;k+=2)
                    Stud(p+.056*n+.188*k*e,n,.024,Charcoal);
            }
            for(int j=0;j<4;j++){
                double a=Tau*(j+.23)/4;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=.54*d+52.46*Ey;
                var q=1.58*d+51.27*Ey;
                var direction=Unit(q-p);
                Tube(p+.158*direction,q-.019*direction,.132,.404,0x1A353637,16,false,0,Tau,true);
                for(int k=-1;k<=1;k+=2){
                    var b=.728*d+52.628*Ey+.158*k*e;
                    var f=Lerp(p,q,.58)+.278*k*e;
                    Beam(b,f,.057,.052,e,Steel);
                    Loom(f,b,.084*d+.077*k*e,.023,k>0?Black:Brass,6);
                }
            }
        }

        void FlightInstruments()
        {
            // Close stations look along the stage, exposing the backs of
            // standoff brackets and the thermal strips beneath the raceways.
            // Spans stay clear of the logotype and the swept shroud.
            foreach(double deg in new[]{99.4,149.3,158.9}){
                var n=RadiusAt(deg*Rad);var x=Tangent(deg*Rad);
                double from=deg<120?15.801:2.012;
                double to=deg<120?24.04:24.341;
                double z=deg<120?.219:.246;
                var g=4.604*n;
                var stem=g+z*n;
                for(int k=0;k<5;k++){
                    double height=Mix(from,to,k*.247);
                    var c=stem+height*Ey;
                    var s=height*Ey+g+.334*x;
                    Cover(s-.063*n,.167*x,.137*Ey,.041,.149,Framed,Iron);
                    Rect(c-.113*n+.179*x,.243*x,.049*Ey,.043*n,Titanium);
                    for(int j=-1;j<=1;j+=2){
                        var foot=s+.098*j*x+.088*n;
                        Stud(foot,n,.024,DarkMetal);
                        Rect(c+.111*j*x,.031*x,.08*Ey,.067*n,Charcoal);
                        Stud(c+.112*j*x+.068*n,n,.019,Silver);
                    }
                    var bottom=c-.14*n+.444*x;
                    Pipe(bottom-.104*n,bottom+.026*n,.037,Steel,9,true);
                    Loom(c+.083*n-.088*x,bottom+.026*n,.062*n+.187*Ey,.017,Black);
                    SheetAt(s+.088*n-.062*Ey,.059*x,.019*Ey,k==1?Ochre:Silver);
                }
                var upper=g+.474*x+(to+.316)*Ey;
                Pipe(upper-.082*n,upper+.088*n,.094,Iron,14,true);
                Pipe(upper+.065*n,upper+.147*n,.078,Silver,11,true);
                Loom(stem+to*Ey,upper+.148*n,.103*n+.096*Ey,.021,Charcoal,8);
            }
            // Exposed instrumentation: shielded split connectors, insulated
            // patches and louvered access covers on opposite tank segments.
            foreach(double az in new[]{108.96,144.5,165.04}){
                var n=RadiusAt(az*Rad);
                var x=Tangent(az*Rad);
                bool forward=az<120;
                double y=forward?18.373:5.851;
                var p=4.542*n+y*Ey;
                Cover(p,.344*x,.441*Ey,.106,.062,forward?0x01D1D2D0u:0x01555A5Cu,Iron);
                Cover(p+.063*n,.308*x,.402*Ey,.086,.012,Charcoal,Silver);
                Cover(p+.076*n,.286*x,.374*Ey,.073,.028,forward?Ceramic:Composite,Iron);
                for(int k=-1;k<=1;k+=2){
                    var h=p+.104*n+.158*k*x;
                    for(int j=-1;j<=1;j+=2)
                        Stud(h+.306*j*Ey,n,.015,Iron);
                    var c=h+.107*Ey;
                    Pipe(c,c+.077*n,.079,Iron,11,true);
                    Pipe(c+.077*n,c+.114*n,.065,Silver,11,true);
                    Stud(c+.112*n,n,.038,DarkMetal);
                    var d=h-.147*Ey;
                    SheetAt(d+.003*n,.10*x,.061*Ey,Carbon);
                    for(int r=-1;r<=1;r++)SheetAt(d+.013*n+.038*r*Ey,.097*x,.008*Ey+.012*n,Steel);
                    var outlet=h+.287*Ey+.028*n;
                    Loom(c+.108*n,outlet,.081*n+.028*k*x,.011,k==1?Iron:Brass,8);
                }
                var plug=p-.681*Ey;
                Pipe(plug,plug+.071*n,.126,DarkMetal,16,true);
                Pipe(plug+.069*n,plug+.093*n,.101,Steel,14,true);
                Disc(plug+.094*n,n,.067,Glazed,12);
                for(int k=0;k<4;k++){
                    double a=Tau*(k+.5)/4;
                    Stud(plug+.074*n+.11*(Math.Sin(a)*x+Math.Cos(a)*Ey),n,.012,Silver);
                }
                double height=forward?18:4.067;
                var strip=4.591*RadiusAt((az+3.621)*Rad)+height*Ey;
                var side=Tangent((az+3.621)*Rad);
                SheetAt(strip,2.613*Ey,-.058*side,forward?0x1BD1D2D0u:0x1B44484Du);
            }
            // Staggered ceramic blankets around the black interstage are
            // nominally the same colour, with distinct edge laps.
            for(int k=0;k<6;k++){
                double a=(141.1+4.91*k)*Rad;
                var x=Tangent(a);var d=RadiusAt(a);
                var p=4.587*d+3.82*Ey;
                SheetAt(p,.005*x,2.706*Ey,0x01484A4A);
                foreach(double y in new[]{2.401,3.187,3.98,4.757,5.53}){
                    var c=4.592*d+.197*x+y*Ey;
                    SheetAt(c,.207*x,.006*Ey,0x01484A4A);
                    Disc(c-.117*x+.003*d,d,.021,0x0252595B,8);
                }
            }
        }
    }
}
