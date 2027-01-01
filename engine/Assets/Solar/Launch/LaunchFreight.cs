using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchFinish;
using static Wspace.LaunchSite;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        void ReceptionYard(D3 p,double width,double length,double height,int doors,uint colour,bool windows)
        {
            double a=width*.5,b=length*.5;
            Box(p-3.797*Ey,width,7.587,length,Stone);
            Box(p-.238*Ey,width+.254,.486,length+.251,Concrete);
            for(int j=-1;j<=1;j+=2){
                for(int k=0;k<2;k++){
                    var side=k==0?Ex:Ez;var along=k==0?Ez:Ex;
                    var w=k==0?a:b;var v=k==0?b:a;
                    var c=p+j*w*side;
                    var slope=c+12.681*j*side-8.928*Ey;
                    Sheet(c-v*along,c+v*along,slope+(v+12.681)*along,slope-(v+12.681)*along,Stone);
                }
            }
            double l=width*.699,d=length*.394;
            var o=p+.147*length*Ez;
            Box(o+height*.5*Ey,l,height,d,colour);
            Box(o+(height-.387)*Ey,l+.297,.669,d+.395,SteelBlue);
            Box(o+(height+.128)*Ey,l+1.438,.381,d+1.47,Iron);
            if(windows){
                for(int j=0;j<2;j++){
                    var q=o+(.369+j*.364)*height*Ey;
                    Box(q,l+.581,height*.207,d+.631,WindowRow);
                    Box(q+.116*height*Ey,l+1.226,.329,d+1.315,Steel);
                }
            }else{
                double span=l/doors;
                double h=.713*height;
                for(int j=0;j<doors;j++){
                    var row=o+(j+.5-doors*.5)*span*Ex-.5*d*Ez;
                    Box(row+.5*h*Ey,span-1.819,h,.695,SteelBlue);
                    Box(row+.464*h*Ey-.428*Ez,span-2.945,h*.896,.36,Louver);
                    Box(row+.611*h*Ey-.613*Ez,span-3.141,.924,.183,Glass);
                    Box(row+(h+.267)*Ey-1.555*Ez,span-1.717,.34,3.537,Steel);
                }
            }
            for(int j=-1;j<=1;j+=2){
                RoofCooler(o+.284*l*j*Ex+(height+.313)*Ey,3.166);
                LightPole(p+j*(a-4.575)*Ex-(b-4.129)*Ez,-j*Ex,10.43,true);
            }
        }
        // West service enclave. An intermittent desert catchment needs a
        // clean-up train and a place for storm water to stand, even while the
        // pad is closed. The reclaimed water is isolated from the potable bank.
        // The inner fence and the gate road stay outside this civil works area.
        void Reclamation(D3 origin)
        {
            void Platform(D3 a,double x,double z,uint top)
            {
                Box(a-4.021*Ey,x,8.028,z,Stone);
                Box(a-.118*Ey,x+.12,.262,z+.12,top);
                for(int i=0;i<4;i++){
                    var side=(i%2==1?1:-1)*(i<2?Ex:Ez);
                    var axis=i<2?Ez:Ex;
                    double span=i<2?z*.5:x*.5;
                    var peak=a+(i<2?x*.5:z*.5)*side;
                    var toe=peak+11.67*side-8.32*Ey;
                    Sheet(peak-span*axis,peak+span*axis,toe+(span+11.67)*axis,toe-(span+11.67)*axis,Stone);
                }
            }
            void Guard(D3 a,D3 b)
            {
                int m=(int)Math.Ceiling(Magnitude(b-a)/2.98);
                for(int i=0;i<=m;i++){
                    var q=a+(i/(double)m)*(b-a);
                    Pipe(q,q+1.04*Ey,.042,Iron,5);
                }
                for(int i=1;i<=2;i++)Pipe(a+.511*i*Ey,b+.511*i*Ey,.047,i==2?Ochre:Steel,6);
            }
            void Clarifier(D3 o,double r,int number)
            {
                // Settling tanks with a toothed peripheral weir, centre
                // well and a travelling scraper bridge resting on the rim.
                Pipe(o-.092*Ey,o+2.249*Ey,r,Cement,72,true);
                Pipe(o+2.24*Ey,o+2.312*Ey,r-.41,Iron,72,true);
                Disc(o+2.314*Ey,Ey,r-.81,number==0?0x06282F2Cu:0x06202D30u,72);
                Pipe(o+2.24*Ey,o+2.58*Ey,2.41,Steel,24,true);
                Pipe(o+2.57*Ey,o+3.037*Ey,1.701,Louver,20,true);
                Pipe(o+3.012*Ey,o+3.206*Ey,1.431,Iron,20,true);
                var along=number==0?Unit(.4*Ex+.63*Ez):Unit(.29*Ex-.91*Ez);
                var across=Cross(Ey,along);
                var start=o+2.674*Ey;
                Beam(start-r*along,start+r*along,1.641,.395,across,Grating);
                for(int i=-1;i<=1;i+=2){
                    var foot=start+i*.746*across+.145*Ey;
                    Guard(foot-r*along,foot+r*along);
                    Box(start+(r-.75)*i*along+.59*Ey,1.198,.917,1.14,i<0?GasBlue:Chalk);
                }
                var west=o-r*Ex+2.275*Ey;
                Rect(west-1.522*Ex,1.861*Ex,.153*Ey,1.29*Ez,Grating);
                for(int i=0;i<12;i++)Box(west+V(-3.367-.266*i,-.192*i,0),.367,.109,1.43,Iron);
                for(int i=-1;i<=1;i+=2){
                    var top=west+V(-3.367,1.011,i*.65);
                    Pipe(top,top-3.12*Ex-2.322*Ey,.043,Ochre,6);
                    Pipe(o+V(r-.1,1.942,.95*i),o+V(r+1.122,1.942,.95*i),.328,GasBlue);
                    Pipe(o+V(r+1.122,1.942,.95*i),o+V(r+1.122,.01,.95*i),.326,GasBlue);
                }
            }
            Platform(origin,128,106,0x17877D6D);
            // Access from the repair garage along the north connection.
            Box(origin+V(26,.043,0),9.16,.064,106.16,ServiceRoad);
            Box(origin+V(31,.052,-43),65.94,.064,9.122,ServiceRoad);
            Box(origin+V(-13,.052,42),86,.054,8.87,ServiceRoad);
            for(int i=-1;i<=1;i+=2){
                var a=origin+V(-61.75,0,i*50.8);
                if(i<0)Fence(a,a+123.5*Ex);
                else{Fence(a,a+82.61*Ex);Fence(a+93*Ex,a+123.5*Ex);}
                var b=origin+V(i*61.75,0,-50.8);
                if(i<0)Fence(b,b+101.6*Ez);
                else{Fence(b,b+2.7*Ez);Fence(b+13.4*Ez,b+101.6*Ez);}
                for(int j=-1;j<=1;j+=2)
                    LightPole(origin+V(i*58.2,0,j*48.16),-i*Ex,9.84,false);
            }
            for(int i=0;i<2;i++){
                var bowl=origin+V(-10,0,-18+34*i);
                Box(bowl+.061*Ey,33.35,.147,32.12,Clinker);
                Clarifier(bowl+.123*Ey,14.11,i);
                // Inlets share a low pipe rack with the sludge return.
                for(int j=-1;j<=1;j+=2){
                    var f=bowl+V(15.2,1.297,j*1.039);
                    Pipe(f,f+13.58*Ex,.291,Steel,9);
                    Pipe(f+13.58*Ex,f+13.58*Ex-1.347*Ey,.296,Steel,9);
                    for(int k=0;k<4;k++){
                        var at=f+(1.1+3.45*k)*Ex;
                        Box(at-.815*Ey,.434,1.133,.863,Concrete);
                        Pipe(at-.1*Ex,at+.1*Ex,.368,Iron,12);
                    }
                }
            }
            // Aeration bays. The three return flumes terminate at the
            // transfer gallery. The access lane keeps a clear turning radius.
            for(int j=0;j<3;j++){
                var bay=origin+V(-52+7.512*j,.087,-1);
                Box(bay+.936*Ey,7.43,1.928,68.22,Cement);
                Box(bay+1.915*Ey,6.713,.139,66.94,0x061D2723);
                for(int k=0;k<10;k++){
                    var a=bay+V(0,2.03,6.436*(k-4.5));
                    Box(a,6.87,.26,.542,k%3==0?Steel:Cement);
                    Box(a+V(-2.932,.342,0),.566,.51,.761,Iron);
                }
                Pipe(bay+V(-3.114,2.406,-33.93),bay+V(-3.114,2.406,33.93),.148,Steel,8);
            }
            var gallery=origin+V(45.18,0,-11);
            Box(gallery+.215*Ey,21.419,.453,44.11,Concrete);
            Box(gallery+4.692*Ey,20.7,8.77,42.84,Siding);
            Box(gallery+7.582*Ey,20.867,1.53,42.968,WindowRow);
            Box(gallery+9.226*Ey,21.623,.521,43.55,Iron);
            for(int j=0;j<18;j++)
                Box(gallery+V((j-8.5)*1.16,9.524,0),1.109,.165,42.892,j%6==2?Slate:SteelBlue);
            for(int i=0;i<4;i++){
                var peak=gallery+V(-4.21,9.622,17.61-i*10.94);
                RoofCooler(peak,3.9);
                Box(peak+8.818*Ex+1.77*Ez,2.629,.169,5.351,Glazed);
                Box(peak+8.818*Ex-.991*Ez,2.813,.286,.162,Fog);
                var door=gallery+V(-10.39,2.949,16.0-10.5*i);
                Box(door,.426,5.291,5.896,Louver);
                Box(door-1.147*Ex+2.86*Ey,2.971,.161,6.278,SteelBlue);
            }
            for(int i=0;i<3;i++){
                var baseP=origin+V(40.8+6.649*i,0,22);
                Pipe(baseP,baseP+8.14*Ey,2.931,i==2?GasBlue:Chalk,26,true);
                Pipe(baseP+8.045*Ey,baseP+8.216*Ey,2.974,Silver,26,true);
                Pipe(baseP+8.214*Ey,baseP+8.575*Ey,.67,Iron,14,true);
                for(int j=0;j<3;j++)
                    Pipe(baseP+(1.46+2.24*j)*Ey,baseP+(1.56+2.24*j)*Ey,2.978,Steel,26);
            }
            Van(origin+V(53.41,.05,34),Math.PI*.5,Fog);
            Van(origin+V(51.04,.05,34),Math.PI*.5,Chalk);
        }
        void FreightYard()
        {
            var line=Routes[3];
            RailHall(line[2],line[0]);
            RailHall(line[line.Length-3],line[line.Length-1]);
            // Satellite service areas use independent graded foundations.
            var gate=V(-241,-.719,-414);
            ReceptionYard(gate,82,59,10.812,4,Wall,true);
            var east=V(555,-3.744,91);
            ReceptionYard(east,83,76,18.869,4,Siding,false);
            var warehouse=V(575,-5.162,-61);
            ReceptionYard(warehouse,89,97,15.913,4,HangarWall,false);
            var repair=V(-574,-1.501,-134);
            ReceptionYard(repair,87,79,13.341,5,SteelBlue,false);
            Reclamation(V(-646,-.524,-368));
            var north=V(-286,-2.133,441);
            ReceptionYard(north,84,62,14.139,4,SteelBlue,false);
            var gas=V(395,-3.207,-419);
            ReceptionYard(gas,83,63,11.058,3,Wall,false);
            for(int j=-1;j<=1;j+=2){
                Van(gate+V(4.52*j,.01,-16.24),1.53,j<0?Chalk:Silver);
                Hauler(east+V(11.23*j,.04,-19.417),Math.PI*.5,0,SteelBlue);
                Hauler(warehouse+V(13.22*j,.04,-21.918),Math.PI*.5,2,Orange);
                Hauler(gas+V(10.438*j,.05,-15.973),Math.PI*.5,1,Chalk);
            }
            HydraulicCrane(repair+V(14,.04,-19),1.211,23,.792);
            ContainerRow(north+V(-27,.071,-6),4,2,0);
            ContainerRow(north+V(17,.071,-7),4,2,0);
            // Short connectors to the gate forecourt, storage pads and
            // approach roads. Fill carries each lane below the road crown.
            void Connector(D3 a,D3 b,double half)
            {
                var dir=Unit(b-a);var right=Unit(Cross(Ey,dir));
                var top=Unit(Cross(dir,right));
                var o=.5*(a+b)-.107*top;
                Rect(o,.5*(b-a),half*right,.157*top,ServiceRoad);
                for(int side=-1;side<=1;side+=2){
                    var offset=side*half*right;
                    var edge=offset+5.731*side*right-8.891*Ey;
                    Sheet(a+offset,b+offset,b+edge,a+edge,Stone);
                    Beam(a+offset,b+offset,.157,.189,Cement);
                }
            }
            foreach(var road in Links)Connector(road.From,road.To,road.Half);
            // Paved turning elbows cover mitres between the gas plant
            // and the outer logistics road.
            for(int i=6;i<10;i++){
                var v=Links[i].To;
                Pipe(v-3.763*Ey,v+.068*Ey,4.329,Clinker,18,true);
                Disc(v+.074*Ey,Ey,4.082,ServiceRoad,18);
            }
            for(int j=12;j<14;j++){
                var elbow=Links[j].To;
                Pipe(elbow-4.781*Ey,elbow+.069*Ey,4.424,Clinker,18,true);
                Disc(elbow+.076*Ey,Ey,4.208,ServiceRoad,18);
            }
            var pier=V(-285,1.08,574);
            Box(pier-5*Ey,114,10,25.6,Stone);
            Box(pier+.09*Ey,114.761,.235,26.26,Concrete);
            Box(pier+.331*Ey+12.656*Ez,114.682,.25,.661,Steel);
            ContainerRow(pier+V(-47,.21,8.354),6,1,0);
            ContainerRow(pier+V(-19,.21,7.118),5,1,0);
            Hauler(pier+V(29,.21,3),Math.PI*.5,2,Ochre);


            // The incoming transmission line terminates at the east bank.
            var pylons=new[]{V(427,0,180),V(527,-4.31,240),V(629,-5.53,399),V(762,-2.86,593),
                V(905,-4.72,821),V(1104,-3.961,1192)};
            for(int i=0;i<pylons.Length;i++){
                var q=pylons[i];var h=q+28.928*Ey;
                for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
                    var p=q+j*3.274*Ex+k*2.926*Ez;
                    Box(p-1.74*Ey,2.941,6.617,2.911,Concrete);
                    var x=h+1.041*j*Ex+.984*k*Ez;
                    Beam(p,x,.234,.231,Steel);
                    for(int s=0;s<5;s++){
                        var a=Lerp(p,x,s/5.0);
                        var b=Lerp(p,x,(s+1)/5.0);
                        var r=Lerp(q,h,(s+1)/5.0);
                        Pipe(a,b+2*(r.X-b.X)*Ex,.098,Iron,5);
                        Pipe(a,b+2*(r.Z-b.Z)*Ez,.098,Iron,5);
                    }
                }
                for(int j=0;j<2;j++){
                    var edge=h-j*5.142*Ey;
                    Beam(edge-7.291*Ex,edge+7.291*Ex,.441,.623,Steel);
                    for(int m=-1;m<=1;m+=2){
                        var ins=edge+6.53*m*Ex;
                        Beam(edge-3.274*Ey,ins,.163,.155,Iron);
                        Pipe(ins,ins-1.587*Ey,.186,Chalk,7);
                        if(i==0)continue;
                        var previous=pylons[i-1]+(28.928-1.529-5.142*j)*Ey+6.53*m*Ex;
                        D3 Line(double u)=>Lerp(previous,ins-1.529*Ey,u)-12.142*u*(1-u)*Ey;
                        for(int k=0;k<8;k++)Pipe(Line(k/8.0),Line((k+1)/8.0),.051,Iron,4);
                    }
                }
            }
        }
    }
}
