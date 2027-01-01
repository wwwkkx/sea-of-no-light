using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.LaunchSite;
using static Wspace.LaunchFinish;
using static Wspace.Flight.PlanetGrid;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        void Birdhouse(D3 p,double angle)
        {
            var f=RadiusAt(angle);var s=Tangent(angle);
            Box(p+.797*Ey,6.691,1.443,6.83,Concrete);
            Box(p+4.351*Ey,3.916,6.311,4.253,SteelBlue);
            Box(p+7.172*Ey,7.453,.794,7.533,Steel);
            Box(p+8.341*Ey,5.179,1.659,5.217,Wall);
            Box(p+9.855*Ey,5.34,1.619,5.416,ControlGlass);
            Box(p+10.911*Ey,6.177,.596,6.325,Marine);
            for(int m=-1;m<=1;m+=2){
                var edge=p+3.544*m*Ex+7.481*Ey;
                Rail(edge-3.648*Ez,edge+3.648*Ez,1.051,2.401,Iron);
                var rail=p+3.651*m*Ez+7.464*Ey;
                Rail(rail-3.548*Ex,rail+3.548*Ex,1.029,2.424,Iron);
                var post=p+2.948*f+1.11*m*s+10.647*Ey;
                Rect(post,.354*s,.208*Ey,.216*f,Iron);
                Rect(post+.291*f,.281*s,.16*Ey,.104*f,Flood);
            }
            var top=p+11.187*Ey;
            Pipe(top,top+4.112*Ey,.078,Silver,7);
            Pipe(top+3.791*Ey,top+4.231*Ey,.113,Beacon,7);
            Pipe(top+1.279*Ey,top+1.354*Ey+1.882*f,.101,Iron,7);
            var optic=top+1.326*Ey+1.975*f;
            Rect(optic,.224*s,.215*Ey,.414*f,Chalk);
            Disc(optic+.435*f,f,.166,Glazed,10);
        }
        void EmergencyExit()
        {
            var a=V(28.917,118.024,-5.436);
            var b=V(160.87,6.44,-301);
            var dir=Unit(b-a);var side=Unit(Cross(dir,Ey));
            var outboard=Unit(V(dir.X,0,dir.Z));
            // Paired slide-wire baskets are parked at their tower cradles.
            Rect(a-3.619*Ey,5.586*side,.644*Ey,4.851*outboard,Iron);
            Rect(a-2.906*Ey,5.243*side,.067*Ey,4.679*outboard,Grating);
            for(int k=-1;k<=1;k+=2){
                var post=a+4.729*k*side;
                Pipe(post-3.316*Ey,post+.805*Ey,.178,Steel,8);
                Pipe(post-3.261*Ey,post-4.639*outboard-6.713*Ey,.207,Iron,7);
                Rail(post-4.648*outboard-2.876*Ey,post+4.419*outboard-2.876*Ey,1.192,2.043,Ochre);
            }
            Beam(a-4.991*side+.739*Ey,a+4.991*side+.739*Ey,.312,.491,Iron);
            var end=b-4.82*Ey;
            Rect(end,6.037*side,1.419*Ey,7.063*outboard,Concrete);
            for(int j=-1;j<=1;j+=2){
                var c=b+5.429*j*side;
                Pipe(c-5.391*Ey,c+.681*Ey,.311,Steel,8,true);
                Pipe(c-5.435*outboard-5.618*Ey,c+.471*Ey,.198,Iron,8);
            }
            Beam(b-5.841*side+.474*Ey,b+5.841*side+.474*Ey,.488,.541,Orange);
            for(int j=0;j<3;j++){
                double offset=(j-1)*3.095;
                var anchor=a+offset*side;
                D3 Cable(double t)=>Lerp(anchor,b+offset*side,t)-31.33*t*(1-t)*Ey;
                for(int k=0;k<14;k++)Pipe(Cable(k/14.0),Cable((k+1)/14.0),.042,Iron,5);
                Pipe(anchor-.551*Ey,anchor+.696*Ey,.128,Steel,7);
                var basket=anchor+1.386*outboard-2.164*Ey;
                Rect(basket,1.271*side,.551*Ey,.852*outboard,Orange);
                Rect(basket+.682*Ey,1.306*side,.161*Ey,.881*outboard,Steel);
                for(int m=-1;m<=1;m+=2){
                    var upright=basket+1.19*m*side;
                    Pipe(upright,upright+1.521*Ey,.062,Iron,6);
                    Pipe(upright+1.485*Ey,anchor+1.291*outboard-.262*Ey,.057,Steel,6);
                }
            }
            Box(166.322,1.739,-300.61,5.162,3.216,8.053,SteelBlue);
            Box(166.322,3.362,-300.61,5.689,.372,8.681,Chalk);
        }
        void Bunker(D3 p,double a,double b)
        {
            Box(p+1.772*Ey,a,3.565,b,Concrete);
            Box(p+3.921*Ey,a+1.267,.921,b+1.461,Clinker);
            Box(p+4.668*Ey,a+.881,.636,b+.886,Gravel);
            for(int j=-1;j<=1;j+=2){
                var c=p+j*a*.5*Ex;
                Box(c+1.823*Ey,.386,3.372,3.91,Iron);
                Box(c+.22*j*Ex+1.79*Ey,.466,2.994,3.228,Steel);
                Box(c+.46*j*Ex+3.403*Ey,.494,.212,1.27,Lamp);
                var q=p+4.669*Ey+j*b*.313*Ez;
                Pipe(q,q+1.497*Ey,.487,Iron,8);
                Pipe(q+1.318*Ey,q+1.749*Ey,.768,Steel,8,true);
            }
        }
        void WindGauge(D3 p)
        {
            Pipe(p,p+9.128*Ey,.102,Silver,7,true);
            Pipe(p+8.84*Ey,p+9.263*Ey,.213,Orange,8,true);
            Pipe(p+6.831*Ey,p+7.12*Ey,.139,Red,8);
            var q=p+8.26*Ey;
            for(int j=0;j<5;j++){
                D3 A(int k)=>q+k*.674*Ex-.036*k*k*Ey+.153*k*Ez;
                Tube(A(j),A(j+1),.531-.059*j,.531-.059*(j+1),j%2==0?Orange:Chalk,9);
            }
            var meter=p+7.15*Ey;
            Pipe(meter-1.15*Ez,meter+1.15*Ez,.062,Steel,6);
            for(int j=-1;j<=1;j+=2)Box(meter+j*1.23*Ez,.432,.216,.285,Chalk);
        }
        void DispatchPlant()
        {
            // The approach gallery is shared by mobile telemetry, fire
            // suppression and tower evacuation. There is no occupied cab.
            EmergencyExit();
            Bunker(V(89,0,-181),37,21);
            Bunker(V(-121,0,141),20,28);
            WindGauge(V(-119,.107,-145));
            WindGauge(V(134,.084,191));
            WindGauge(V(83,.093,75));
            var control=V(23,0,-149);
            Box(control+3.777*Ey,41.177,7.42,21.863,Siding);
            Box(control+5.11*Ey,41.523,1.485,22.17,WindowRow);
            Box(control+7.737*Ey,42.281,.541,22.778,SteelBlue);
            for(int j=0;j<3;j++)RoofCooler(control+V(8.41*j-8.41,8.043,-3.41),3.847);
            var mast=control-11.511*Ex+7.431*Ey+5.11*Ez;
            Truss(mast,mast+14.984*Ey,Ex,1.818,1.819,.141,5,Iron,Chalk);
            Pipe(mast+14.762*Ey,mast+18.752*Ey,.094,Steel,7);
            Pipe(mast+18.521*Ey,mast+19.093*Ey,.137,Beacon,8);
            for(int i=0;i<3;i++){
                var mobile=V(55+i*23.174,.079,-137);
                Box(mobile+.941*Ey,15.272,1.563,8.433,Iron);
                Box(mobile+2.526*Ey-4.585*Ex,5.462,3.234,6.46,SteelBlue);
                Box(mobile+3.229*Ey-4.585*Ex,5.683,.765,6.69,Glass);
                Dish(mobile+1.862*Ey+2.141*Ex,-36+i*64,38+i*17,4.61);
                for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
                    var hub=mobile+5.992*j*Ex+.881*Ey+3.915*k*Ez;
                    Pipe(hub-.401*Ez,hub+.392*Ez,.847,Charcoal,8,true);
                }
            }
            // Fire monitors with pressure manifolds placed to the north,
            // south and east of the wet zone, facing into the trench.
            for(int j=0;j<8;j++){
                var q=RadiusAt((j+.36)*Tau/8);
                var baseP=39.68*q;
                Pipe(baseP,baseP+.663*Ey,1.35,Concrete,9,true);
                Pipe(baseP+.622*Ey,baseP+2.284*Ey,.273,Red,9,true);
                Pipe(baseP+.814*Ey,baseP+1.104*Ey,.384,Steel,8);
                var head=baseP+2.117*Ey;
                Pipe(head+.639*q,head-.547*q,.289,Iron,9,true);
                Tube(head-.471*q,head-1.557*q+.317*Ey,.277,.175,Brass,9,true);
            }
            for(int k=0;k<6;k++){
                var c=V(-108+k*11,.31,-204);
                Box(c,8.241,.46,2.138,Clinker);
                for(int j=-1;j<=1;j+=2){
                    var cone=c+j*3.137*Ex+.277*Ey;
                    Tube(cone,cone+.971*Ey,.315,.069,Orange,8,true);
                    Tube(cone+.491*Ey,cone+.696*Ey,.199,.149,Chalk,8);
                }
            }
            // Crewed response vehicles have withdrawn to the south gate.
            // These unstaffed service cabinets remain in the test area.
            Box(V(-106,.999,-124),3.2,1.82,1.11,Siding);
            Box(V(-118,.731,-124),2.7,1.31,.96,SteelBlue);
            RecoveryApron();
            Van(V(33,.08,-192),.01,Chalk);
            Van(V(47,.08,-191),2.713,Blue);
        }
        void SitePerimeter()
        {
            // Dispatch towers and unoccupied surveillance posts.
            foreach(var q in new[]{V(-451,0,-326),V(451,0,-326),V(-451,0,326),V(451,0,326),
                V(-451,0,129),V(451,0,204),V(-177,0,-326),V(-116,0,-326)})
                Birdhouse(q,Math.Atan2(-q.Z,q.X));
            for(int side=-1;side<=1;side+=2)for(int j=0;j<9;j++){
                var p=V(-413+103*j,0,side*338);
                if(side<0 && Math.Abs(p.X+145)<69)continue;
                Box(p+.598*Ey,87.515,1.129,4.177,Stone);
                Box(p+1.44*Ey,83.733,.779,2.586,Stone);
                Box(p+1.911*Ey,80.457,.179,1.398,Clinker);
                LightPole(p+47.934*Ex,-side*Ez,8.579);
            }
            for(int j=-1;j<=1;j+=2){
                double x=j*463;
                for(int k=0;k<8;k++){
                    double z=-281+k*79;
                    if(j==-1 && Math.Abs(z-104)<57 || j==1 && Math.Abs(z-224)<45)continue;
                    Box(x,.757,z,4.914,1.413,62.217,Stone);
                    Box(x,1.686,z,2.441,.617,58.39,Stone);
                }
            }
            for(int j=0;j<5;j++){
                double z=-277+125.039*j;
                WindGauge(V(421,0,z));
                var c=V(-455,0,z);
                Pipe(c,c+5.21*Ey,.109,Iron,7);
                Box(c+5.247*Ey,.417,.276,.751,Chalk);
                Box(c+5.241*Ey-.363*Ez,.28,.217,.155,Glazed);
            }
            // Isolate electrical and cryogenic yards from pedestrian areas.
            Fence(V(157,0,-211),V(288,0,-211));
            Fence(V(157,0,-211),V(157,0,-119));
            Fence(V(306,0,116),V(433,0,116));
            Fence(V(433,0,116),V(433,0,215));
            Fence(V(432,0,-95),V(432,0,89));
            Fence(V(159,0,-93),V(288,0,-93));
            Fence(V(159,0,93),V(288,0,93));
            Fence(V(153,0,17),V(153,0,91));
            Fence(V(-433,0,-219),V(-347,0,-219));
            for(int k=-1;k<=1;k+=2){
                var p=V(169+12.114*k,0,-99);
                Box(p+1.217*Ey,.626,2.433,.569,Orange);
                Box(p+2.53*Ey,.579,.317,.551,Iron);
                Box(p+2.53*Ey-.304*Ez,.293,.213,.068,Beacon);
            }
        }
    }
}
