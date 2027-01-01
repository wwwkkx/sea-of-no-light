using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // Canted outboard to keep the clearance plume away from the payload.
        internal static LaunchBasis RetreatPort(LaunchBasis root,int arm)
        {
            return root.Spin((4*arm+3)*Tau/16).Offset(4.993,-3.893,0).Bank(Math.PI-.319);
        }
        // This stage is waiting in parking orbit. Its open forward truss
        // leaves the service bell clear inside the annular load path.
        void TransferModule()
        {
            OrbitLight(V(-3.073,-3.461,3.073),V(-1.86,.35,1.60),V(-2.884,-3.717,2.884),Lamp);
            OrbitLight(V(3.073,-3.461,-3.073),V(1.89,.44,-1.51),V(2.884,-3.717,-2.884),Flood);
            DeparturePlatform();
            const double r=4.475;
            const int n=72;
            Cylinder(-.68,-.042,2.293,Iron,n);
            Band(-.205,2.32,.085,Nickel,n);
            Flange(-.042*Ey,Ey,2.293,2.15,Titanium,n);
            Cylinder(-.68,-.042,2.15,DarkMetal,n);
            Band(-3.73,4.089,.31,Titanium,n);
            Band(-3.934,4.183,.144,Brass,n);
            for(int j=0;j<16;j++){
                double a=j*Tau/16;
                var d=RadiusAt(a);var e=Tangent(a);
                var bottom=4.05*d-3.78*Ey;
                var top=2.185*d-.57*Ey;
                var brace=Unit(top-bottom);
                Pipe(bottom+.056*brace,bottom+.32*brace,.17,Steel,12,true);
                Pipe(top-.54*brace,top-.29*brace,.162,Titanium,12,true);
                Ring(top-.584*brace,brace,.143,.018,Copper,12,5);
                Pipe(bottom,top,.135,j%4==1?Silver:Iron,10);
                Pipe(bottom,2.185*RadiusAt(a+Tau/16)-.57*Ey,.054,Steel,8);
                Rect(top,.135*d,.193*e,.235*Ey,Iron);
                Pipe(top+.075*d,top+.203*d,.089,Steel,24,true);
                Ring(top+.181*d,d,.088,.006,Nickel,22,6);
                CapScrew(top+.202*d,d,.059,0x02565B59,true);
                var throat=top-.628*brace;
                for(int k=0;k<4;k++)Ring(throat-.024*k*brace,brace,.136,.0045,DarkMetal,24,6);
                Pipe(throat-.183*brace,throat-.128*brace,.141,0x1B737D80,22);
                var q=3.33*RadiusAt(a+.17);
                if((j&1)==0){
                    Rect(2.37*d-.552*Ey,.219*d,.061*Ey,.323*e,Iron);
                    for(int k=-1;k<=1;k+=2){
                        Rect(2.437*d-.443*Ey+k*.301*e,.149*d,.158*Ey,.033*e,Steel);
                        Pipe(2.476*d-.321*Ey+k*.258*e,2.476*d-.321*Ey+k*.342*e,.105,Titanium,10,true);
                    }
                    Sphere(q-2.579*Ey,.61,.646,.61,Foil,26,14);
                    var dir=RadiusAt(a+.17);
                    var tangent=Tangent(a+.17);
                    for(int m=-1;m<=1;m+=2){
                        Ring(q+(-2.579+m*.404)*Ey,Ey,.477,.017,Steel,24,5);
                        var tab=q+.606*dir+m*.108*tangent-2.52*Ey;
                        Rect(tab,.047*dir,.079*tangent,.061*Ey,Iron);
                        Pipe(tab,tab+.063*dir,.032,Silver,7,true);
                        var socket=q+(-2.579+m*.678)*Ey;
                        Pipe(socket-.144*Ey,socket+.144*Ey,.127,Iron,10,true);
                        Pipe(socket-.057*Ey,socket+.057*Ey,.156,Titanium,12,true);
                    }
                    Ring(q-2.52*Ey,Ey,.596,.044,Steel,24,6);
                    Pipe(q-3.18*Ey,q-3.79*Ey,.097,Iron);
                    Duct(.043,Copper,7,q-1.96*Ey,q-1.68*Ey,top-.17*Ey,top);
                }
                else{
                    var c=3.174*d-2.801*Ey;
                    Rect(c,.244*d,.368*e,.442*Ey,Blanket);
                    Duct(.059,Brass,6,c+.399*Ey,c+.818*Ey,top-.433*Ey,top);
                }
            }
            for(int j=0;j<4;j++){
                var jet=RetreatPort(LaunchBasis.Identity,j);
                var baseP=jet.At(0,.531,0);
                var arm=RadiusAt((j*4+3)*Tau/16);
                Rect(baseP-.191*arm,.253*arm,.247*Ey,.204*jet.Z,Iron);
                Pipe(baseP-.46*arm,baseP,.161,Steel,10,true);
                Tube(baseP,jet.P,.062,.182,Titanium,12);
                Flange(jet.P,-1*jet.Y,.183,.158,Nickel,12);
                Disc(jet.At(0,.053,0),-1*jet.Y,.161,Black,12);
                Ring(jet.At(0,.113,0),jet.Y,.155,.015,Copper,12,5);
            }
            // Two propellant volumes separated by a shadowed intertank.
            // The lower, smaller segment represents liquid oxygen.
            Sphere(-5.04*Ey,r-0.12,1.53,r-.12,Foil,48,8,0,Math.PI*.5);
            Sleeve(-5.14,-3.899,r,4.18,Blanket,n);
            Cylinder(-18.72,-5.14,r,Blanket,n);
            Band(-5.068,r+.038,.24,Steel,n);
            Band(-5.74,r+.05,.47,Shield,n);
            Band(-6.16,r+.045,.182,Red,n);
            Band(-18.49,r+.029,.32,Titanium,n);
            Cylinder(-19.32,-18.72,r-.137,DarkMetal,n);
            Cylinder(-24.972,-19.31,r,Ceramic,n);
            Band(-19.36,r+.047,.286,Iron,n);
            Band(-24.79,r+.049,.25,Iron,n);
            Sleeve(-26.27,-24.972,4.033,r,Titanium,n,true);
            Band(-26.24,4.096,.192,Steel,n);
            for(int j=0;j<16;j++){
                double a=j*Tau/16;
                var d=RadiusAt(a);var e=Tangent(a);
                Rect(4.43*d-19.04*Ey,.096*d,.066*e,.342*Ey,Steel);
                Rect(4.47*d-12.229*Ey,.023*d,.067*e,6.994*Ey,Steel);
                if(j%4==1){
                    var box=4.47*d-4.557*Ey;
                    Rect(box,.252*d,.496*e,.317*Ey,Iron);
                    RcsCluster(4.55*d-4.603*Ey,d,e);
                    RcsCluster(4.63*d-24.167*Ey,d,e);
                    var h=4.62*d-24.388*Ey;
                    Rect(h,.194*d,.587*e,.382*Ey,Carbon);
                    for(int m=-1;m<=1;m+=2){
                        var top=4.656*d+.173*m*e;
                        Duct(.124,m==1?Silver:Steel,10,top-4.361*Ey-.42*d,top-4.361*Ey,top-25.19*Ey,
                            4.174*d+.164*m*e-25.87*Ey,3.777*d+.164*m*e-26.22*Ey);
                        for(int p=0;p<10;p++)Pipe(top-(5.22+p*2.03)*Ey,top-(5.342+p*2.03)*Ey,.16,Iron,9);
                    }
                }
                if((j&1)==0){
                    var equipment=4.596*d-20.534*Ey;
                    Rect(equipment,.276*d,.457*e,.558*Ey,Silver);
                    Rect(equipment+.305*d,.056*d,.417*e,.489*Ey,Foil);
                    Rect(equipment+.387*d,.058*d,.163*e,.243*Ey,Iron);
                    var optic=equipment+.481*d+.092*Ey;
                    Pipe(optic-.072*d,optic,.114,Titanium,12,true);
                    Disc(optic+.001*d,d,.085,Glazed,12);
                }
                var foot=3.85*d-26.57*Ey;
                Pipe(foot,4.016*d-25.879*Ey,.143,Silver,8);
                Pipe(foot,-26.24*Ey+1.66*d,.117,Iron,8);
            }
            for(int j=0;j<9;j++)Band(-6.55-j*1.434,r+.026,.116,j%3==1?0x1B938E85u:0x1BC5C0AFu,n);
            for(int j=0;j<3;j++)Band(-20.838-j*1.24,r+.062,.104,Titanium,n);
            for(int j=0;j<2;j++){
                var side=j==0?-1:1;
                var center=2.061*side*Ex;
                Bell(center-30.631*Ey,1.783,4.517,.312,42,true);
                var a=center-26.997*Ey;
                for(int m=-1;m<=1;m+=2){
                    Duct(.163,Steel,9,a+.31*m*Ez,a+1.17*m*Ez,a+1.67*m*Ez+.771*Ey);
                    Pipe(a+.626*m*Ez,a+1.86*m*Ez+.52*Ey,.13,DarkMetal);
                }
            }
            for(int i=0;i<2;i++){
                var p=V(0,-26.427,(2*i-1)*2.44);
                Sphere(p,.619,.506,.619,Foil,16,9);
                Ring(p,Ey,.621,.036,Titanium);
                Duct(.047,Copper,8,p-.44*Ey,p-.752*Ey,p-.752*Ey+.893*Ex,p+.10*Ey+1.394*Ex);
            }
        }
        void DockHook()
        {
            ClampHardware(.661,.063,.089);
            Pipe(-.244*Ez,.244*Ez,.118,Iron,12,true);
            Pipe(-.258*Ez,.258*Ez,.076,Copper,12,true);
            for(int side=-1;side<=1;side+=2){
                var toe=V(-.063,.661,side*.089);
                Beam(side*.089*Ez,toe,.087,.105,Ez,Titanium);
                Beam(toe,toe-.17*Ex,.101,.092,Ez,Ochre);
            }
            Box(-.185,.658,0,.163,.086,.224,Charcoal);
            Pipe(-.065*Ex+.162*Ey,-.028*Ex+.518*Ey,.056,Steel,8);
        }
        void DockCollar()
        {
            Cylinder(-.241,0,2.121,Brass,54);
            Flange(default,Ey,2.121,2.034,Titanium,54);
            Band(-.064,2.141,.062,Iron,54);
            Cylinder(-.241,0,2.034,Charcoal,54);
            Ring(-.021*Ey,Ey,2.128,.018,Steel,54,4);
            Ring(-.176*Ey,Ey,2.073,.032,Charcoal,54,4);
            for(int i=0;i<16;i++){
                var d=RadiusAt(i*Tau/16);
                var p=2.078*d;
                Pipe(p-.164*Ey,p,.041,Iron,8,true);
            }
        }

        void DeparturePlatform()
        {
            // Filling, telemetry and latching hardware on the open end of the
            // transfer module. The inward-facing tunnel remains clear of the
            // approaching service bell and its six auxiliary outlets.
            Ring(-.681*Ey,Ey,2.219,.059,Iron,56,4);
            Ring(-.413*Ey,Ey,2.317,.039,Steel,56,4);
            Band(-.143,2.311,.116,0x1B989D9F,64);
            Ring(-3.628*Ey,Ey,4.082,.086,DarkMetal,64,5);
            Ring(-3.825*Ey,Ey,3.729,.074,Copper,64,4);
            for(int j=0;j<16;j++){
                double a=Tau*(j+.5)/16;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=2.317*d-.32*Ey;
                var bottom=4.02*d-3.62*Ey;
                var joint=2.417*d-.636*Ey;
                Cover(p-.077*d,.174*e,.152*Ey,.052,.103,Titanium,Iron);
                Cover(p+.027*d,.151*e,.111*Ey,.038,.029,Charcoal,Steel);
                for(int k=-1;k<=1;k+=2){
                    var b=p+.084*k*e;
                    Pipe(b+.042*d,b+.077*d,.044,Iron,8,true);
                    Disc(b+.079*d,d,.029,k==1?Glazed:Ochre,8);
                    var anchor=joint+.133*k*e;
                    Pipe(b-.055*Ey+.063*d,anchor,.019,Black,6);
                }
                var shoe=4.028*d-3.725*Ey;
                Cover(shoe,.282*e,.116*Ey,.041,.112,Framed,Iron);
                for(int k=-1;k<=1;k+=2)
                    Stud(shoe+.112*d+k*.171*e,d,.037,Iron);
                var unit=Unit(joint-bottom);
                var nx=Cross(e,unit);
                var mid=.5*(joint+bottom);
                if(j%2==0){
                    var h=mid+.641*unit+.456*nx;
                    Beam(h,.351*unit+mid,.062,.077,e,DarkMetal);
                    var q=h+.193*nx;
                    Cover(h-.041*nx,.269*e,.293*unit,.059,.222,Silver,Steel);
                    Cover(q-.012*nx,.212*e,.253*unit,.059,.067,Iron,Charcoal);
                    Quilt(q+.056*nx,.194*e,.236*unit,.033,0x04B09050,Steel);
                    for(int side=-1;side<=1;side+=2){
                        var f=h+.151*side*e;
                        Loom(f+.266*unit,joint+.126*side*e,.154*nx+.128*side*e,.019,Charcoal);
                        Loom(f-.281*unit,bottom+.243*side*e,.212*nx-.097*side*e,.026,side<0?Brass:Iron);
                    }
                }
                else{
                    var u=2.617*d-1.244*Ey;
                    Beam(u,2.374*d-.688*Ey,.078,.066,e,Iron);
                    Beam(u,3.62*d-3.073*Ey,.058,.064,e,Titanium);
                    for(int k=-1;k<=1;k+=2){
                        var shift=.092*k*e;
                        var start=u+shift;
                        Pipe(start,start+.314*unit,.081,Steel,10,true);
                        Stud(start+.311*unit,unit,.063,Iron);
                        var attach=start+.072*nx+.061*unit;
                        Pipe(start,attach,.039,0x02576061,16,true);
                        var input=joint+shift+.031*nx;
                        var dir=Unit(input-attach+.598*nx);
                        var other=Unit(attach-input+.598*nx);
                        Ferrule(attach,dir,.022,0x02938D80);
                        Ferrule(input,other,.022,0x028D8C81);
                        Loom(attach,input,.1495*nx,.022,k>0?0x02966143u:0x02292C2Du,13);
                        for(int rib=0;rib<4;rib++)
                            Ring(attach+(.047+.009*rib)*dir,dir,.021,.003,DarkMetal,14,5);
                    }
                }
            }
            // Interrupted barrel insulation. Harnesses and valve indicators
            // follow the strut spacing. More reflective covers face the Sun.
            for(int j=0;j<16;j++){
                double a=Tau*(j+.5)/16;
                var d=RadiusAt(a);var e=Tangent(a);
                if(j%3==0){
                    Tube(-18.343*Ey,-6.399*Ey,4.482,4.482,j%2==0?0x10D2CBBAu:0x10CFCABCu,5,false,a-.177,.354);
                    for(int k=-1;k<=1;k+=2){
                        var edge=RadiusAt(a+.174*k);
                        var u=Tangent(a+.174*k);
                        SheetAt(4.494*edge-12.32*Ey,.017*u,5.944*Ey,0x02706B61);
                    }
                }
                var eq=4.458*d-4.752*Ey;
                if(j%2==1){
                    Cover(eq-.266*d,.382*e,.278*Ey,.054,.284,Silver,Iron);
                    Quilt(eq+.022*d,.353*e,.246*Ey,.031,0x10BCB29E,Steel);
                    for(int k=-1;k<=1;k+=2)
                        Loom(eq+.233*k*e+.217*Ey,4.142*d-3.855*Ey+.122*k*e,
                            .171*d+.064*k*e,.038,k<0?Steel:Charcoal);
                }
                else{
                    var n=Unit(d+.232*Ey);
                    var y=Cross(n,e);
                    Inspection(eq-.056*d,e,y,.382,.251,Framed,j%4==0);
                }
                if(j%4!=0)continue;
                var det=4.479*d-9.614*Ey;
                Cover(det-.102*d,.463*e,.716*Ey,.097,.23,Iron,Steel);
                Cover(det+.127*d,.404*e,.669*Ey,.07,.067,Framed,Iron);
                Quilt(det+.195*d,.359*e,.621*Ey,.072,0x04B48D4A,Steel);
                for(int k=-1;k<=1;k+=2){
                    var slot=4.528*d+k*.264*e;
                    Pipe(slot-18.462*Ey,slot-10.244*Ey,.041,k<0?Charcoal:Steel,7);
                    for(int z=0;z<4;z++){
                        var p=slot-(11.073+z*1.817)*Ey;
                        Pipe(p-.047*Ey,p+.047*Ey,.061,Titanium,8,true);
                    }
                }
            }
            Band(-5.385,4.486,.116,Fastened,72);
            Band(-18.195,4.49,.116,0x1BC0BCAD,72);
            Band(-23.612,4.49,.116,Fastened,72);
        }
        void ClampHardware(double span,double reach,double width)
        {
            // Recessed tie rod, cable bight and witness edges. These travel
            // with the moving latch, not with the fixed receiving flange.
            var top=span*Ey-reach*Ex;
            for(int i=-1;i<=1;i+=2){
                var h=width*i*Ez;
                var p=.158*Ey+h;
                var q=top-.154*Ey+h;
                Pipe(p,q,.019,DarkMetal,7);
                Pipe(p,.5*(p+q),.033,Silver,7);
                Loom(p+.021*Ex,q+.018*Ex,.071*Ex,.013,Black,5);
                var c=top-.102*Ey+h;
                Pipe(c-.042*Ez,c+.042*Ez,.047,Titanium,10,true);
                Stud(c+.039*i*Ez,i*Ez,.029,Charcoal);
            }
            Beam(top-.128*Ey,top+.035*Ex,.041,.056,Ez,Steel);
            var cross=top-.183*Ey;
            Pipe(cross-width*Ez,cross+width*Ez,.031,Steel,8);
        }
    }
}
