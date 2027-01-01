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
        const double LevelPitch=10.73,Level0=4.21;
        void TowerFrame()
        {
            ServiceGalleries();
            var o=V(GantryX,0,GantryZ);
            Box(o+.76*Ey,19.8,1.49,21.35,Concrete);
            Box(o+1.66*Ey,17.78,.701,18.493,Clinker);
            Box(o+2.809*Ey,15.812,1.779,16.169,Iron);
            Box(o+3.849*Ey,16.346,.394,16.241,Orange);
            // The load frame flanks a fire-protected lift and pipe core.
            Box(o+1.68*Ex+1.41*Ez+71.213*Ey,5.683,135.11,5.771,SteelBlue);
            Box(o+1.68*Ex-1.532*Ez+71.213*Ey,4.33,135.11,.209,Louver);
            Box(o-1.294*Ex+1.21*Ez+71.213*Ey,.21,135.11,3.632,DarkMetal);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var baseP=o+6.15*x*Ex+6.46*z*Ez;
                Box(baseP+71.224*Ey,1.156,134.954,1.155,Steel);
                Box(baseP+.622*z*Ez+71.224*Ey,1.312,134.954,.152,Iron);
                Box(baseP+.592*x*Ex+71.224*Ey,.145,134.954,1.27,Slate);
                Box(baseP+5.734*Ey,1.618,3.672,1.618,Iron);
                for(int i=0;i<13;i++){
                    var p=baseP+(Level0+i*LevelPitch)*Ey;
                    Box(p,1.525,.719,1.54,i%4==0?Orange:Iron);
                    Box(p+.49*Ey,1.294,.216,1.296,Silver);
                    if(i==12)continue;
                    var a=p+.252*Ey;var b=p+(LevelPitch-.282)*Ey;
                    var mid=.5*(a+b);
                    Beam(a,mid-6.15*x*Ex,.472,.389,Ez,i%3==2?Chalk:Fog);
                    Beam(mid-6.15*x*Ex,b,.472,.389,Ez,i%3==2?Chalk:Fog);
                    Beam(a,mid-6.46*z*Ez,.471,.39,Ex,Steel);
                    Beam(mid-6.46*z*Ez,b,.471,.39,Ex,Steel);
                    if(x==1)Rect(mid-6.15*x*Ex,.596*Ex,.421*Ey,.294*Ez,Iron);
                    if(z==1)Rect(mid-6.46*z*Ez,.288*Ex,.43*Ey,.602*Ez,Iron);
                }
            }
            for(int i=0;i<=12;i++){
                var c=o+(Level0+i*LevelPitch)*Ey;
                for(int m=-1;m<=1;m+=2){
                    Box(c+5.613*m*Ex,2.887,.465,14.599,Marine);
                    Box(c+5.613*m*Ex+.245*Ey,2.886,.108,14.599,Grating);
                    Box(c+5.813*m*Ez,8.361,.459,2.983,Iron);
                    Box(c+5.813*m*Ez+.243*Ey,8.363,.108,2.983,Grating);
                    Box(c+6.434*m*Ez,11.97,.632,.581,Steel);
                    Box(c+6.171*m*Ex,.58,.629,12.857,Steel);
                }
                Box(c+.836*Ey+1.71*Ex-1.677*Ez,2.536,2.388,.261,i%3==2?Orange:YellowDoor);
                Box(c+1.689*Ey+1.71*Ex-1.817*Ez,2.241,.464,.112,Glass);
                Box(c+.193*Ey+1.71*Ex-2.617*Ez,2.96,.226,2.441,Steel);
                Box(c-2.501*Ex-1.01*Ez+.182*Ey,4.079,.266,3.078,Steel);
            }
            // Equipment house, travelling crane, sheaves and lightning finial.
            Box(o+136.122*Ey,13.286,6.347,13.393,Siding);
            Box(o+137.981*Ey,13.483,1.786,13.68,Red);
            Box(o+139.624*Ey,15.58,.887,15.891,Iron);
            Box(o+140.227*Ey,15.471,.369,15.793,Steel);
            Box(o-2.844*Ex+142.024*Ey-.838*Ez,6.157,3.475,7.074,Wall);
            Box(o-2.844*Ex+142.584*Ey-.838*Ez,6.265,1.14,7.143,WindowRow);
            Box(o-2.844*Ex+143.924*Ey-.838*Ez,6.847,.372,7.584,SteelBlue);
            var pin=o+3.131*Ex+3.727*Ez+141.48*Ey;
            Pipe(pin-1.17*Ey,pin+1.1*Ey,1.887,Steel,14,true);
            var head=pin+2.369*Ey;
            var rear=head-5.366*Ez;
            var tip=head+15.863*Ez;
            Truss(rear,tip,Ex,1.946,1.74,.173,9,Ochre,Orange);
            Box(rear,2.283,2.282,2.094,Iron);
            Box(tip,2.07,.518,1.488,Slate);
            Pipe(head-1.487*Ey,head+3.612*Ey,.312,Iron,9);
            Pipe(tip,head+3.571*Ey,.067,Iron,5);
            Pipe(rear,head+3.571*Ey,.067,Iron,5);
            Pipe(tip-.299*Ex,tip-.299*Ex-4.361*Ey,.037,Iron,5);
            Pipe(tip+.299*Ex,tip+.299*Ex-4.361*Ey,.037,Iron,5);
            Box(tip-4.441*Ey,1.033,.566,.73,Orange);
            Ring(tip-4.99*Ey,Ez,.352,.098,Steel,13,5);
            var mast=o-6.599*Ex+6.024*Ez;
            Can(mast.X,140,mast.Z,147.28,.228,Iron,10);
            Can(mast.X,147.22,mast.Z,150,.086,Red,8);
            Can(mast.X,149.72,mast.Z,150.23,.162,Beacon,8);
            // Vertical guides for the two external catch carriages.
            for(int i=-1;i<=1;i+=2){
                var q=o-7.321*Ex+5.791*i*Ez;
                Box(q+72.598*Ey,.416,126.944,.59,Iron);
                Box(q+72.598*Ey-.232*Ex,.156,126.944,.872,Silver);
                for(int k=0;k<11;k++)Box(q+.281*Ex+(14.95+k*LevelPitch)*Ey,.96,.48,.789,Steel);
            }
        }
        const uint YellowDoor=0x00B7924F;
        void TowerDetail()
        {
            TowerRuns();
            var o=V(GantryX,0,GantryZ);
            for(int i=0;i<=12;i++){
                var c=o+(Level0+i*LevelPitch+.335)*Ey;
                for(int m=-1;m<=1;m+=2){
                    uint paint=i%3==1?Ochre:PipeGrey;
                    var row=c+m*7.229*Ez;
                    var side=c+m*6.983*Ex;
                    Rail(row-5.791*Ex,row+5.791*Ex,1.089,1.679,paint);
                    Rail(side-5.947*Ez,side+5.947*Ez,1.089,1.669,paint);
                    Beam(row-5.942*Ex,row+5.942*Ex,.101,.115,DarkMetal);
                    if(i%2==0){
                        var light=side+m*1.247*Ez+1.285*Ey;
                        Pipe(light-1.37*Ey,light,.049,Iron,7);
                        Box(light,.364,.282,.655,Slate);
                        Box(light+m*.144*Ex,.154,.211,.574,Flood);
                    }
                }
                if(i==12)break;
                // Zigzag external evacuation stair, hand rails and platforms.
                var from=c-4.69*Ex+7.923*Ez;
                var to=c+4.69*Ex+7.923*Ez+LevelPitch*.5*Ey;
                var back=to+1.532*Ez;
                var end=from+1.532*Ez+LevelPitch*Ey;
                Box(from-.498*Ex+.126*Ez-.099*Ey,1.935,.225,4.774,Steel);
                Box(to+.612*Ex+.645*Ez-.127*Ey,1.835,.227,3.248,Steel);
                foreach(var pair in new[]{(from,to),(back,end)}){
                    var a=pair.Item1;var b=pair.Item2;
                    for(int m=-1;m<=1;m+=2){
                        Beam(a+.648*m*Ez,b+.648*m*Ez,.123,.177,Ez,Iron);
                        Rail(a+.646*m*Ez,b+.646*m*Ez,1.025,2.27,Ochre,.027);
                    }
                    for(int j=0;j<23;j++){
                        var v=Lerp(a,b,(j+.49)/23.0);
                        SheetAt(v,.218*Ex,.641*Ez,Clinker);
                        Beam(v-.154*Ex-.082*Ey-.641*Ez,v-.154*Ex-.082*Ey+.641*Ez,.044,.181,Ex,Slate);
                    }
                }
            }
            // High-pressure and conditioned lines sit outside the lift core.
            for(int j=0;j<11;j++){
                var lo=o+(-4.97+.975*j)*Ex-7.721*Ez;
                var height=44+(j%4)*24.502;
                var up=lo+height*Ey;
                double rad=j%3==0?.242:j%2==1?.153:.098;
                uint col=j%3==1?Silver:j%5==0?GasBlue:Steel;
                Duct(rad,col,8,lo-7.052*Ez+.191*Ey,lo-7.052*Ez+2.647*Ey,lo+2.647*Ey,
                    up,up+3.127*Ez,up+3.127*Ez-2.492*Ey);
                for(int k=0;k<height/6.1-1;k++){
                    var p=lo+(4.614+k*6.1)*Ey;
                    Pipe(p,p+.177*Ey,rad+.037,k%6==2?Ochre:Iron,8);
                }
            }
            for(int k=0;k<10;k++){
                var support=o-7.832*Ez+(Level0+k*LevelPitch)*Ey;
                Box(support,.06+10.69,.295,.462,Iron);
                Box(support-.208*Ez,10.669,.111,.135,Steel);
            }
            // The bridge landing is level with deck 11. Rigid outriggers
            // carry the swing-arm bearings outside the tower diagonals.
            void Support(double x,double y,double z,double radius){
                var p=V(x,y,z);
                var q=V(16.623,y,z);
                for(int k=-1;k<=1;k+=2){
                    var e=.588*k*Ez;
                    Beam(p+e,q+e,.278,.331,Ez,Iron);
                    Beam(p+e,q+e-2.229*Ey,.173,.208,Ez,Steel);
                }
                Box(.5*(p+q),16.623-x,.19,1.413,Slate);
                Pipe(p-.224*Ey,p+.268*Ey,radius,DarkMetal,16,true);
                Pipe(p-.019*Ey,p+.148*Ey,radius+.087,Steel,16,true);
            }
            Support(13.247,121.106,0,.863);
            foreach(double h in FeedLevels){
                Support(13.854,h-1.505,.18,.598);
                var centre=V(16.427,h-1.643,.18);
                for(int k=-1;k<=1;k+=2){
                    var start=centre+k*.329*Ez;
                    Duct(.114,k==1?Silver:GasBlue,8,start-2.583*Ex,start+.881*Ex,start+.881*Ex-4.45*Ez);
                }
            }
            for(int k=-1;k<=1;k+=2){
                var track=V(14.96,0,k*7.186);
                Box(track+66.5*Ey,.417,28.6,.49,Steel);
                Box(track-.218*Ex+66.5*Ey,.107,28.6,.884,Iron);
                for(int j=0;j<5;j++){
                    var anchor=track+(54.13+6.27*j)*Ey;
                    var fixedPoint=V(16.25,anchor.Y,3.4+k*6.46);
                    Beam(anchor,fixedPoint,.364,.244,Ey,Slate);
                    Beam(anchor,fixedPoint-2.623*Ey,.196,.207,Steel);
                }
            }
            // Rollers and cabs for the service elevator.
            var elevator=o+7.562*Ex-.632*Ez;
            for(int m=-1;m<=1;m+=2){
                Box(elevator+1.513*m*Ez+71.417*Ey,.433,134.882,.297,Iron);
                Box(elevator+.166*Ex+1.513*m*Ez+71.417*Ey,.166,134.882,.258,Silver);
                Pipe(elevator+1.058*m*Ez+3.994*Ey,elevator+1.058*m*Ez+138.96*Ey,.049,Iron,6);
            }
            Box(elevator+1.124*Ex+100.115*Ey,2.771,4.162,3.294,Orange);
            Box(elevator+1.164*Ex+100.472*Ey,2.814,1.179,3.365,Glass);
            Box(elevator+1.164*Ex+102.281*Ey,3.16,.316,3.699,Iron);
        }
        // All four mechanisms use a local pivot. Their transforms are
        // driven by the same flight clock as the engine state and cameras.
        void AccessBridge()
        {
            Can(0,-1.067,0,3.713,.725,Iron,16);
            Can(0,-.634,0,.013,.917,Silver,16);
            Can(0,2.587,0,3.266,.88,Silver,16);
            Truss(-.484*Ex-.372*Ey,-7.686*Ex-.372*Ey,Ez,2.663,.564,.146,6,Iron,Steel);
            Box(-3.865,.027,0,7.786,.142,2.737,Grating);
            Box(-3.817,2.744,0,7.821,.281,2.802,Steel);
            Box(-3.817,2.945,0,7.869,.108,2.859,Chalk);
            for(int m=-1;m<=1;m+=2){
                var a=1.339*m*Ez;
                Box(-3.796*Ex+.644*Ey+a,7.733,1.066,.139,Siding);
                Box(-3.796*Ex+1.779*Ey+a,7.733,1.193,.086,ControlGlass);
                Box(-3.796*Ex+2.466*Ey+a,7.808,.359,.125,Marine);
                Box(-3.796*Ex+.403*Ey+1.04*a,7.801,.193,.093,Orange);
                for(int j=0;j<=5;j++){
                    var c=a-(.313+1.392*j)*Ex;
                    Box(c+1.45*Ey,.153,2.883,.213,Steel);
                    if(j%2==0)Box(c+.06745*a+2.484*Ey,.173,.147,.097,Lamp);
                }
                Pipe(.474*a+2.945*Ey,.474*a+2.945*Ey-7.449*Ex,.089,Silver,7);
                Pipe(a-2.23*Ex-.37*Ey,a-7.046*Ex-.37*Ey,.199,Nickel,8);
            }
            for(int j=0;j<7;j++)
                Box(-7.584-.121*j,1.317,0,.095,2.795-((j&1)*.138),2.412-((j&1)*.13),j%2==0?Iron:Black);
            Box(-8.435,1.318,0,.214,2.733,2.341,Chalk);
            Box(-8.527,1.338,0,.046,2.373,1.857,Iron);
            AccessDoor();
        }
        void SupplyArm()
        {
            FlexibleService();
            Can(0,-1.237,0,1.391,.512,Iron,14);
            Can(0,.744,0,1.125,.603,Steel,14);
            Can(0,-1.151,0,-.788,.612,Orange,14);
            Truss(-.256*Ex,-7.777*Ex,Ez,1.122,.943,.138,6,Steel,Slate,false);
            for(int m=-1;m<=1;m+=2){
                var p=.329*m*Ez;
                Duct(.139,m==1?Silver:GasBlue,8,p+.048*Ey,p+.751*Ey,
                    p+.751*Ey-7.853*Ex,p-7.853*Ex,p-8.526*Ex);
                for(int k=0;k<6;k++)
                    Pipe(p+.747*Ey-(.842+1.227*k)*Ex,p+.747*Ey-(.977+1.227*k)*Ex,.185,Iron,8);
            }
            Box(-8.152,0,0,.883,1.781,1.81,Iron);
            Box(-8.394,.023,0,.546,1.395,1.951,Steel);
            Pipe(-8.528*Ex,-8.773*Ex,.607,Nickel,16,true);
            Pipe(-8.741*Ex,-8.849*Ex,.441,Black,16,true);
        }
        void CatchCarriage()
        {
            // The carriage follows the vertical guide without turning.
            // Only the truss between its thrust bearings swings out.
            Box(-.875,0,0,.952,6.143,2.079,Iron);
            Box(-.914,.124,0,.738,5.122,2.226,Steel);
            for(int side=-1;side<=1;side+=2){
                Box(-1.791,side*2.852,0,2.016,.357,1.424,Steel);
                var hub=V(-2.41,side*2.556,0);
                Pipe(hub,hub+side*.277*Ey,.634,Iron,18,true);
                Pipe(hub+side*.047*Ey,hub+side*.134*Ey,.668,Ochre,18,true);
                for(int k=-1;k<=1;k+=2){
                    var wheel=V(-.474,k*1.994,side*.287);
                    Pipe(wheel-.132*Ez,wheel+.132*Ez,.2025,DarkMetal,14,true);
                    Pipe(wheel-.157*Ez,wheel+.157*Ez,.087,Titanium,12,true);
                }
                Box(-.728,side*2.51,0,.641,.196,2.314,Orange);
            }
        }
        void RecoveryArm()
        {
            CatchDeck();
            Can(0,-2.556,0,2.556,.742,Titanium,18);
            Can(0,-2.092,0,2.092,.796,Iron,18);
            Can(0,-.316,0,.316,.818,Orange,18);
            Truss(-.51*Ex,-21.465*Ex,Ez,1.769,2.044,.218,12,Iron,Steel);
            Box(-11.135,1.095,0,20.814,.287,1.989,Slate);
            Box(-12.13,1.461,0,18.385,.527,1.421,Orange);
            Box(-12.13,1.779,0,18.349,.142,1.232,Carbon);
            for(int j=0;j<14;j++){
                var p=V(-3.37-1.335*j,1.463,0);
                Box(p,.153,.588,1.485,j%4==3?Chalk:Iron);
            }
            for(int m=-1;m<=1;m+=2){
                var p=m*.47*Ez;
                Pipe(p-.704*Ex+2.241*Ey,p-8.913*Ex+1.097*Ey,.185,Silver,8,true);
                Pipe(p-.704*Ex+2.241*Ey,p-5.318*Ex+1.714*Ey,.249,Iron,8,true);
            }
            Box(-21.507,.251,0,.591,2.661,2.126,Steel);
            Box(-21.863,.548,0,.152,.512,1.124,Ochre);
            Box(-21.989,.548,0,.089,.243,.76,Lamp);
        }
        // The southwest side is visible across the apron. Exposed service
        // balconies step around the vertical feed bank, leaving the disconnect
        // arms on the west face clear. Every landing has its own load path.
        void ServiceGalleries()
        {
            for(int i=0;i<=12;i++){
                double y=Level0+LevelPitch*i+.329;
                bool berth=i==2||i==6||i==9||i==11;
                var a=V(16.93,y,berth?-7.282:-6.537);
                var b=V(29.91,y,a.Z);
                double walk=-a.Z-4.728;
                Rect(.5*(a+b)+walk*.5*Ez-.054*Ey,.5*(b-a),.054*Ey,walk*.5*Ez,Grating);
                Joist(a-.263*Ey,b-.263*Ey,Ez,.176,.457,Steel,Iron);
                Joist(a+walk*Ez-.19*Ey,b+walk*Ez-.19*Ey,Ez,.205,.332,Steel,Iron);
                Beam(a+.084*Ey,b+.084*Ey,.139,.054,Ey,berth?Ochre:Steel);
                for(int k=0;k<=4;k++){
                    var p=Lerp(a,b,k*.25);
                    var root=p+(-3.206-p.Z)*Ez;
                    Joist(p-.411*Ey,root-.411*Ey,Ex,.241,.293,Steel,Iron);
                    Joist(p+.124*Ez-.463*Ey,root-2.627*Ey,Ex,.193,.217,Iron,Steel);
                    if(k==4)continue;
                    var beam=p+1.617*Ex-.54*Ey;
                    var light=beam+.118*Ez;
                    if((k+i)%3!=0){
                        Box(light,1.177,.118,.27,Iron);
                        Box(light-.046*Ey,1.083,.094,.184,i%3==1?Lamp:Flood);
                        Pipe(light-.344*Ex,light-.344*Ex+.312*Ey,.032,Steel,4);
                    }
                }
                Rail(a,b,1.117,1.479,berth?Ochre:Silver,.038);
                Rail(a,a+walk*Ez,1.117,1.174,Steel);
                Rail(b,b+walk*Ez,1.117,1.278,Steel);
                var step=V(29.13,y,-5.563);
                if(i<12){
                    LandingLadder(step,Ez,LevelPitch,false);
                    for(int j=0;j<3;j++){
                        var rung=step+(.612+3.744*j)*Ey;
                        Pipe(rung,rung+1.662*Ez,.071,Iron,5);
                    }
                }
                // Cantilever gateways and gussets for the outer service rail.
                var outer=V(16.197,y,-3.111);
                Box(outer-.131*Ey,1.329,.973,1.455,Iron);
                var joint=outer-.741*Ex-.135*Ey;
                Box(joint,.124,.833,1.117,Steel);
                SheetAt(joint-.064*Ex-.271*Ey,.522*Ez,.058*Ey,Fastened);
                SheetAt(joint-.064*Ex+.271*Ey,.522*Ez,.058*Ey,Fastened);
                if(i<12){
                    var st=outer+.488*Ey-.618*Ez;
                    var top=st+9.751*Ey+6.121*Ex;
                    Joist(st,top,Ez,.299,.263,Steel,Iron);
                    var x=V(15.529,y,1.542);
                    var z=x+4.728*Ez;
                    Joist(x-.319*Ey,z-.319*Ey,Ex,.186,.385,Iron,Steel);
                    Pipe(x+.614*Ey,z+.614*Ey,.064,Steel,5);
                    Loom(x+.66*Ey,z+.66*Ey,-.57*Ey,.032,Black);
                    var duct=V(16.344,y+.696,5.919);
                    Box(duct,1.242,1.402,.911,i%3==1?Chalk:SteelBlue);
                    Box(duct-.628*Ex,.077,1.11,.75,Louver);
                    Box(duct+V(-.651,.31,.332),.099,.076,.114,Teal);
                }
                if(i%3==1 || berth){
                    var top=a+1.232*Ex+.914*Ez+3.143*Ey;
                    var end=top+4.866*Ex;
                    Joist(top-1.095*Ez,end-1.095*Ez,Ez,.144,.244,Iron,Steel);
                    SheetAt(.5*(top+end)+.128*Ey,2.602*Ex,1.204*Ez,Siding);
                    for(int j=0;j<=3;j++){
                        var q=top+1.622*j*Ex;
                        Joist(q-1.217*Ez,q+1.453*Ez,Ex,.137,.146,Steel,Iron);
                        if(j!=0&&j!=3)continue;
                        Pipe(q-.913*Ez,q-.913*Ez-3.143*Ey,.064,Steel,5);
                        Pipe(q-1.082*Ez,q+1.22*Ez-1.627*Ey,.048,Iron,5);
                    }
                    Box(top+V(2.323,-.148,-.615),2.238,.178,.171,Iron);
                    Box(top+V(2.323,-.234,-.615),2.112,.083,.158,Lamp);
                }
                if(i==12)continue;
                // Lockouts and valve handwheels project over an open grating.
                var locker=V((i%3==0?26.133:23.715),y+.948,-5.211);
                Box(locker,1.513,1.887,.745,Steel);
                for(int s=-1;s<=1;s+=2){
                    var door=locker+.363*s*Ex-.389*Ez;
                    Box(door,.697,1.734,.097,s==1?PipeGrey:Iron);
                    Box(door+.457*Ey-.055*Ez,.505,.479,.041,Louver);
                    Box(door-.147*Ey-.066*Ez,.316,.187,.043,Black);
                    Box(door-.156*Ey-.088*Ez,.194,.047,.027,s==1?Teal:Ochre);
                }
                if(berth){
                    for(int j=0;j<3;j++){
                        var c=V(17.33+j*1.948,y+1.29,-4.326);
                        var end=c-1.793*Ez;
                        Pipe(c,end,.171,Steel,8);
                        Pipe(c-.691*Ez,c-.842*Ez,.271,Titanium,8);
                        Box(end+.335*Ez,.464,.489,.463,Iron);
                        Pipe(end,end-.207*Ez,.059,Silver,6);
                        Ring(end-.187*Ez,Ez,.291,.041,j%2==0?Red:Ochre,14,4);
                        for(int m=0;m<3;m++){
                            var d=RadiusAt(Tau*m/3);
                            Pipe(end-.187*Ez,end-.187*Ez+V(.291*d.X,.291*d.Z,0),.025,Iron,4);
                        }
                    }
                }
            }
            for(int j=0;j<3;j++){
                var bottom=V(30.083+.584*j,1.862,-4.756);
                var top=bottom+(126.748-11.583*j)*Ey;
                double radius=.137+.053*j;
                Duct(radius,j==1?GasBlue:Silver,8,bottom-2.356*Ex,bottom,top,
                    top+1.147*Ey+3.916*Ez,top+1.147*Ey+3.916*Ez-3.113*Ex);
                for(int k=0;k<11-j;k++){
                    var p=bottom+(2.414+k*LevelPitch)*Ey;
                    Pipe(p,p+.243*Ey,radius+.081,Iron,7);
                    if(j==2)Joist(p+.087*Ey,p+.087*Ey-3.069*Ex,Ez,.264,.202,Steel,Iron);
                }
            }
            var topLight=V(15.14,133.4,-4.93);
            var support=topLight+V(.719,-1.368,.373);
            WorkingLight(topLight,V(0,115.3,-2.15),5,3,Flood);
            Rect(support,1.631*Ex,.081*Ey,1.681*Ez,Grating);
            Joist(support-1.579*Ez,support+2.615*Ez,Ex,.347,.386,Iron,Steel);
            Pipe(support-.364*Ex,support-.364*Ex+1.144*Ey,.216,Iron,8);
            for(int s=-1;s<=1;s+=2)
                Pipe(support+1.048*s*Ez,support+V(1.984,-2.917,1.213*s),.143,Iron,6);
        }
        // Vertical cable trays hide the ladder of clips, except from below
        // and through vented sides. Several loops hang under the floor beams.
        void TowerRuns()
        {
            for(int j=0;j<6;j++){
                var a=V(15.474,3.917,1.816+j*.387);
                var b=a+(103.76+j*5.874)*Ey;
                var color=j==0?GasBlue:j<3?Steel:Charcoal;
                Pipe(a,b,j<2?.143:.088,color,6);
                Pipe(b,b+.798*Ex,.088,color,6);
                for(int k=0;k<8;k++){
                    var p=a+(3.428+k*13.287)*Ey;
                    Pipe(p,p+.147*Ey,j<2?.185:.118,Iron,5);
                }
            }
            for(int i=0;i<12;i++){
                var a=V(15.244,Level0+i*LevelPitch,1.415);
                Box(a+1.279*Ez,.213,.178,2.596,Iron);
                Box(a+.508*Ey+1.279*Ez,.186,.162,2.596,Steel);
                if(i%2==0){
                    var q=a+2.119*Ey+.271*Ez;
                    Box(q,.268,1.374,.611,Slate);
                    Box(q-.15*Ex,.069,1.179,.474,Louver);
                    Box(q+V(-.196,.449,.135),.045,.065,.049,Lamp);
                }
                for(int j=0;j<3;j++){
                    var p=V(16.634+j*.103,a.Y-.247,-4.223);
                    var b=p+(2.111+.559*j)*Ex;
                    var sag=V(.243,-.471-.311*j,-.197-.178*j);
                    Loom(p,b,sag,.036+.013*j,j==1?Silver:Black);
                }
                var outside=V(26.461,a.Y-.765,-4.379);
                for(int j=0;j<3;j++){
                    var p=outside+.231*j*Ex;
                    Loom(p,p+3.133*Ex+1.137*Ez,-(1.688-.309*j)*Ey,.046,Black,7);
                }
            }
            // A service jib above the top access landing, parked outboard.
            var foot=V(28.671,110.921,-4.331);
            Pipe(foot,foot+4.379*Ey,.329,Steel,10,true);
            Pipe(foot+3.713*Ey,foot+4.396*Ey,.481,Iron,10);
            var crane=foot+4.197*Ey;
            var tip=crane+9.852*Ex;
            Truss(crane-2.371*Ex,tip,Ez,.692,.731,.097,9,Ochre,Iron,false);
            Box(crane-2.041*Ex,1.371,1.445,1.011,Steel);
            Pipe(crane,crane+2.037*Ey,.126,Iron,5);
            Pipe(crane+2.011*Ey,tip,.041,DarkMetal,5);
            for(int m=-1;m<=1;m+=2)Pipe(tip+.142*m*Ez,tip+.142*m*Ez-3.552*Ey,.027,Black,4);
            Box(tip-3.572*Ey,.487,.351,.512,Ochre);
            Ring(tip-4.029*Ey,Ez,.219,.047,Iron,14,5);
        }
        // Inner leaf behind the compressible perimeter of the bridge.
        // The black seal still ends exactly 8.606 m from the pivot.
        void AccessDoor()
        {
            var p=V(-8.52,1.338,0);
            Box(-8.571,1.338,0,.07,2.153,.047,Charcoal);
            Rect(p-.008*Ex,.009*Ex,1.134*Ey,.889*Ez,Black);
            for(int k=-1;k<=1;k+=2){
                var leaf=p+.398*k*Ez-.018*Ex;
                Cover(leaf,.384*Ez,1.058*Ey,.077,.027,PipeGrey,Steel);
                var glass=leaf+V(-.028,.453,0);
                Cover(glass,.245*Ez,.318*Ey,.068,.014,Charcoal,Iron);
                Cover(glass-.015*Ex,.208*Ez,.274*Ey,.049,.008,Glazed,Steel);
                var pull=leaf-.032*Ex-.194*Ey-.259*k*Ez;
                Pipe(pull-.149*Ey,pull+.149*Ey,.019,Nickel,7);
                Box(leaf+V(-.03,-.698,0),.026,.251,.551,Louver);
                Box(leaf+V(-.034,.069,0),.021,.057,.722,Ochre);
            }
            for(int k=-1;k<=1;k+=2){
                var rack=k*1.472*Ez;
                var near=k*1.347*Ez;
                Pipe(rack-.285*Ex+.448*Ey,rack-7.521*Ex+.448*Ey,.046,Iron,5);
                for(int j=0;j<5;j++){
                    var c=rack-(.414+1.39*j)*Ex;
                    var upper=c+2.488*Ey;
                    var lower=c+.225*Ey;
                    Joist(upper,lower,Ex,.088,.095,Steel,Iron);
                    Joist(lower,upper-1.351*Ex,Ez,.065,.076,Iron,Slate);
                    Box(upper,.178,.238,.143,Steel);
                    Box(upper+.097*k*Ez,.069,.099,.043,j==3?Lamp:Ochre);
                    SheetAt(c+.046*k*Ez+1.06*Ey,.042*Ey,.059*Ex,Fastened);
                }
                for(int j=0;j<2;j++){
                    var a=near-.611*Ex-(.267+.236*j)*Ey;
                    Loom(a,a-2.935*Ex,V(.126,-.364,.071*k),.052,Black);
                    Loom(a-2.92*Ex,a-6.645*Ex,V(-.347,-.222,.093*k),.048,j==0?Steel:Black);
                }
                var socket=near-6.628*Ex+3.03*Ey;
                Rect(socket,.486*Ex,.213*Ey,.204*Ez,Iron);
                Box(socket+V(-.014,.168,0),1.069,.109,.559,Silver);
                var vent=socket+.218*k*Ez;
                SheetAt(vent,.392*Ex,.109*Ey,Louver);
            }
            for(int j=0;j<9;j++){
                var c=V(-.673-.764*j,3.017,0);
                Box(c,.044,.041,2.779,Steel);
                Box(c-.112*Ex,.044,.041,2.779,Iron);
            }
            Cover(V(-3.978,3.031,0),1.21*Ex,-.558*Ez,.142,.145,Louver,Steel);
            Ring(V(-7.789,3.155,0),Ey,.159,.044,Iron,10,4);
        }
        void FlexibleService()
        {
            for(int k=-1;k<=1;k+=2){
                var baseP=.567*k*Ez;
                for(int j=0;j<3;j++){
                    var p=baseP+.108*j*k*Ez-(.956+.219*j)*Ex-.262*Ey;
                    uint color=j==0?Copper:j==1?Charcoal:Steel;
                    Loom(p,p-2.936*Ex,V(.335,-.309-.113*j,.071*k),.042,color,7);
                    Loom(p-2.936*Ex,p-6.953*Ex,V(-.236,-.239-.137*j,-.068*k),.042,color,7);
                }
                for(int j=0;j<3;j++){
                    var b=baseP-(1.322+2.957*j)*Ex;
                    Rect(b,.101*Ex,.645*Ey,.109*Ez,Iron);
                    Rect(b+.128*k*Ez,.046*Ex,.52*Ey,.052*Ez,Steel);
                }
                var a=baseP-6.293*Ex+.716*Ey;
                Duct(.068,Nickel,6,a,a+.273*Ey,a+.273*Ey-1.218*Ex,a-1.533*Ex-.373*Ey);
                Pipe(a-.786*Ex+.273*Ey,a-.863*Ex+.273*Ey,.116,Iron,7);
                var box=V(-8.373,.031,.981*k);
                Rect(box,.238*Ex,.597*Ey,.063*Ez,Iron);
                Rect(box+.067*k*Ez,.167*Ex,.368*Ey,.017*Ez,Louver);
                Box(box+V(.021,.471,.073*k),.194,.063,.053,Ochre);
            }
            for(int j=0;j<8;j++){
                var a=V(-8.716,0,0)+V(0,.551*Math.Cos(Tau*j/8),.551*Math.Sin(Tau*j/8));
                Pipe(a,a-.061*Ex,.048,DarkMetal,6);
            }
        }
        void CatchDeck()
        {
            for(int k=-1;k<=1;k+=2){
                var line=V(-1.735,.921,.979*k);
                Pipe(line,line-19.632*Ex,.061,Steel,5);
                for(int j=0;j<6;j++){
                    var c=line-3.111*j*Ex;
                    Loom(c,c-3.118*Ex,V(.173,-.781,-.069*k),.049,Charcoal);
                    Pipe(c,c-.827*Ey,.049,Iron,5);
                }
                var tube=V(-2.234,-.898,.763*k);
                Pipe(tube,tube-18.881*Ex,.124,Nickel,7);
                for(int j=0;j<8;j++){
                    var support=tube-2.346*j*Ex;
                    Pipe(support,support-.09*Ex,.168,Iron,6);
                }
            }
            var nose=V(-21.601,0,0);
            Box(nose-.291*Ex,.111,.513,1.174,Iron);
            for(int k=-1;k<=1;k+=2){
                var c=nose+.711*k*Ez+.381*Ey;
                Pipe(c,c-.411*Ex,.127,Titanium,8);
                Disc(c-.412*Ex,-1*Ex,.101,Glazed,9);
            }
        }
    }
}
