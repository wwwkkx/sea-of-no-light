using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;
using static Wspace.LaunchSite;
using static Wspace.Flight.PlanetGrid;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        void SphericalTank(D3 p,bool oxidant)
        {
            double r=p.Y-2.91;
            var baseP=p-p.Y*Ey;
            Pipe(baseP+.052*Ey,baseP+.644*Ey,r+2.613,Cement,24,true);
            Sphere(p,r,r,r,oxidant?Shell:Blanket,32,18);
            Ring(p,Ey,r,.147,Steel,32,5);
            Ring(p-3.51*Ey,Ey,Math.Sqrt(r*r-12.32),.106,oxidant?Blue:Red,32,5);
            ReservoirStair(baseP,r,p.Y+r+.76);
            var top=p+r*Ey;
            Pipe(top-.522*Ey,top+.736*Ey,4.174,Steel,18,true);
            Ring(top+1.844*Ey,Ey,4.055,.063,Ochre,18,4);
            Ring(top+1.33*Ey,Ey,4.052,.048,Ochre,18,4);
            for(int k=0;k<12;k++){
                var d=RadiusAt(k*Tau/12);
                var a=baseP+.792*r*d+.543*Ey;
                var b=a+(p.Y-r*.47)*Ey;
                Pipe(a,b,.431,Steel,8);
                Pipe(a,a+.932*Ey,.894,Concrete,10,true);
                Pipe(b,b+.179*Ey,.637,Iron,8,true);
                Pipe(a+.95*Ey,baseP+.792*r*RadiusAt((k+1)*Tau/12)+(p.Y-.48*r)*Ey,.125,Iron,6);
                Pipe(top+4.054*d+.688*Ey,top+4.054*d+1.929*Ey,.051,Ochre,5);
            }
            for(int i=-1;i<=1;i+=2){
                var q=baseP+(r+1.372)*i*Ex;
                var a=q+3.136*Ey;
                var b=q+(p.Y+r+.812)*Ey;
                Duct(.238,Steel,8,q+.834*Ey,b,top+1.292*Ey+i*2.233*Ex,top+.421*Ey+i*2.233*Ex);
                Pipe(a-.372*Ey,a+.339*Ey,.372,Iron,9);
                Box(a+1.813*Ey,.899,.759,1.136,oxidant?GasBlue:Ochre);
                var t=q+(p.Y-2.19)*Ey;
                Pipe(t,t-2.386*i*Ex,.124,Titanium,7);
            }
            var outflow=baseP-2.775*Ez;
            Duct(.359,Silver,10,outflow+3.579*Ey,outflow+1.196*Ey,baseP-(r+4.8)*Ez+1.196*Ey,
                baseP-(r+4.8)*Ez-.07*Ey);
        }
        void Dewars()
        {
            for(int k=0;k<Spheres.Length;k++)SphericalTank(Spheres[k],k>=2);
            // Independent spill berms, paired high-pressure accumulators
            // and a cryogenic conditioning island downwind of the mount.
            for(int k=0;k<2;k++){
                var c=k==0?V(226,0,-164):V(222,0,-8);
                double h=k==0?39:76;
                for(int m=-1;m<=1;m+=2){
                    Box(c+59*m*Ex+.782*Ey,1.026,1.406,2*h,Concrete);
                    Box(c+h*m*Ez+.796*Ey,119,1.357,1.126,Concrete);
                }
            }
            for(int k=0;k<8;k++){
                var p=V(341+10.47*k,6.317,-164);
                Pipe(p-21.753*Ez,p+21.753*Ez,3.556,Blanket,16);
                for(int j=-1;j<=1;j+=2){
                    Sphere(p+21.732*j*Ez,3.553,3.553,2.115,Shell,12,6);
                    Pipe(p+23.584*j*Ez,p+26.418*j*Ez,.317,Steel,9);
                    Box(p+13.457*j*Ez-4.143*Ey,6.236,4.787,2.182,Clinker);
                    Ring(p+13.457*j*Ez,Ez,3.588,.206,Iron,15,4);
                }
                var active=p+26.433*Ez;
                Duct(.309,Silver,8,active-1.529*Ez,active,active-4.127*Ey,active-4.127*Ey+3.3*Ez);
            }
            Pipe(V(338,2.213,-134.26),V(418,2.213,-134.26),.492,Steel,12,true);
            for(int k=0;k<3;k++){
                var p=V(361+14.681*k,0,-43);
                double h=42+6.149*k;
                Pipe(p+.17*Ey,p+3.189*Ey,6.025,Concrete,18,true);
                Pipe(p+3.12*Ey,p+h*Ey,4.573,Silver,18,true);
                Sphere(p+h*Ey,4.551,2.591,4.551,Steel,14,5,0,1.571);
                for(int j=0;j<6;j++){
                    var a=p+(5.34+j*(h-5.5)/6)*Ey;
                    Pipe(a,a+.483*Ey,5.762,Iron,18,true);
                    Ring(a+1.476*Ey,Ey,5.614,.064,Ochre,16,4);
                }
                var q=p-5.867*Ez;
                Duct(.359,Steel,8,p+(h-3.3)*Ey,q+(h-3.3)*Ey,q+4*Ey,q+4*Ey-12.472*Ez,q-12.472*Ez);
                Box(p-6.311*Ex+18*Ey,1.378,35.714,2.741,Louver);
            }
            // Insulated pipe bridges span both vehicle roads with a 6 m
            // lower chord. Buried links complete the protected segments.
            Gallery(V(272,7.62,-81),V(47,7.62,-81),12,3);
            Gallery(V(272,7.63,-81),V(272,7.63,-137),4,3);
            Gallery(V(47,7.62,-81),V(47,7.62,-16),3,3);
            var elbow=V(47,0,-16);
            for(int j=-1;j<=1;j++)
                Duct(.271,j==0?Silver:Steel,9,elbow+8.21*Ey+j*Ex,
                    elbow+8.21*Ey+j*Ex+2.223*Ez,elbow+j*Ex+2.223*Ez-.38*Ey);
            for(int j=0;j<5;j++){
                var p=V(202+j*9.24,1.783,-61);
                Box(p,6.212,3.238,4.397,Iron);
                Box(p+1.922*Ey,6.542,.687,4.632,Siding);
                for(int m=-1;m<=1;m+=2)
                    Duct(.224,m==1?GasBlue:Silver,8,p+1.43*m*Ex,p+1.43*m*Ex+3.41*Ey,
                        p+1.43*m*Ex+3.41*Ey-4.1*Ez,p+1.43*m*Ex+5.922*Ey-7.971*Ez);
            }
        }
        void Gallery(D3 a,D3 b,int spans,int pipes)
        {
            var d=Unit(b-a);var side=Cross(Ey,d);
            PipeRackDetails(a,b,side,spans);
            Beam(a-.908*Ey,b-.908*Ey,3.822,.28,side,Iron);
            for(int k=0;k<=spans;k++){
                var c=Lerp(a,b,k/(double)spans);
                if(Math.Abs(c.X-145)<9 || Math.Abs(c.Z+104)<9)continue;
                for(int m=-1;m<=1;m+=2){
                    var p=c+m*1.608*side;
                    Beam(p-.849*Ey,p-(p.Y-.212)*Ey,.422,.498,Steel);
                    Box(p-(p.Y-.732)*Ey,1.37,1.358,1.37,Concrete);
                    Beam(p-2.811*Ey,c-.93*Ey,.168,.172,Steel);
                }
                Beam(c-1.876*side-.538*Ey,c+1.876*side-.538*Ey,.472,1.047,Steel);
            }
            for(int i=0;i<pipes;i++){
                var q=(i-(pipes-1)*.5)*side+.398*Ey;
                Pipe(a+q,b+q,.34,i==0?GasBlue:i==1?Silver:Steel,8,true);
            }
        }
        void Utilities()
        {
            // Gravity-fed deluge reservoir and pump hall.
            var p=V(-62,0,165);
            Pipe(p+.08*Ey,p+2.346*Ey,12.779,Concrete,22,true);
            WaterFramework(p);
            Pipe(p+2.191*Ey,p+37*Ey,1.391,SteelBlue,16,true);
            Tube(p+32.121*Ey,p+33.931*Ey,1.391,5.523,Iron,24);
            Tube(p+33.931*Ey,p+39.141*Ey,5.523,11.61,SteelBlue,24);
            Pipe(p+39.139*Ey,p+53.41*Ey,11.61,Chalk,24,true);
            Tube(p+53.41*Ey,p+56.648*Ey,11.621,2.419,Silver,24,true);
            Pipe(p+52.166*Ey,p+53.041*Ey,11.716,Red,24);
            Ring(p+54.017*Ey,Ey,11.591,.119,DarkMetal,24,4);
            for(int i=0;i<10;i++){
                var d=RadiusAt(i*Tau/10);
                Pipe(p+11.647*d+53.152*Ey,p+11.647*d+54.106*Ey,.081,Iron,6);
            }
            Duct(.678,GasBlue,10,p+41.126*Ey,p+10.832*Ex+36.15*Ey,p+11.6*Ex+4.486*Ey,
                p+27.141*Ex+4.486*Ey,p+27.141*Ex-.19*Ey);
            Pipe(p+56.53*Ey,p+57.124*Ey,.39,Beacon,8);
            for(int j=0;j<2;j++){
                var q=V(59+49*j,.057,163);
                Pipe(q,q+12.836*Ey,18.185,Siding,26,true);
                Tube(q+12.83*Ey,q+14.786*Ey,18.198,2.888,Silver,26,true);
                Ring(q+13.949*Ey,Ey,18.14,.109,Iron,26,4);
                for(int i=0;i<13;i++){
                    var d=RadiusAt(i*Tau/13);
                    Pipe(q+18.184*d+.101*Ey,q+18.184*d+13.988*Ey,.136,Steel,6);
                }
                Duct(.386,GasBlue,8,q+11.784*Ey,q-19.19*Ez+11.784*Ey,
                    q-19.19*Ez+1.231*Ey,q-28.199*Ez+1.231*Ey,q-28.199*Ez-.683*Ey);
            }
            // Transformer bank, insulators and isolated bus bars.
            var root=V(325,0,139);
            for(int x=0;x<4;x++)for(int y=0;y<3;y++){
                var a=root+23.961*x*Ex+23.379*y*Ez;
                Box(a+.624*Ey,17.624,1.217,16.937,Concrete);
                Box(a+3.428*Ey,11.778,4.994,10.343,Iron);
                Box(a+5.86*Ey,12.431,.494,10.589,Siding);
                for(int m=-1;m<=1;m+=2){
                    Box(a+6.197*m*Ex+3.598*Ey,1.587,4.361,9.246,Louver);
                    var tank=a+3.771*m*Ez+6.526*Ey;
                    Pipe(tank-4.313*Ex,tank+4.313*Ex,.476,Steel,8,true);
                }
                for(int j=-1;j<=1;j++){
                    var top=a+3.09*j*Ex+6.153*Ey;
                    Pipe(top,top+3.721*Ey,.24,Steel,8);
                    for(int k=0;k<5;k++)
                        Pipe(top+(.359+k*.59)*Ey,top+(.586+k*.59)*Ey,.527,Chalk,7);
                    if(y<2)Pipe(top+3.719*Ey,top+3.719*Ey+23.379*Ez,.077,Copper,6);
                }
            }
            for(int i=0;i<6;i++){
                var q=V(174+17.532*i,1.955,234);
                for(int j=0;j<4;j++){
                    var a=q+19.249*j*Ez;
                    Beam(a-5.011*Ex,a+5.011*Ex,.3,.391,Steel);
                    Rect(a+.478*Ey,7.73*Ex,2.199*Ey+5.521*Ez,.16*Ey-.064*Ez,Panel);
                    for(int k=-1;k<=1;k+=2)Box(a+5.015*k*Ex-.899*Ey,.346,2.014,.373,Steel);
                }
            }
        }
        // Continuous ladders and the non-slip standing decks are real
        // geometry. The open centre preserves the sightline through a mast.
        void RestDeck(D3 p,double r,int sectors,bool insulated=false)
        {
            var baseRing=p-.239*Ey;
            var inner=.651*r;
            var metal=insulated?PipeGrey:Iron;
            Flange(p,Ey,r,inner,Grating,sectors);
            Pipe(baseRing,p,r,metal,sectors);
            for(int k=0;k<sectors;k++){
                var a=RadiusAt(Tau*k/sectors);
                var b=RadiusAt(Tau*(k+1)/sectors);
                Pipe(p+r*a,p+r*a+1.128*Ey,.045,Steel,4);
                for(int h=1;h<=2;h++){
                    var u=p+h*.543*Ey;
                    Pipe(u+r*a,u+r*b,h==1?.027:.046,insulated?Ochre:Silver,4);
                }
                if(k%2==0){
                    Joist(p-.074*Ey+.123*a,baseRing+r*a,Tangent(Tau*k/sectors),.151,.218,Steel,Iron);
                    Pipe(p+(r*.452)*a-1.459*Ey,baseRing+.931*r*a,.084,metal,5);
                }
            }
        }
        void LandingLadder(D3 p,D3 right,double height,bool cage)
        {
            var forward=Cross(right,Ey);
            int n=Math.Max(2,(int)Math.Ceiling(height/.318));
            for(int side=-1;side<=1;side+=2){
                var c=p+.298*side*right;
                Pipe(c,c+height*Ey,.045,Iron,5);
            }
            for(int k=1;k<n;k++){
                var c=p+(k*height/n)*Ey;
                SheetAt(c,.298*right,.023*Ey,Silver);
                if(cage && k%7==2){
                    var pivot=c+.258*forward;
                    for(int h=-1;h<=1;h+=2){
                        var leg=c+.38*h*right;
                        Pipe(leg-.231*forward,leg+.657*forward,.026,Steel,4);
                    }
                    Pipe(pivot+.399*forward-.38*right,pivot+.399*forward+.38*right,.026,Steel,4);
                }
            }
            if(cage){
                for(int j=-1;j<=1;j++){
                    var s=p+.655*forward+j*.38*right;
                    Pipe(s,s+height*Ey,.023,Steel,4);
                }
            }
        }
        void FloodPost(D3 p,D3 aim)
        {
            var root=p-p.Y*Ey;
            Box(root+.501*Ey,2.457,.87,2.107,Cement);
            Box(root+1.058*Ey,1.262,.239,1.259,Iron);
            var foot=p-1.409*Ey-.281*Unit(aim-p);
            Pipe(root+.851*Ey,foot+.367*Ey,.173,Steel,10);
            Pipe(foot-.169*Ey,foot+.691*Ey,.218,Iron,9);
            var cabinet=root+.677*Ex+1.264*Ey;
            Box(cabinet,.758,.727,1.134,SteelBlue);
            SheetAt(cabinet-.572*Ez,.254*Ex,.291*Ey,Louver);
            for(int j=-1;j<=1;j+=2){
                Pipe(root+.879*Ey+.212*j*Ez,foot+.206*j*Ez,.056,Black,6);
                Pipe(root+.384*Ex+.913*Ey+.523*j*Ez,root+1.251*Ey+.44*j*Ez,.042,Silver,5);
            }
            WorkingLight(p,aim,3,2,Lamp);
        }
        void LightningTower(D3 apex,int index)
        {
            var lamp=index==0?V(-72.8,48,-24.9):index==1?V(64.9,94,-63.9):V(8.66,72,79.95);
            var aim=index==0?V(0,83,0):index==1?V(0,112,0):V(0,64,0);
            var o=apex-apex.Y*Ey;
            Pipe(o+.187*Ey,o+.823*Ey,6.574,Clinker,18,true);
            Pipe(o+.771*Ey,o+1.353*Ey,6.126,Concrete,18,true);
            double Radius(double h)=>5.11-.0247*h;
            D3 Node(int i,int level)
            {
                double y=level*9.223+2.122;
                return o+y*Ey+Radius(y)*RadiusAt(i*Tau/3);
            }
            for(int i=0;i<3;i++){
                var foot=Node(i,0);
                Pipe(foot-1.007*Ey,foot+.384*Ey,1.119,Concrete,10,true);
                Pipe(foot+.347*Ey,foot+.591*Ey,.928,Iron,10,true);
                Pipe(foot+.546*Ey,foot+1.963*Ey,.428,Steel,9);
                for(int k=0;k<6;k++)Stud(foot+.59*Ey+.701*RadiusAt(k*Tau/6),Ey,.118,Iron);
                for(int k=0;k<15;k++){
                    var a=Node(i,k);var b=Node(i+1,k);
                    var top=Node(i,k+1);var next=Node(i+1,k+1);
                    var mid=.5*(a+top);var side=.5*(b+next);
                    uint color=k>=12 || k==4?Red:k==0?Iron:Steel;
                    Pipe(a,top,.261-k*.006,color,7);
                    Pipe(a,b,.138,Iron,5);
                    Pipe(mid,side,.084,Steel,5);
                    Pipe(a,side,.116,color,5);
                    Pipe(side,top,.116,color,5);
                    Pipe(b,mid,.066,PipeGrey,5);
                    Pipe(mid,next,.066,PipeGrey,5);
                    Pipe(a-.136*Ey,a+.146*Ey,.317-k*.006,Iron,7);
                    if(k%3==0){
                        var root=.5*(a+b);
                        Pipe(root,mid,.072,Iron,5);
                        Pipe(root,side,.072,Iron,5);
                    }
                }
            }
            LandingLadder(o-.461*Ez+1.378*Ey,Ex,138.919,false);
            for(int j=-1;j<=1;j+=2){
                Pipe(o+.547*j*Ex+1.34*Ey,o+.547*j*Ex+140.511*Ey,.074,Iron,5);
                for(int k=1;k<15;k++){
                    var c=Node(j+1,k);
                    Pipe(o+.541*j*Ex+c.Y*Ey,c,.121,Steel,5);
                }
            }
            for(int j=1;j<=3;j++){
                var p=o+j*34.814*Ey;
                double radius=Radius(p.Y)+.61;
                RestDeck(p,radius,10,true);
                Pipe(p+radius*Ex+1.03*Ey,p+radius*Ex+1.479*Ey,.163,Beacon,7);
            }
            var topdeck=o+140.329*Ey;
            RestDeck(topdeck,3.076,12,true);
            Pipe(topdeck-.494*Ey,topdeck+.286*Ey,1.503,Iron,10,true);
            Tube(topdeck,apex-1.816*Ey,.477,.253,Chalk,10);
            Pipe(apex-2.014*Ey,apex,.282,Red,8);
            Pipe(apex-.542*Ey,apex+.624*Ey,.331,Beacon,8);
            for(int k=0;k<7;k++){
                var q=topdeck+(1.493+.411*k)*Ey;
                Tube(q,q+.191*Ey,.76,.431,Iron,9);
            }
            for(int j=0;j<3;j++){
                var d=RadiusAt(Tau*j/3);
                Pipe(topdeck+2.825*d,apex-5.801*Ey,.042,Steel,4);
                var a=topdeck+1.731*d+1.134*Ey;
                Pipe(a-.901*Ey,a+.911*Ey,.051,Iron,5);
                Pipe(a+.788*Ey,a+1.217*Ey,.163,Beacon,7);
            }
            var p0=o+(lamp.Y-1.521)*Ey;
            var f=Unit(lamp-lamp.Y*Ey-o);var s=Cross(Ey,f);
            var deck=lamp-1.521*Ey-.656*f;
            Rect(deck,2.281*s,.103*Ey,1.278*f,Grating);
            for(int j=-1;j<=1;j+=2){
                var edge=deck+2.184*j*s;
                Rail(edge-1.221*f,edge+1.128*f,.981,.817,Ochre);
                Joist(p0-2.923*Ey,edge+.827*f,s,.173,.24,Iron,Steel);
                Joist(p0+.133*Ey,edge+.908*f,s,.18,.22,Steel,Iron);
            }
            Pipe(deck,deck+.967*Ey,.224,Steel,8);
            Loom(p0+.42*Ey,deck+.44*Ey,-.251*Ey,.047,Black);
            WorkingLight(lamp,aim,5,3,index==1?Flood:index==0?0x14F7E4C5u:0x14F8DDB5u);
        }
        void Dish(D3 baseP,double azimuth,double elevation,double size)
        {
            var face=LaunchBasis.Identity.Spin(azimuth*Rad).Pitch(-elevation*Rad);
            var axis=face.Z;var right=face.X;var up=face.Y;
            var a=baseP+size*1.05*Ey;
            var b=a+size*.343*axis;
            Pipe(baseP,baseP+.173*size*Ey,.627*size,Concrete,16,true);
            Pipe(baseP+.116*size*Ey,baseP+.78*size*Ey,.259*size,SteelBlue,14,true);
            Pipe(a-.53*size*right,a+.53*size*right,.185*size,Iron,14,true);
            for(int m=-1;m<=1;m+=2){
                var tip=a+.391*m*size*right;
                Beam(baseP+.396*size*Ey,tip,size*.155,size*.188,Steel);
            }
            for(int i=0;i<5;i++){
                double r=i/5.0,s=(i+1)/5.0;
                Tube(b+.341*r*r*size*axis,b+.341*s*s*size*axis,Math.Max(.012,r)*size,s*size,
                    Shell,24,false,0,Tau,true);
                Tube(b+(.341*r*r-.027)*size*axis,b+(.341*s*s-.027)*size*axis,
                    Math.Max(.012,r)*size,s*size,Siding,24);
            }
            Ring(b+.323*size*axis,axis,size,.024*size,Steel,24,4);
            var focus=b+.784*size*axis;
            for(int j=0;j<12;j++){
                double q=j*Tau/12;
                var edge=b+.318*size*axis+size*(Math.Cos(q)*right+Math.Sin(q)*up);
                Pipe(a,edge,.021*size,Steel,5);
                if(j%4==0)Pipe(focus,edge,.013*size,Iron,6);
            }
            Pipe(focus-.093*size*axis,focus+.069*size*axis,.077*size,Iron,10,true);
        }
        void TrackingRange()
        {
            FloodPost(V(-19,5.7,-22),V(0,17,0));
            FloodPost(V(24,5.7,25),V(0,23,0));
            for(int j=0;j<3;j++){
                var a=Masts[j];var b=Masts[(j+1)%3];
                LightningTower(a,j);
                D3 C(double t)=>Lerp(a,b,t)-(1.65+17.5*t*(1-t))*Ey;
                for(int k=0;k<16;k++)Pipe(C(k/16.0),C((k+1)/16.0),.035,Iron,4);
            }
            for(int j=-1;j<=1;j++){
                var p=V(78*j,.108,273);
                Dish(p,85+j*39,53+j*13,j==0?13.19:9.672);
                Box(p-19*Ez+2.31*Ey,11.141,4.642,6.646,SteelBlue);
                Box(p-19*Ez+4.792*Ey,12.611,.359,7.521,Chalk);
                Box(p-19*Ez+3.058*Ey,11.483,1.11,6.757,WindowRow);
            }
            for(int j=0;j<2;j++){
                var q=V(-125+249*j,.03,249);
                Truss(q,q+39.61*Ey,Ex,2.381,2.381,.141,9,Iron,Steel);
                Pipe(q+39.208*Ey,q+47.869*Ey,.173,Steel,7);
                for(int k=0;k<3;k++){
                    var d=RadiusAt(k*Tau/3);
                    Pipe(q+38*Ey,q+12.437*d,.038,Steel,5);
                    Box(q+1.496*d+36.512*Ey,.833,3.635,.821,Chalk);
                }
                Pipe(q+47.191*Ey,q+48.123*Ey,.263,Beacon,7);
            }
        }
        // Curved stair wrapping each bulk tank. Separate treads cast space
        // between steps, the outer stringer and the actual tank shell.
        void ReservoirStair(D3 o,double radius,double height)
        {
            const int runs=24;
            const double start=.673,sweep=3.213;
            double angle=start+sweep;
            var last=RadiusAt(angle);
            var across=Tangent(angle);
            var top=o+height*Ey;
            var end=top+(radius+3.368)*last;
            var turn=top+3.913*last;
            Beam(turn-.119*Ey,end-.119*Ey,1.542,.228,across,Grating);
            for(int k=-1;k<=1;k+=2){
                Rail(turn+.736*k*across,end+.736*k*across,1.031,2.329,Ochre);
                Pipe(end+.774*k*across-.163*Ey,end+.774*k*across-height*Ey,.124,Steel,5);
            }
            D3 Step(double t)=>o+(.113+t*(height-.113))*Ey+(radius+3.368)*RadiusAt(start+sweep*t);
            for(int j=0;j<runs;j++){
                var a=Step(j/(double)runs);
                var b=Step((j+1)/(double)runs);
                var d=RadiusAt(start+sweep*(j+.5)/runs);
                for(int k=-1;k<=1;k+=2){
                    var x=.719*k*d;
                    Pipe(a+x+1.039*Ey,b+x+1.039*Ey,.047,Ochre,4);
                    Pipe(a+x,b+x,.097,Steel,4);
                    Pipe(a+x,a+x+1.048*Ey,.045,Steel,4);
                }
                for(int k=0;k<8;k++){
                    var p=Lerp(a,b,(k+.5)/8);
                    SheetAt(p,.774*d,.185*Cross(Ey,d),Grating);
                }
                if(j%4==3){
                    var foot=a-(a.Y-.1)*Ey;
                    Pipe(foot,a,.134,Steel,6);
                    Pipe(a,a-4.414*d-.883*Ey,.087,Iron,5);
                    Pipe(foot,foot+.583*Ey,.494,Concrete,7,true);
                }
            }
        }
        void WaterFramework(D3 o)
        {
            const int legs=10;
            D3 Node(int i,int j)=>o+(2.362+j*8.625)*Ey+(9.822-.448*j)*RadiusAt(Tau*i/legs);
            for(int i=0;i<legs;i++){
                var d=RadiusAt(Tau*i/legs);
                Pipe(Node(i,0)-.24*Ey,Node(i,0)+.636*Ey,.958,Iron,9,true);
                Pipe(Node(i,0)+.17*Ey,Node(i,4),.394,Steel,8);
                for(int j=0;j<4;j++){
                    var a=Node(i,j);
                    var b=Node(i+1,j);
                    var c=Node(i+1,j+1);
                    Pipe(a,b,.163,Iron,6);
                    Pipe(a,c,.102,Steel,5);
                    Pipe(b,Node(i,j+1),.095,Iron,5);
                    Pipe(a-.113*Ey,a+.141*Ey,.487,Iron,7);
                }
                var ring=o+11.678*d;
                Pipe(ring+39.317*Ey,ring+53.978*Ey,.079,Silver,5);
                Pipe(Node(i,3),ring+39.717*Ey,.173,Steel,6);
                if(i%2==0){
                    var tube=o+2.42*d;
                    Pipe(tube+2.113*Ey,tube+36.481*Ey,.193,i==0?GasBlue:Iron,7);
                    Pipe(tube+2.447*Ey,tube+8.456*d+2.669*Ey,.191,Steel,6);
                }
            }
            for(int j=0;j<3;j++){
                var p=o+(39.621+6.241*j)*Ey;
                Pipe(p,p+.163*Ey,11.714,j==1?Silver:Steel,32);
            }
            RestDeck(o+37.819*Ey,12.613,28,true);
            LandingLadder(o-7.65*Ez+2.32*Ey,Ex,35.547,true);
            LandingLadder(o-11.92*Ez+37.786*Ey,Ex,15.571,true);
            Flange(o+53.499*Ey,Ey,12.744,11.618,Grating,28);
            for(int k=0;k<20;k++){
                var a=o+12.581*RadiusAt(Tau*k/20)+53.448*Ey;
                var b=o+12.581*RadiusAt(Tau*(k+1)/20)+53.448*Ey;
                Pipe(a,a+1.113*Ey,.052,Steel,4);
                Pipe(a+1.103*Ey,b+1.103*Ey,.052,Steel,4);
                Pipe(a+.513*Ey,b+.513*Ey,.041,Steel,4);
            }
        }
        void PipeRackDetails(D3 start,D3 end,D3 side,int spans)
        {
            var run=Unit(end-start);
            for(int m=-1;m<=1;m+=2){
                var offset=2.213*m*side;
                var a=start+offset;var b=end+offset;
                Joist(a-.588*Ey,b-.588*Ey,side,.381,.722,Iron,Steel);
                Pipe(a+.469*Ey,b+.469*Ey,.062,Ochre,5);
                SheetAt(.5*(a+b)-.281*Ey,.396*side,.5*(b-a),Grating);
                for(int k=0;k<spans;k++){
                    var c=Lerp(a,b,k/(double)spans);
                    var d=Lerp(a,b,(k+1)/(double)spans);
                    for(int j=0;j<5;j++){
                        var joint=Lerp(c,d,j/5.0);
                        Pipe(joint-.362*Ey,joint+.476*Ey,.041,Steel,4);
                        var p=joint-.664*m*side;
                        Joist(joint-.537*Ey,p-.536*Ey,run,.167,.169,Steel,Iron);
                    }
                    Joist(c-.861*Ey,d-.271*Ey,side,.158,.163,Steel,Iron);
                    Joist(c-.271*Ey,d-.861*Ey,side,.158,.163,Iron,Steel);
                    var pipe=c-1.213*m*side+.399*Ey;
                    Pipe(pipe-.142*run,pipe+.124*run,.391,Iron,8);
                    if(k%3==1){
                        var bay=pipe+5.327*run;
                        Duct(.161,Silver,6,bay,bay+1.362*Ey,bay+1.362*Ey+1.791*run,bay+1.791*run);
                        Box(bay+1.419*Ey+.792*run,.564,.495,.501,m==1?GasBlue:Red);
                    }
                }
            }
        }
    }
}
