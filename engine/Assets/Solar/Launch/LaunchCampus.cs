using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;
using static Wspace.LaunchSite;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // Architecture on the civilian side of the access road. These
        // details are baked into the control block's existing vertex buffer.
        // The signs consist of geometry and unlettered colour fields.
        void Campus()
        {
            CivicFront();
            InfirmaryFacade();
            CrewLink();
            DataGallery();
            ServiceYard();
        }

        void CivicFront()
        {
            // Stone screens at the visitor entrance and two low planting beds.
            const uint leaf=0x00505534, young=0x00616B3C,twig=0x0056473B;
            var p=V(Admin.X,.04,Admin.Z-Admin.D*.5);
            var portal=p+V(0,8.57,-2.19);
            Box(portal,19.495,7.62,.479,Marine);
            HallMark(portal-.421*Ez,Ex,3.91);
            for(int side=-1;side<=1;side+=2){
                var end=p+side*10.23*Ex;
                Box(end+6.571*Ey-1.112*Ez,1.474,13.125,3.281,Stone);
                Box(end+7.371*Ey-2.817*Ez,.677,11.432,.228,Steel);
                for(int j=0;j<3;j++){
                    var flag=p+side*(13.116+j*2.66)*Ex-4.119*Ez;
                    Pipe(flag,flag+8.63*Ey,.083,Silver,7);
                    Sphere(flag+8.672*Ey,.161,.163,.161,Iron,6,4);
                }
                var planter=p+side*35.6*Ex-4.216*Ez;
                Box(planter+.315*Ey,28.381,.531,3.514,Clinker);
                Box(planter+.557*Ey,27.579,.164,2.712,twig);
                for(int k=-2;k<=2;k++){
                    var root=planter+k*5.79*Ex;
                    double h=3.32+.573*Math.Sin(11*k+side);
                    Pipe(root+.45*Ey,root+h*Ey,.121,twig,6);
                    Sphere(root+h*Ey,1.051,1.913,1.112,leaf,8,5);
                    Sphere(root+(h+.18)*Ey+.65*Ex,.792,1.239,.93,young,7,4);
                    Sphere(root+(h-.319)*Ey-.699*Ex,.856,1.537,.75,leaf,6,4);
                }
                for(int i=0;i<12;i++){
                    double offset=side*(12.177+i*3.456);
                    Box(p+V(offset,6.92,-1.058),.145,11.7,2.404,SteelBlue);
                    Box(p+V(offset,6.93,-2.266),.173,11.73,.055,Silver);
                }
            }

            // Shaded balconies and solar water heaters at the quarters.
            var b=V(Staff.X,0,Staff.Z-Staff.D*.5);
            for(int i=0;i<4;i++)for(int side=-1;side<=1;side+=2){
                var balcony=b+V(side*21.42,1.122+i*3.982,-1.015);
                Box(balcony,25.688,.243,2.271,Wall);
                Box(balcony+V(0,.678,-1.032),25.369,.989,.138,SteelBlue);
                Box(balcony+V(0,1.25,-1.032),25.696,.099,.289,Silver);
                for(int j=-2;j<=2;j++)Box(balcony+j*5.21*Ex+1.93*Ey,.237,3.889,1.976,Stone);
            }
            for(int i=-4;i<=4;i++){
                var heater=b+V(i*6.274,Staff.H+.29,12);
                Rect(heater+V(0,1.606,.221),2.735*Ex,V(0,1.203,1.917),V(0,.12,-.075),Panel);
                Pipe(heater+V(-2.731,3.07,2.322),heater+V(2.731,3.07,2.322),.396,Steel,10,true);
                foreach(int side in new[]{-1,1}){
                    var leg=heater+V(side*2.14,0,2.156);
                    Box(leg+1.52*Ey,.181,3.04,.226,Iron);
                    Beam(leg-4.31*Ez,leg+2.855*Ey,.179,.178,Steel);
                }
            }
        }

        void InfirmaryFacade()
        {
            // Turquoise medical symbol paired with a sheltered intake lane.
            var c=V(Infirmary.X+Infirmary.W*.5,0,Infirmary.Z);
            var sig=c+V(.63,7.46,-19.44);
            Box(sig,1.53,11.83,10.466,Chalk);
            Box(sig+.791*Ex,.11,8.216,8.216,Marine);
            Box(sig+.92*Ex,.191,6.04,1.931,Teal);
            Box(sig+.922*Ex,.199,1.932,6.034,Teal);
            Box(c+V(.533,11.962,0),1.284,.64,62.18,Teal);
            Box(c+V(2.835,.192,0),5.931,.27,23.575,Stone);
            Box(c+V(.68,2.265,-.5),1.612,4.281,15.053,ControlGlass);
            for(int i=-3;i<=3;i++)Box(c+V(1.497,2.348,2.391*i-.46),.171,4.307,.158,Steel);
            for(int i=-1;i<=1;i++){
                var lane=c+V(7.231,.105,i*6-2);
                foreach(int side in new[]{-1,1}){
                    var q=lane+side*2.448*Ez;
                    Box(q,9.522,.019,.184,Chalk);
                    for(int j=0;j<3;j++)Box(q-4.684*Ex+j*1.32*Ex+.266*Ey,1.044,.352,.23,j==1?Black:Ochre);
                }
            }
            // Weatherproof rooftop intake.
            var roof=c+V(-34,Infirmary.H+.24,-8);
            Box(roof+2.089*Ey,27,4.096,17.512,Wall);
            Box(roof+2.144*Ey,27.729,2.472,18.054,Louver);
            Box(roof+4.227*Ey,28.513,.462,18.413,Teal);
            for(int j=-1;j<=1;j++)RoofCooler(roof+V(j*7.11,4.44,0),4.35);
        }

        void CrewLink()
        {
            // Glazed round training drum and a protected ramp to the
            // already-modelled link to the high bay for payload processing.
            var p=V(Crew.X,15.271,Crew.Z);
            Can(p.X,p.Y,p.Z,16.694,9.168,Iron,26);
            Can(p.X,16.693,p.Z,19.446,8.791,ControlGlass,26);
            Can(p.X,19.435,p.Z,19.961,9.538,Chalk,26);
            Sphere(p+4.653*Ey,8.729,1.886,8.729,Blanket,26,5,0,Math.PI*.5);
            for(int j=0;j<18;j++){
                var q=p+8.801*RadiusAt(j*Tau/18);
                Pipe(q+1.388*Ey,q+4.25*Ey,.157,Steel,6);
            }
            var ramp=V(-383,9.65,63.1);
            Box(ramp,11.534,7.808,5.413,SteelBlue);
            Box(ramp+1.595*Ey,11.934,1.965,5.725,ControlGlass);
            Box(ramp+4.087*Ey,12.147,.433,5.954,Chalk);
            for(int i=0;i<6;i++){
                var q=V(-383,10.548,72+8.904*i);
                Box(q,5.66,.211,8.31,Silver);
                Box(q+.208*Ey,4.997,.231,7.967,Panel);
            }
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<9;i++){
                    var q=V(-383+3.06*s,7.168,66.17+6.063*i);
                    Beam(q,q+V(0,2.791,5.979),.139,.204,Iron);
                    Beam(q+V(0,0,5.979),q+2.791*Ey,.139,.204,Iron);
                }
        }

        void DataGallery()
        {
            var p=V(Data.X,Data.H+.27,Data.Z);
            var comms=p+V(-18,0,-7);
            Dish(comms,132,34,5.72);
            Dish(p+V(-35,0,-7),186,58,3.121);
            Truss(p+V(37,0,8),p+V(37,9.051,8),Ex,1.619,1.619,.136,4,Iron,Chalk);
            Pipe(p+V(37,9,8),p+V(37,15.01,8),.107,Steel,6,true);
            Pipe(p+V(37,14.927,8),p+V(37,15.357,8),.164,Beacon,7,true);
            Box(p+V(14,1.642,-7),27.221,3.207,17.929,SteelBlue);
            Box(p+V(14,2.144,-7),27.826,1.472,18.704,Louver);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2)
                RoofCooler(p+V(14+8.531*i,3.277,-7+4.443*j),6.693);
            for(int i=-4;i<=4;i++){
                double x=Data.X+10*i;
                Box(x,7.366,244.03,.846,13.697,1.904,Slate);
                Box(x,7.057,243.07,.607,12.963,.171,GasBlue);
            }
        }

        void ServiceYard()
        {
            // Waiting lorries in front of the doors. Keep the crossing and
            // vehicle boulevards clear of all parked rolling stock.
            for(int i=0;i<4;i++){
                var q=V(-411.7+15.257*i,.081,239.81);
                if(i==0 || i==3)Van(q,Math.PI*.5,i==0?Wall:Marine);
                else {
                    Box(q+1.276*Ey,5.625,2.554,3.846,i==1?Siding:Orange);
                    Box(q+V(0,1.291,-1.973),5.577,2.357,.124,Louver);
                    for(int k=-1;k<=1;k++)Box(q+V(k*2.576,1.269,-2.064),.146,2.531,.165,Steel);
                }
                Box(q+V(-6.542,.044,-.26),.145,.031,8.898,Ochre);
                Box(q+V(6.542,.044,-.26),.145,.031,8.898,Ochre);
            }
            Van(V(67,.091,-303),-.38,Ochre);
            Van(V(98,.091,-302),-.72,Chalk);
            // Glazed intake hoods over the integration hall roof.
            var roof=V(Integration.X+6,Integration.H+.289,Integration.Z);
            for(int k=-2;k<=2;k++){
                var q=roof+10.01*k*Ez;
                Box(q+1.493*Ey,49.711,2.917,6.231,Glazed);
                Rect(q+V(0,3.011,.031),25.337*Ex,V(0,-1.269,3.763),V(0,.195,.0658),Silver);
                for(int i=-3;i<=3;i++)Box(q+V(i*7.767,1.547,-3.151),.193,3.017,.343,Steel);
            }
            for(int k=-1;k<=1;k+=2){
                var q=V(-386+k*22.151,26.231,120.926);
                Box(q,25.38,1.816,.722,SteelBlue);
                Box(q-.387*Ez,23.947,1.058,.092,Louver);
            }
        }
    }
}
