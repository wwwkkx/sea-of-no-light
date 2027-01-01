using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // The unoccupied exterior of the crew vehicle. The middle equipment
        // bay sets the origin, +Y is the docking collar and +Z the visor.
        void Craft()
        {
            OrbitLight(V(-2.27,3.98,-1.784),V(-1.65,-3.33,-1.9),V(-2.016,4.235,-1.70),Lamp);
            OrbitLight(V(-2.27,3.98,1.784),V(-4.11,-1.96,.89),V(-2.016,4.235,1.70),Flood);
            OrbitLight(V(2.27,-4,-1.78),V(6.4,0,0),V(1.589,-3.607,-1.451),Lamp);
            OrbitLight(V(2.27,-4,1.78),V(6.4,0,0),V(1.589,-3.607,1.451),Flood);
            ReturnModule();
            ServiceRacks();
            TailPlates();
            // Main vacuum bell and low impulse attitude units.
            Bell(-9.43*Ey,1.14,2.34,.27,80,true);
            Cylinder(-7.22,-7.032,1.832,Iron,54,true);
            Sleeve(-7.032,-6.86,2.151,2.13,Iron,54);
            Cylinder(-6.86,-6.13,2.13,0x04AC8D53,54);
            Band(-6.69,2.166,.11,Titanium,60);
            Band(-6.928,2.158,.197,Steel,64);
            Flange(-7.032*Ey,-1*Ey,2.158,1.827,Titanium,64);
            for(int i=0;i<8;i++){
                var d=RadiusAt(Tau*i/8);var side=Tangent(Tau*i/8);
                // Both sets of hooks bear on this single reinforced land.
                // The sacrificial insert and the steel backing once ended on
                // the SAME radius (2.352 m). Recess the saddle, keep the
                // bearing datum for both claw sets. A small bevel spans the
                // 7 mm stand-off. No hidden face lies under the contact plane.
                Rect(2.2185*d-6.848*Ey,.1265*d,.197*side,.11*Ey,Iron);
                var land=2.345*d-6.848*Ey;
                Cover(land,.123*side,.070*Ey,.012,.007,0x02C38D47u,0x0277684Bu);
            }
            Sleeve(-6.13,-5.74,2.13,2.224,Steel,54,true);
            for(int k=0;k<6;k++){
                double a=k*Tau/6;
                var dir=RadiusAt(a);
                var side=Tangent(a);
                var nozzle=1.634*dir-7.86*Ey;
                Tube(nozzle,nozzle+.47*Ey,.265,.099,Iron,56);
                Pipe(nozzle+.46*Ey,nozzle+.82*Ey,.108,Steel,14,true);
                Ring(nozzle,Ey,.261,.025,0x1A51463E,58,8);
                Disc(nozzle+.296*Ey,-1*Ey,.134,Carbon,36);
                for(int m=-1;m<=1;m+=2)
                    Pipe(nozzle+.38*Ey+m*.12*side,nozzle+.81*Ey+m*.29*side,.036,Titanium,6);
            }
            // Pierced outer truss. Each vessel has a shield, upper and
            // lower plumbing connections and a pair of mounting saddles.
            Cylinder(-5.75,-3.39,1.49,Carbon,44,true);
            for(int i=0;i<8;i++){
                double a=Tau*(i+.5)/8;
                var d=RadiusAt(a);var side=Tangent(a);
                var p=1.66*d-4.53*Ey;
                Sphere(p,.574,.966,.574,i%2==0?0x04C4A05Fu:Titanium,26,14);
                for(int j=-1;j<=1;j+=2){
                    Ring(p+j*.334*Ey,Ey,.547,.042,Steel,24,6);
                    Ring(p+j*.776*Ey,Ey,.341,.018,j<0?Brass:Silver,20,5);
                    Pipe(p+j*.88*Ey,p+j*1.24*Ey,.088,Copper,10);
                    Pipe(p+j*.941*Ey,p+j*1.024*Ey,.144,Iron,12,true);
                    Pipe(p+j*1.012*Ey,p+j*1.071*Ey,.118,Steel,10,true);
                    var clamp=p+.548*d+j*.334*Ey;
                    Rect(clamp,.061*d,.043*Ey,.103*side,Iron);
                    Pipe(clamp,clamp+.078*d,.044,Silver,7,true);
                }
                var p1=2.09*RadiusAt(Tau*(i+1)/8);
                Pipe(p1-5.86*Ey,p1-3.2*Ey,.075,Silver,8);
                Pipe(p1-5.75*Ey,2.26*d-3.31*Ey,.045,Iron,6);
                Duct(.031,Copper,6,p+1.13*Ey,p+.39*d+1.13*Ey,p+.39*d+.61*side+.82*Ey,
                    p+.39*d+.61*side-1.02*Ey,p-1.14*Ey);
            }
            // Avionics, thermal insulation, star trackers and access bays.
            Band(-3.32,2.284,.236,Iron);
            Cylinder(-3.24,1.94,2.233,CarbonCloth,64,true);
            for(int i=0;i<12;i++){
                double a=Tau*(i+.5)/12;
                var d=RadiusAt(a);var side=Tangent(a);
                Rect(2.225*d-.474*Ey,.094*d,.47*side,2.435*Ey,i%3==0?Basalt:NightSkin);
                var carrier=2.33*d-.718*Ey;
                Rect(carrier,.066*d,.385*side,.92*Ey,i%3==1?BlueSteel:CarbonCloth);
                if(i==1 || i==7){
                    // Recessed identity panel in the two opposing rack
                    // doors. Keep each fastener clear of the lettering.
                    var c=carrier+.074*d;
                    Cover(c-.015*d,.339*side,.873*Ey,.055,.043,NightSkin,BlueSteel);
                    AresW(c+.032*d,Ey,side,.333,Letter,Cinnabar);
                    for(int j=-1;j<=1;j+=2){
                        var f=c+.029*d+j*.773*Ey;
                        for(int k=-1;k<=1;k+=2)Stud(f+k*.254*side,d,.014,Titanium);
                        SheetAt(c+.029*d+j*.283*side,.618*Ey,.005*side,j>0?Signal:Iron);
                    }
                }else Rect(carrier+.068*d,.025*d,.326*side,.867*Ey,i%3==1?Louver:BlueSteel);
                if(i%3!=1){
                    Rect(carrier+.103*d,.021*d,.293*side,.814*Ey,i%2==0?NightSkin:Basalt);
                    for(int j=0;j<3;j++){
                        var q=carrier+.133*d+(-.61+j*.52)*Ey;
                        Rect(q,.024*d,.195*side,.077*Ey,Iron);
                        Rect(q+.032*d,.022*d,.11*side,.049*Ey,Silver);
                    }
                }
                var joint=2.26*RadiusAt(Tau*i/12);
                Pipe(joint-3.06*Ey,joint+1.971*Ey,.044,Titanium,6);
                for(int k=0;k<3;k++){
                    var p=joint+(1.62-k*2.14)*Ey;
                    Rect(p,.122*d,.135*side,.047*Ey,Steel);
                    Rect(p+.131*d,.028*d,.096*side,.034*Ey,Orange);
                }
            }
            for(int q=-1;q<=1;q+=2)for(int j=-1;j<=1;j+=2){
                var hub=q*2.31*Ex+j*2.74*Ey;
                Box(hub,.57,.66,.79,Titanium);
                Pipe(hub-.48*Ez,hub+.48*Ez,.234,Iron,17,true);
                Pipe(hub-.523*Ez,hub+.523*Ez,.162,GoldHub,15,true);
            }
            for(int j=0;j<4;j++){
                double a=Tau*(j+.5)/4;
                D3 r=RadiusAt(a),d=Tangent(a);
                RcsCluster(2.362*r+1.293*Ey,r,d);
                RcsCluster(2.22*r-5.78*Ey,r,d);
                for(int c=-1;c<=1;c+=2){
                    var point=2.362*r+c*.214*d;
                    Duct(.037,c<0?Steel:Brass,6,2.19*r-5.81*Ey,
                        point-5.42*Ey,point-3.55*Ey,point+.16*r-3.01*Ey,point+.16*r+.89*Ey);
                }
            }
            // Pressurized transfer volume. Metallic leak shields alternate
            // with graphite micrometeoroid shields and recessed hard points.
            Band(1.917,2.404,.21,Iron);
            Cylinder(2.016,3.75,2.364,BlackTile,68,true);
            Band(2.22,2.40,.081,Signal);
            Band(3.68,2.401,.175,BlueSteel);
            Band(3.614,2.406,.016,Silver);
            for(int k=0;k<14;k++){
                double a=k*Tau/14;
                var d=RadiusAt(a);var side=Tangent(a);
                Rect(2.355*d+2.906*Ey,.041*d,.125*side,.577*Ey,Silver);
                Rect(2.386*d+2.906*Ey,.038*d,.066*side,.417*Ey,Iron);
                if(k%3==1){
                    var pin=2.437*d+3.39*Ey;
                    Disc(pin,d,.094,Lamp,10);
                }
            }
            // Heatshield shoulder, return shell and inset multilayer viewports.
            Sleeve(3.741,4.201,2.434,2.715,Titanium,68,true);
            Cylinder(4.19,4.713,2.712,Carbon,68);
            Band(4.464,2.735,.117,DarkMetal);
            Sleeve(4.692,5.286,2.712,2.639,Basalt,68);
            Sleeve(5.277,7.896,2.639,1.537,NightSkin,68);
            Sleeve(7.891,8.442,1.537,1.141,Shield,68,true);
            for(int i=0;i<18;i++){
                double a=Tau*i/18;
                var d=RadiusAt(a);
                Pipe(2.636*d+5.291*Ey,1.551*d+7.882*Ey,.019,BlueSteel,5);
                var point=2.724*d+4.704*Ey;
                Rect(point,.027*d,.074*Tangent(a),.127*Ey,i%3==1?Orange:Steel);
            }
            Window(-Math.PI*.5, .877,1.065);
            Window(-Math.PI*.5+.668,.56,.844);
            Window(-Math.PI*.5-.668,.56,.844);
            Window(Math.PI*.5,.818,.86);
            for(int i=0;i<2;i++){
                D3 d=i==0?Ex:(-1)*Ex;
                D3 normal=Unit(d+.421*Ey);
                var o=2.27*d+6.243*Ey;
                Pipe(o-.108*normal,o+.109*normal,.738,Titanium,32,true);
                Pipe(o+.098*normal,o+.154*normal,.642,Basalt,32,true);
                Ring(o+.158*normal,normal,.577,.023,Iron,32,6);
                var up=Unit(Ey-.421*d);
                Disc(o+.162*normal+.126*up,normal,.271,Glass,20);
                Ring(o+.165*normal+.126*up,normal,.276,.027,Silver,20,5);
                Rect(o+.183*normal-.309*up,.103*Ez,.067*up,.029*normal,Orange);
            }
            // Service hatch pins, RCS feed covers, star trackers and an
            // annular cold-side seal on the return capsule.
            for(int j=0;j<8;j++){
                double a=(j+.5)*Tau/8;
                var d=RadiusAt(a);var e=Tangent(a);
                var normal=Unit(d+.421*Ey);var up=Unit(Ey-.421*d);
                var q=1.706*d+7.52*Ey;
                Rect(q+.008*normal,.186*e,.169*up,.075*normal,Titanium);
                Rect(q+.074*normal,.158*e,.143*up,.025*normal,Carbon);
                for(int m=-1;m<=1;m+=2){
                    var port=q+.087*normal+m*.078*e;
                    Tube(port,port+.088*normal,.035,.071,Iron,9);
                    Disc(port+.081*normal,normal,.051,Glazed,9);
                }
                var lower=2.695*d+4.982*Ey;
                Rect(lower,.198*e,.162*Ey,.057*d,BlueSteel);
                Rect(lower+.059*d,.168*e,.112*Ey,.029*d,Carbon);
                Rect(lower+.089*d,.102*e,.033*Ey,.017*d,j%4==1?Lamp:Ochre);
            }
            Ring(5.269*Ey,Ey,2.648,.036,Silver,52,5);
            Ring(7.898*Ey,Ey,1.55,.042,DarkMetal,52,5);
            Avionics();
            Cylinder(8.401,8.654,1.171,Titanium,42,true);
            Cylinder(8.65,9.074,.934,Iron,42,true);
            Band(8.739,1.023,.091,Steel);
            Band(8.964,1.026,.091,Silver);
            Disc(9.082*Ey,Ey,.815,DarkMetal,36);
            Disc(9.098*Ey,Ey,.646,Carbon,36);
            Ring(9.111*Ey,Ey,.704,.042,Steel,36,5);
            for(int i=0;i<12;i++){
                var r=RadiusAt(Tau*i/12);
                Rect(.915*r+9.08*Ey,.163*r,.099*Tangent(Tau*i/12),.076*Ey,Titanium);
                if(i%4==0){
                    var base0=.899*r+9.072*Ey;
                    Rect(base0+.153*Ey,.091*r,.125*Tangent(Tau*i/12),.174*Ey,Silver);
                    Rect(base0+.34*Ey,.082*r,.083*Tangent(Tau*i/12),.038*Ey,Ochre);
                }
            }
        }
        const uint GoldHub=0x02C89A5B;
        void Window(double angle,double width,double height)
        {
            D3 r=RadiusAt(angle),side=Tangent(angle);
            D3 up=Unit(Ey-.421*r),normal=Unit(r+.421*Ey);
            var center=2.237*r+6.318*Ey;
            D3 Corner(int i,double w,double h,double radius,double depth){
                int k=(i%20)/5;
                double a=Math.PI*.5*(k+i%5*.25);
                double x=(k==0||k==3?w-radius:radius-w)+radius*Math.Cos(a);
                double y=(k<2?h-radius:radius-h)+radius*Math.Sin(a);
                return center+depth*normal+x*width*side+y*height*up;
            }
            void Frame(double w,double h,double r,double d,double x,double y,double b,double e,uint material){
                for(int i=0;i<20;i++){
                    Sheet(Corner(i,w,h,r,d),Corner(i+1,w,h,r,d),
                        Corner(i+1,x,y,b,e),Corner(i,x,y,b,e),material);
                }
            }
            Frame(.607,.628,.203,-.026,.554,.581,.186,.137,Steel);
            Frame(.554,.581,.186,.137,.509,.536,.167,.153,Titanium);
            Frame(.509,.536,.167,.153,.477,.502,.151,.157,Iron);
            Frame(.477,.502,.151,.157,.446,.476,.138,.116,Carbon);
            Frame(.446,.476,.138,.116,.427,.458,.124,.115,Nickel);
            int middle=Add(center+.114*normal,normal,Glazed,width*.5,height*.5);
            for(int j=0;j<=20;j++){
                var p=Corner(j,.428,.459,.125,.114);
                int k=Add(p,normal,Glazed,width*.5+Dot(p-center,side),height*.5+Dot(p-center,up));
                if(j!=0)Triangle(middle,k-1,k);
            }
            for(int i=-1;i<=1;i+=2){
                for(int k=0;k<5;k++){
                    var p=center+.149*normal+(.341-k*.17)*width*side+i*.548*height*up;
                    Pipe(p,p+.018*normal,.0194,Silver,6,true);
                }
                for(int k=0;k<4;k++){
                    var p=center+.149*normal+i*.526*width*side+(.29-k*.194)*height*up;
                    Pipe(p,p+.022*normal,.0189,Silver,6,true);
                }
            }
        }
        void Avionics()
        {
            // Deployable optics stay clear of the two radiator hinges.
            for(int j=0;j<6;j++){
                double a=Tau*(j+.5)/6;
                if(j==1 || j==4)a+=.384;
                var r=RadiusAt(a);var e=Tangent(a);
                var port=2.371*r+1.163*Ey;
                Rect(port,.151*r,.248*e,.293*Ey,Titanium);
                Rect(port+.146*r,.084*r,.212*e,.246*Ey,Iron);
                var bore=port+.222*r;
                Tube(bore,bore+.196*r,.133,.193,DarkMetal,14);
                Disc(bore+.163*r,r,.155,Glazed,14);
                Ring(bore+.194*r,r,.191,.018,Steel,14,4);
                var cable=2.413*r+.31*e;
                Duct(.023,Brass,6,cable+1.231*Ey,cable+.34*Ey,cable+.297*e+.34*Ey,
                    cable+.297*e-1.907*Ey,cable+.297*e-2.184*Ey-.312*r);
                var h=2.131*r-5.935*Ey;
                Rect(h,.113*r,.289*e,.133*Ey,Iron);
                Rect(h+.122*r,.071*r,.245*e,.082*Ey,j%2==0?Copper:GoldHub);
                for(int m=-1;m<=1;m+=2){
                    var line=2.212*r+m*.228*e-5.617*Ey;
                    Pipe(line,line+.139*r,.071,Steel,8,true);
                    Disc(line+.147*r,r,.047,Glazed,9);
                }
            }
            for(int i=0;i<2;i++){
                int sign=i==1?1:-1;
                var space=V(sign*.964,-2.331,2.238);
                Box(space,.339,.503,.424,Iron);
                Box(space+.224*Ez,.274,.432,.119,Foil);
                Box(space+.296*Ez,.211,.126,.094,DarkMetal);
            }
        }
        void RcsCluster(D3 hub,D3 outward,D3 edge)
        {
            Rect(hub,.341*edge,.287*Ey,.173*outward,0x02404748);
            Cover(hub+.154*outward,.334*edge,.272*Ey,.043,.061,0x022A2D32,Steel);
            Cover(hub+.213*outward,.314*edge,.251*Ey,.041,.013,0x1A544D44,Iron);
            // The nozzle actually opens into a taper. An annular land and
            // internal throat replace the flat dark end caps on the clusters.
            void Port(D3 end,D3 axis,double r){
                var a=end-.198*axis;
                Tube(a,end,.39*r,r,0x1A8A8177,36);
                Tube(end-.159*axis,end,.316*r,.922*r,0x1A36312F,36,false,0,Tau,true);
                Flange(end,axis,r,.921*r,0x1A837F75,36);
                Disc(end-.132*axis,axis,.443*r,0x05151516,24);
                Ring(end-.004*axis,axis,r,.007,0x02AF9A7F,36,7);
                Ring(end-.054*axis,axis,.836*r,.007,0x1A735C49,36,6);
                Pipe(a-.013*axis,a+.069*axis,.631*r,0x1A665441,24);
            }
            for(int side=-1;side<=1;side+=2){
                var p=hub+side*.171*edge;
                Port(p+.364*outward,outward,.132);
                Port(hub+side*.489*edge,side*edge,.153);
                for(int j=-1;j<=1;j+=2){
                    var corner=hub+.225*outward+.217*side*Ey+j*.253*edge;
                    CapScrew(corner,outward,.018,Nickel,j<0);
                    var tee=p+.164*j*Ey+.228*outward;
                    Pipe(tee-.014*outward,tee+.018*outward,.023,Nickel,14,true);
                    Loom(tee+.015*outward,p+.193*j*Ey+.101*side*edge+.221*outward,
                        .048*outward,.006,0x02A4774A,8);
                }
                var strip=hub+side*.192*Ey+.229*outward;
                Rect(strip,.063*edge,.017*Ey,.004*outward,0x02545C60);
            }
        }
        // All sixteen copies share this cell geometrical section. The wing
        // pivots around local Y. The hinge transform uses its exact pitch.
        internal const double CellSpan=3.796,Width=2.38,CellOffset=.075,CellRoot=.653;
        void CellPanel()
        {
            CellHardware();
            double l=CellSpan*.5;
            Box(l,0,0,CellSpan-.067,Width,.047,Iron);
            for(int i=-1;i<=1;i+=2){
                Box(l,0,.029*i,CellSpan-.132,Width-.106,.014,0x022F363C);
                for(int k=1;k<4;k++)
                    Box(k*CellSpan*.25,0,i*.037,.015,Width-.078,.013,Silver);
                Box(l,0,i*.037,CellSpan-.114,.041,.012,Brass);
                Box(l,i*(Width*.5-.012),0,CellSpan-.05,.034,.082,Titanium);
                LeafShoe(i);
            }
            for(int side=-1;side<=1;side+=2){
                var root=V(.176,.219*side,-.05);
                Box(root,.224,.166,.037,Iron);
                Box(root-.025*Ez,.136,.126,.017,GoldHub);
                Pipe(root+.117*Ex-.012*Ez,root+.428*Ex-.012*Ez,.016,Brass,6);
                Box(l,.955*side,-.047,CellSpan-.164,.024,.041,Copper);
                var landing=V(CellSpan-.109,.994*side,0);
                for(int f=-1;f<=1;f+=2){
                    var h=f*Ez;
                    Cover(landing,.067*Ex,.073*f*Ey,.019,.048,Titanium,Iron);
                    Cover(landing+.048*h,.058*Ex,.066*f*Ey,.016,.006,Steel,Titanium);
                    Pipe(landing+.053*h,landing+.062*h,.032,DarkMetal,18,true);
                    Disc(landing+.0625*h,h,.021,0x025D5C59u,18);
                    for(int v=-1;v<=1;v+=2)
                        CapScrew(landing+.054*h+v*.04*Ex+v*.046*Ey,h,.009,Nickel);
                }
            }
            // Interleaved knuckles. The first edge has two pairs of
            // lugs, the opposite edge has three, for a common hinge pin.
            void Knuckle(bool near,double pos,double half){
                var p=V(near?0:CellSpan,pos,near?-CellOffset:CellOffset);
                Pipe(p-half*Ey,p+half*Ey,.041,near?Steel:Iron,28,true);
                for(int j=-1;j<=1;j+=2){
                    var end=p+j*half*Ey;
                    var axis=j*Ey;
                    Pipe(end-.009*axis,end-.004*axis,.0422,DarkMetal,24);
                    Flange(end+.0005*axis,axis,.039,.025,0x02857456u,24);
                    Ring(end-.013*axis,axis,.0405,.0017,Titanium,22,4);
                }
                var flange=V(near?.108:CellSpan-.108,pos,0);
                Beam(p,flange,half*1.57,.036,Ey,Titanium);
            }
            for(int k=-1;k<=1;k+=2){
                Knuckle(true,k*.936,.089);
                Knuckle(true,k*.341,.143);
                Knuckle(false,k*.652,.105);
            }
            Knuckle(false,0,.17);
            Pipe(V(CellSpan,-1.069,CellOffset),V(CellSpan,1.069,CellOffset),.023,0x028D714Du,22,true);
        }
        // The short root truss carries the roll bearing. The swivel on the
        // other side rotates with all four hinges of the array.
        void PanelRoot()
        {
            ArrayFoot();
            Pipe(-.46*Ez,.46*Ez,.155,Iron,12,true);
            for(int side=-1;side<=1;side+=2)
                Pipe(.078*Ex+side*.22*Ez,.411*Ex+side*.08*Ez,.079,Steel,10);
            Pipe(.224*Ex-.32*Ez,.224*Ex+.32*Ez,.097,Iron,9,true);
            Pipe(.224*Ex-.344*Ez,.224*Ex+.344*Ez,.066,Titanium,9,true);
            Box(.251,0,0,.221,.216,.288,Carbon);
            Box(.251,.114,0,.156,.054,.194,Foil);
            Pipe(.287*Ex,.419*Ex,.176,DarkMetal,14,true);
            Pipe(.369*Ex,.415*Ex,.183,Titanium,14,true);
            Duct(.028,Copper,6,-.314*Ez,.065*Ey-.113*Ez,.219*Ex+.084*Ey-.155*Ez,
                .342*Ex+.081*Ey-.137*Ez);
        }
        void WingSwivel()
        {
            WingLights();
            Pipe(-.237*Ex,-.157*Ex,.159,Titanium,14,true);
            Pipe(-.202*Ex,-.154*Ex,.163,0x02987849u,36,true);
            Pipe(-.178*Ex,-.173*Ex,.164,Iron,36);
            Pipe(-.16*Ex,-.152*Ex,.165,Nickel,36,true);
            Tube(-.15*Ex,-.138*Ex,.139,.132,DarkMetal,36,true);
            for(int slot=0;slot<12;slot++){
                var d=Math.Cos(slot*Tau/12)*Ey+Math.Sin(slot*Tau/12)*Ez;
                CapScrew(-.151*Ex+.148*d,Ex,.008,Titanium,slot%3==0);
            }
            for(int k=-1;k<=1;k+=2)
                Pipe(-.173*Ex+k*.082*Ez,k*.132*Ez,.038,Silver,9);
            Pipe(-.17*Ez,.17*Ez,.043,Iron,12,true);
            Pipe(-1.064*Ez,1.064*Ez,.023,0x02866D4Eu,20,true);
            for(int k=-1;k<=1;k+=2){
                var axis=k*Ez;
                var end=1.029*axis;
                Pipe(.509*axis,.755*axis,.041,Titanium,28,true);
                Pipe(end,end+.029*axis,.033,0x02866D4Eu,26,true);
                Ring(end+.017*axis,axis,.033,.003,Iron,22,5);
                Flange(end+.03*axis,axis,.031,.017,Nickel,20);
                CapScrew(end+.036*axis,axis,.014,Iron,true);
                LeafCoil(default,axis,Ex,12);
                Pipe(-.112*Ex+k*.117*Ez,k*.657*Ez,.027,Iron,8);
            }
        }
        void Antenna()
        {
            FeedSupports();
            // Collapsible parabolic high-gain aerial and a three-point feed.
            Pipe(default,.82*Ez,.061,Silver);
            D3 center=.80*Ez;
            const int sides=24;
            const double r=.849;
            for(int i=0;i<6;i++){
                double q=i/6.0,e=(i+1)/6.0;
                Tube(center+(.29*q*q)*Ez,center+(.29*e*e)*Ez,
                    Math.Max(.018,q*r),e*r,Blanket,sides);
            }
            Ring(center+.29*Ez,Ez,r,.019,Steel,sides,5);
            for(int i=0;i<3;i++){
                double phi=Tau*i/3;
                D3 a=center+.29*Ez+r*(Math.Sin(phi)*Ex+Math.Cos(phi)*Ey);
                Pipe(a,center+.82*Ez,.016,Iron,5);
            }
            Pipe(center+.68*Ez,center+.886*Ez,.086,Titanium,10,true);
        }
        void Radiator()
        {
            ThermalLines();
            Box(0,0,.89,1.26,.057,1.78,CarbonCloth);
            for(int k=0;k<13;k++)
                Box(0,.032,.102+.13*k,1.227,.058,.041,Silver);
            for(int k=-1;k<=1;k+=2){
                Pipe(V(k*.637,0,0),V(k*.637,0,1.811),.062,Iron,6);
                Pipe(V(k*.571,-.053,.088),V(k*.571,-.053,1.766),.031,Copper,6);
            }
            Pipe(-.697*Ex,.697*Ex,.109,Titanium);
        }

        // Edge-bound insulation has very little thickness. Gently bowed
        // segments are enough to pick up light between the tensioned snaps.
        void Quilt(D3 center,D3 u,D3 v,double stand,uint fabric,uint edge)
        {
            var n=Unit(Cross(u,v));
            var s=Unit(u);var t=Unit(v);
            double w=Magnitude(u),h=Magnitude(v);
            double inner=.022;
            D3 P(double a,double b){
                double lift=(1-a*a)*(1-b*b)*stand;
                return center+lift*n+a*(w-inner)*s+b*(h-inner)*t;
            }
            var a=P(-1,-1);var b=P(1,-1);var c=P(1,1);var d=P(-1,1);
            Sheet(center-u-v,center+u-v,b,a,edge);
            Sheet(center+u-v,center+u+v,c,b,edge);
            Sheet(center+u+v,center-u+v,d,c,edge);
            Sheet(center-u+v,center-u-v,a,d,edge);
            for(int i=0;i<=4;i++)for(int j=0;j<=4;j++){
                double x=i*.5-1, y=j*.5-1;
                var tangent=s+(stand*(-2*x)*(1-y*y)/(w-inner))*n;
                var up=t+(stand*(-2*y)*(1-x*x)/(h-inner))*n;
                int k=Add(P(x,y),Unit(Cross(tangent,up)),fabric,(x+1)*w,(y+1)*h);
                if(i>0&&j>0)Quad(k-6,k-1,k,k-5);
            }
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                Disc(center+(w-.012)*j*s+(h-.011)*k*t+.003*n,n,.0085,Silver,6);
        }

        void ReturnModule()
        {
            // The inspection rails can be identified at human scale. Their
            // offset steps over the individual windows, lamps and hatches.
            for(int k=0;k<14;k++){
                double a=(k+.5)*Tau/14;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=2.354*d+2.938*Ey;
                if(k%3==0){
                    Inspection(p,e,Ey,.318,.417,NightSkin,k==3||k==9);
                }else{
                    var q=p+.018*d;
                    Cover(q-.042*d,.314*e,.447*Ey,.073,.057,Steel,Charcoal);
                    Quilt(q+.016*d,.299*e,.424*Ey,.024,k%2!=0?CarbonCloth:0x102D3034,Steel);
                }
                if(k%2==0){
                    var c=p+.135*d-.508*Ey;
                    Pipe(c-.336*e,c+.336*e,.026,GoldHub,7);
                    for(int j=-1;j<=1;j+=2){
                        var y=c+.309*j*e;
                        Pipe(y-.163*d,y,.021,Iron,6);
                        Stud(y,d,.024,Steel);
                    }
                }
            }
            Band(3.812,2.491,.116,Fastened,68);
            Band(4.286,2.724,.116,0x1B565858,68);
            Band(5.184,2.672,.116,0x1B464A4C,68);
            Band(5.077,2.684,.052,Signal,84);
            Band(5.024,2.691,.008,Nickel,84);
            // Back-shell boundaries follow the taper. Broad straps are
            // separate parts only at serviceable joints.
            for(int i=0;i<36;i++){
                var d=RadiusAt(Tau*i/36);
                var x=Tangent(Tau*i/36);
                var b=2.707*d+4.977*Ey;
                SheetAt(b,.006*x,.244*Ey+.03*d,Steel);
                if(i%3!=0)continue;
                var g=2.71*d+4.363*Ey;
                Rect(g,.113*x,.067*Ey,.052*d,Iron);
                Stud(g+.051*d,d,.038,Titanium);
                var n=Unit(d+.421*Ey);var y=Cross(n,x);
                var q=1.493*d+7.934*Ey;
                Cover(q-.051*n,.179*x,.126*y,.055,.135,Basalt,Iron);
                for(int sign=-1;sign<=1;sign+=2)
                    Stud(q+.078*n+.094*sign*x,n,.022,DarkMetal);
            }
            // Flexible hatch umbilical, hinge castings, two latch bars and
            // recessed sight glass. The original viewport remains unobstructed.
            for(int k=-1;k<=1;k+=2){
                var d=k*Ex;
                var x=Cross(Ey,d);
                var y=Unit(Ey-.421*d);
                var n=Unit(d+.421*Ey);
                var p=2.27*d+6.243*Ey;
                for(int m=-1;m<=1;m+=2){
                    var a=p+.658*x+.208*m*y;
                    var b=a+.194*x+.031*n;
                    Cover(a-.043*n,.127*x,.071*y,.026,.198,Steel,Iron);
                    Pipe(a+.151*n-.089*y,a+.151*n+.089*y,.042,Charcoal,12,true);
                    Cover(b-.148*n,.121*x,.069*y,.028,.201,Basalt,Steel);
                    Beam(a+.146*n,b+.038*n,.068,.036,y,Silver);
                    var bar=p-.812*x+.256*m*y;
                    Pipe(bar-.139*n,bar+.094*n,.034,Titanium,8);
                    Pipe(bar-.121*n,bar-.043*n,.059,Iron,10,true);
                    var j=p-.451*x+.245*m*y+.161*n;
                    Rect(j,.031*x,.06*y,.033*n,Steel);
                    Stud(j+.036*n,n,.019,Iron);
                }
                var handle=p-.812*x+.093*n;
                Pipe(handle-.272*y,handle+.272*y,.022,GoldHub,8,true);
                Loom(p+.729*x+.127*n+.031*y,p+.94*x-.147*n-.257*y,.146*n-.087*y,.027,Charcoal);
                for(int i=0;i<12;i++){
                    var a=Tau*(i+.5)/12;
                    var v=Math.Cos(a)*x+Math.Sin(a)*y;
                    Stud(p+.121*n+.676*v,n,.022,Iron);
                }
            }
            // Capture crown. Tapered guide petals replace the block ends,
            // with radial drive links and a protected central pressure seal.
            for(int i=0;i<12;i++){
                double a=Tau*i/12;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=1.059*d+8.676*Ey;
                Pipe(p-.152*Ey,p+.232*Ey,.046,Steel,9,true);
                Pipe(p-.064*Ey,p+.071*Ey,.074,Charcoal,9,true);
                Stud(.981*d+9.158*Ey,Ey,.033,DarkMetal);
                if(i%4!=0)continue;
                var q=.948*d+9.126*Ey;
                for(int j=-1;j<=1;j+=2){
                    var h=q+.133*j*e-.054*Ey;
                    var b=h+.381*Ey-.048*j*e;
                    Beam(h,b,.067,.091,e,Titanium);
                    Pipe(h-.021*e,h+.021*e,.064,Steel,7,true);
                }
                Sheet(q-.174*e+.079*d,q+.174*e+.079*d,q+.093*e+.036*d+.373*Ey,q-.093*e+.036*d+.373*Ey,Iron);
            }
            Ring(9.099*Ey,Ey,.531,.019,Iron,36,5);
            Disc(9.11*Ey,Ey,.49,0x05989993,36);
            Cover(9.111*Ey,.237*Ex,-.109*Ez,.042,.041,DarkMetal,Steel);
            Pipe(V(-.139,9.178,0),V(.139,9.178,0),.028,Silver,8,true);
        }

        void ServiceRacks()
        {
            // Thermal and data services spiral around the aft pressure deck.
            // The protrusions stop before the eight shared capture shoes.
            Band(-6.503,2.15,.116,0x1B928777,56);
            Band(-5.839,2.238,.116,Fastened,56);
            Band(-3.246,2.284,.116,0x1B65635A,64);
            Ring(-7.226*Ey,Ey,1.794,.036,Iron,52,5);
            for(int k=0;k<8;k++){
                double a=Tau*(k+.5)/8;
                var d=RadiusAt(a);var e=Tangent(a);
                var p=2.114*d-6.319*Ey;
                Cover(p,.322*e,.171*Ey,.073,.073,Steel,Iron);
                var c=p+.078*d;
                Quilt(c,.296*e,.139*Ey,.026,k%3==0?CarbonCloth:0x04B59A68,Iron);
                var q=2.216*d-4.572*Ey;
                for(int j=-1;j<=1;j+=2){
                    var start=q+.273*j*e-.764*Ey-.209*d;
                    var end=start+1.529*Ey;
                    Pipe(start-.179*Ey,end+.179*Ey,.022,DarkMetal,6);
                    var b=start+.496*Ey;
                    var t=end-.496*Ey;
                    Rect(b,.047*d,.029*Ey,.053*e,Titanium);
                    Rect(t,.047*d,.029*Ey,.053*e,Titanium);
                    if(j<0)continue;
                    var point=2.101*d-.512*e-4.566*Ey;
                    var box=point-.382*Ey;
                    Cover(box-.053*d,.145*e,.267*Ey,.047,.089,DarkMetal,Steel);
                    Cover(box+.034*d,.121*e,.21*Ey,.034,.033,Foil,Iron);
                    for(int r=-1;r<=1;r+=2){
                        var plug=box+.063*d+.116*r*Ey;
                        Pipe(plug,plug+.057*d,.038,Silver,8,true);
                        Loom(plug+.047*d,point+(.787-.119*r)*Ey+.073*r*e,
                            .156*d-.118*r*e,.017,r<0?Iron:Brass);
                    }
                    var line=point+.094*e;
                    // Lift the harness over the thermal standoff. A lined
                    // clamp ties the bend to the transverse service beam.
                    var jack=c-.279*e;
                    var run=line-.489*Ey-jack;
                    var bow=.292*d+.137*e;
                    Loom(jack,jack+run,bow,.029,Charcoal,16);
                    const double seat=5.0/16;
                    var cable=jack+seat*run+(4*seat*(1-seat))*bow;
                    var tangent=Unit(run+4*(1-2*seat)*bow);
                    var foot=cable-.115*d;
                    Pipe(foot-.044*d,cable-.026*d,.018,Steel,12,true);
                    Ring(cable,tangent,.031,.006,Nickel,18,6);
                    for(int s=-1;s<=1;s+=2)
                        Ring(cable+.013*s*tangent,tangent,.03,.003,Iron,16,5);
                    Loom(line+.719*Ey,line+1.297*Ey,.103*d+.111*e,.024,Brass);
                }
                var btm=2.106*d-5.711*Ey;
                for(int m=-1;m<=1;m+=2){
                    var h=btm+m*.374*e;
                    Cover(h-.073*d,.089*e,.134*Ey,.027,.113,Steel,Iron);
                    Stud(h+.041*d,d,.038,DarkMetal);
                }
                var valve=2.065*d-3.544*Ey;
                Pipe(valve-.182*e,valve+.211*e,.068,Iron,10,true);
                Pipe(valve-.029*d,valve+.116*d,.056,Steel,10,true);
                Stud(valve+.107*d,d,.061,k%3==2?Copper:Titanium);
                var u=2.548*RadiusAt(a+Tau/16)-2.284*Ey;
                var v=2.548*RadiusAt(a+Tau/16)-1.964*Ey;
                if(k%2!=1)continue;
                // An outboard telemetry conduit travels up each panel corner.
                var normal=RadiusAt(a+Tau/16);
                var along=Tangent(a+Tau/16);
                for(int h=-1;h<=1;h+=2){
                    var edge=.104*h*along;
                    Loom(u+edge-.074*normal,v+edge-.074*normal,.054*normal,.013,Black,4);
                }
            }
            // Recessed avionics, jumper sockets and camera alignment targets.
            foreach(int i in new[]{0,1,4,5,6,7,10,11}){
                double a=Tau*(i+.5)/12;
                var n=RadiusAt(a);var u=Tangent(a);
                var b=2.432*n+.691*Ey;
                Cover(b-.147*n,.302*u,.308*Ey,.079,.161,Iron,Steel);
                Cover(b+.016*n,.259*u,.266*Ey,.057,.036,i%3==2?CarbonCloth:Basalt,Iron);
                for(int j=-1;j<=1;j+=2){
                    var c=b+.074*n+.132*j*u;
                    Pipe(c-.047*n,c+.029*n,.063,DarkMetal,10,true);
                    Disc(c+.032*n,n,.048,ControlGlass,10);
                    Stud(b+.052*n+j*.189*Ey+.195*u,n,.018,Iron);
                }
                var q=2.439*n-1.964*Ey;
                Cover(q-.136*n,.268*u,.173*Ey,.047,.152,Iron,Steel);
                SheetAt(q+.019*n,.205*u,.099*Ey,Louver);
                for(int k=-2;k<=2;k++)
                    SheetAt(q+.032*n+.041*k*Ey,.204*u,.008*Ey+.017*n,Silver);
            }
        }

        void CellHardware()
        {
            // All conductors and covers are contained in the analytically
            // checked panel envelope, including in the stowed sandwich.
            for(int side=-1;side<=1;side+=2){
                double y=1.137*side;
                var p=V(.151,y,-.046);
                var q=V(3.657,y,-.046);
                Pipe(p,q,.013,DarkMetal,6);
                for(int k=0;k<4;k++){
                    var c=V(.47+k*.949,y,-.046);
                    Box(c,.082,.051,.031,Titanium);
                    Stud(c-.016*Ez,-1*Ez,.013,Iron);
                }
                var end=V(3.438,.964*side,.042);
                Cover(end,.162*Ex,.083*Ey,.019,.013,Steel,Iron);
                SheetAt(end+.016*Ez,.126*Ex,.046*Ey,DarkMetal);
                for(int j=-1;j<=1;j+=2){
                    var a=V(.186,.171*side,-.061);
                    var b=V(.671,.411*side,-.055);
                    Loom(a+.017*j*Ey,b+.017*j*Ey,-.009*Ez+.074*side*Ey,.008,j<0?Iron:Brass,5);
                }
                var root=V(.693,.414*side,-.045);
                Rect(root,.074*Ex,.061*Ey,.023*Ez,Steel);
                Pipe(root-.025*Ez,root-.031*Ez,.035,Charcoal,8,true);
            }
            for(int k=0;k<8;k++){
                var c=V(.222+.473*k,0,.043);
                SheetAt(c+.002*Ez,.007*Ex,1.104*Ey,0x0254524A);
                for(int side=-1;side<=1;side+=2){
                    var q=c+1.112*side*Ey;
                    SheetAt(q+.004*Ez,.064*Ex,.021*Ey,Nickel);
                }
            }
        }
        void ArrayFoot()
        {
            var joint=.286*Ex;
            for(int sign=-1;sign<=1;sign+=2){
                var q=joint+.093*Ey+.137*sign*Ez;
                var p=V(.011,.059,sign*.332);
                Loom(p,q,.047*Ey+.069*sign*Ez,.012,Black);
                Pipe(p,p+.087*Ex,.041,Nickel,7,true);
                var flange=.106*Ex+.317*sign*Ez;
                Beam(p+.087*Ex,flange,.052,.045,Ez,Steel);
            }
            Ring(.368*Ex,Ex,.173,.018,Charcoal,18,5);
            for(int j=0;j<6;j++){
                var u=Math.Cos(j*Tau/6)*Ey+Math.Sin(j*Tau/6)*Ez;
                Stud(.405*Ex+.147*u,Ex,.021,Iron);
            }
        }

        void FeedSupports()
        {
            // A honeycomb reflector has support ribs and a rim, leaving the
            // working face unobstructed. The lead spirals around the spindle.
            var root=.805*Ez;
            var center=.798*Ez;
            Ring(center+.102*Ez,Ez,.529,.017,Iron,32,4);
            Ring(center+.232*Ez,Ez,.776,.018,Silver,36,5);
            for(int k=0;k<12;k++){
                double a=k*Tau/12;
                var v=Math.Cos(a)*Ex+Math.Sin(a)*Ey;
                var e=Cross(Ez,v);
                var p=center-.022*Ez+.11*v;
                for(int j=1;j<=4;j++){
                    double t=.15+j*.2125;
                    var q=center+.844*t*v+(.291*t*t-.012)*Ez;
                    Beam(p,q,.022,.027,e,k%3==0?Iron:Titanium);
                    p=q;
                }
                if(k%4!=0)continue;
                Pipe(.227*Ez,.686*Ez+.191*v,.022,Steel,7);
                Pipe(.686*Ez+.191*v,root+.317*v,.019,Iron,7);
                Pipe(p-.047*v,p+.012*v,.033,Titanium,8,true);
            }
            Pipe(.126*Ez,.302*Ez,.085,DarkMetal,16,true);
            Pipe(.571*Ez,.727*Ez,.084,Titanium,16,true);
            for(int j=0;j<3;j++){
                var h=.204+j*.156;
                var a=j*1.51;
                var p=.117*(Math.Cos(a)*Ex+Math.Sin(a)*Ey);
                var q=.117*(Math.Cos(a+1.51)*Ex+Math.Sin(a+1.51)*Ey);
                Loom(h*Ez+p,(h+.156)*Ez+q,.19*(p+q),.013,Brass,6);
            }
            Pipe(1.633*Ez,1.675*Ez,.09,Iron,12,true);
            Disc(1.688*Ez,Ez,.065,Glass,14);
        }

        void ThermalLines()
        {
            for(int j=-1;j<=1;j+=2){
                double x=.529*j;
                var u=V(x,-.056,.076);
                var v=V(x,-.056,1.696);
                Pipe(u,v,.018,Steel,7);
                for(int i=0;i<4;i++){
                    var p=u+(.116+i*.411)*Ez;
                    Box(p,.134,.043,.071,Iron);
                    Stud(p-.022*Ey,-1*Ey,.014,Silver);
                }
                var p0=V(.376*j,-.059,.073);
                Loom(p0,u+.116*Ez,-.028*Ey,.014,DarkMetal);
                Pipe(p0,p0+.124*Ez,.033,Steel,8,true);
                Pipe(v,v+.073*Ez,.038,Titanium,9,true);
            }
            for(int k=0;k<3;k++){
                var p=V(0,-.033,.352+.52*k);
                Quilt(p,.408*Ex,.216*Ez,.031,CarbonCloth,Steel);
                var t=p+.081*Ey;
                Beam(t-.482*Ex,t+.482*Ex,.039,.03,Ez,Titanium);
            }
        }

        void TailPlates()
        {
            // Six independent pairs of insulated igniter returns. Both
            // ends terminate in the frame. The small loop between crimp
            // barrels takes thermal expansion without loading the elbows.
            const double h=-7.222;
            var aft=-1*Ey;
            Flange(h*Ey,aft,1.761,1.039,0x1A716556,104);
            Ring((h-.037)*Ey,Ey,1.142,.036,DarkMetal,102,7);
            Ring((h-.049)*Ey,Ey,.981,.021,Titanium,106,6);
            // A lipped retainer carries the inner fire curtain.
            Tube(h*Ey,(h-.029)*Ey,1.732,1.747,Annealed,96);
            Flange((h-.029)*Ey,aft,1.747,1.688,0x1A8B817B,96);
            for(int k=0;k<6;k++){
                double a=Tau*(k+.5)/6;
                var d=RadiusAt(a);var x=Tangent(a);
                var p=1.438*d+h*Ey;
                Cover(p,.294*x,.207*d,.075,.043,Steel,Iron);
                Cover(p+.042*aft,.276*x,.19*d,.061,.007,Charcoal,CarbonCloth);
                Cover(p+.049*aft,.257*x,.171*d,.054,.022,k%2==0?Composite:0x1A77736Fu,DarkMetal);
                var lid=p+.0711*aft;
                // Retaining screws sit inside the chamfered seal.
                for(int sign=-1;sign<=1;sign+=2){
                    var side=sign*x;
                    CapScrew(lid+.213*side+.115*d,aft,.014,Steel,sign>0);
                    CapScrew(lid+.230*side-.052*d,aft,.012,Nickel);
                    CapScrew(lid+.155*side+.032*d,aft,.023,0x028C857B,sign<0);
                    var socket=lid+.159*side-.108*d;
                    var boot=1.116*d+.194*side+h*Ey;
                    Pipe(boot-.003*aft,boot+.076*aft,.057,Iron,18,true);
                    Pipe(boot+.068*aft,boot+.078*aft,.053,Steel,17,true);
                    Ferrule(socket,aft,.024,0x1A917B65);
                    Ferrule(boot+.078*aft,aft,.023,Nickel);
                    var ss=socket+.037*aft;
                    var ee=boot+.113*aft;
                    Pipe(ss-.003*aft,ss+.041*aft,.023,DarkMetal,14);
                    Pipe(ee-.003*aft,ee+.034*aft,.022,0x02252829,16);
                    // A bend at each end leads back into the two straight
                    // compression sleeves. Each bend has its own tangent.
                    uint lead=sign<0?0x023B3937u:0x1A9B663Bu;
                    Duct(.0145,lead,14,ss+.032*aft,ss+.109*aft,
                        .5*(ss+ee)+.151*aft+.044*side,ee+.096*aft,ee+.026*aft);
                    for(int i=0;i<3;i++){
                        Ring(ss+(.008+.011*i)*aft,aft,.0228,.0023,i==0?Steel:Charcoal,16,4);
                        Ring(ee+(.005+.011*i)*aft,aft,.022,.0024,i==0?Nickel:Charcoal,16,4);
                    }
                    // A strap bridges each free edge to the heat shield.
                    var cover=1.715*d+.274*side+(h-.034)*Ey;
                    Rect(cover,.027*side,.036*d,.009*aft,Steel);
                    CapScrew(cover+.009*aft,aft,.014,0x02777D7B);
                    for(int l=0;l<4;l++){
                        var seat=1.586*RadiusAt(a+sign*(.239+l*.032))+(h-.001)*Ey;
                        CapScrew(seat,aft,.009,Annealed);
                    }
                }
                var central=lid;
                Pipe(central,central+.008*aft,.098,Charcoal,28,true);
                Flange(central+.009*aft,aft,.092,.072,Steel,32);
                Pipe(central+.008*aft,central+.041*aft,.075,0x02434B4D,24,true);
                Pipe(central+.039*aft,central+.052*aft,.067,Steel,12,true);
                Ring(central+.046*aft,aft,.066,.0047,0x1A8A6447,18,5);
                CapScrew(central+.052*aft,aft,.036,0x028A9091,true);

                // Small thruster, recessed liner, thermal stop rings, and
                // an instrument running from the mount to a welded saddle.
                var j=RadiusAt(a+Tau/12);var t=Tangent(a+Tau/12);
                var nozzle=1.634*j-7.86*Ey;
                var baseP=nozzle+.427*Ey;
                Pipe(baseP,baseP+.063*Ey,.125,0x1A785D4D,32,true);
                Tube(nozzle+.013*Ey,nozzle+.198*Ey,.244,.174,0x1A51443D,48,false,0,Tau,true);
                Tube(nozzle+.198*Ey,nozzle+.302*Ey,.174,.128,0x1A4F433D,48,false,0,Tau,true);
                for(int r=0;r<4;r++){
                    double z=.011+.012*r;
                    Ring(nozzle+z*Ey,Ey,.246-.38*z,.0036,0x1A7C695A,46,5);
                }
                Ring(nozzle+.321*Ey,Ey,.152,.009,Annealed,36,6);
                Ring(nozzle+.403*Ey,Ey,.126,.012,Annealed,36,6);
                var pickup=nozzle+.324*Ey+.147*t;
                Pipe(pickup-.025*t,pickup+.059*t,.024,Steel,14,true);
                Pipe(pickup+.039*t,pickup+.055*t,.029,0x027D7261,6,true);
                var box=1.548*j+.342*t+h*Ey;
                Cover(box,.072*t,.089*j,.026,.049,0x02817C78,0x1A695F5C);
                Ferrule(box+.049*aft,aft,.023,Steel);
                Duct(.013,0x1A968477,10,box+.077*aft,box+.172*aft,
                    pickup+.128*t-.055*j,pickup+.042*t);
                for(int b=-1;b<=1;b+=2)CapScrew(box+.049*aft+.061*b*j,aft,.01,Steel);
            }
        }

        void WingLights()
        {
            // Paired inspection optics sit behind the roll bearing. The
            // light transforms in the ship rig use the front faces below.
            for(int m=-1;m<=1;m+=2){
                var face=V(-.17,.285*m,0);
                var aim=V(4.85,0,0);
                var axis=Unit(aim-face);var x=Ez;var y=Cross(axis,x);
                var seat=face-.057*axis;
                Rect(seat,.078*x,.049*y,.052*axis,Iron);
                Rect(face-.009*axis,.069*x,.039*y,.01*axis,Titanium);
                SheetAt(face+.003*axis,.059*x,.031*y,Flood);
                for(int k=-1;k<=1;k+=2){
                    var p=seat+.062*k*x;
                    var q=V(-.176,.097*m,.133*k);
                    Beam(p,q,.029,.036,Ez,Steel);
                    Stud(p-.052*axis,-1*axis,.014,Silver);
                }
                Loom(seat-.047*axis,V(-.167,.111*m,.094),-.046*Ex-.031*Ez,.011,Black,6);
            }
        }
    }
}
