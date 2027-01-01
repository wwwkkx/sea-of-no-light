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
        // Elevating the mount leaves the through trench, deflector, ductwork
        // and water injection plant visible from the remote apron camera.
        void LaunchMount()
        {
            var outlet=RadiusAt(Trench);
            var cross=Tangent(Trench);
            Rect(.352*Ey,27*outlet,5.86*cross,.283*Ey,Clinker);
            Rect(.65*Ey,24.8*outlet,4.59*cross,.066*Ey,Carbon);
            for(int side=-1;side<=1;side+=2){
                var toward=side*outlet;
                // Both faces of the sacrificial deflector are tiled. Its
                // longitudinal nose is protected by a rounded cap and rail.
                D3 a=7.04*Ey,b=2.14*toward+5.24*Ey,c=5.75*toward+2.48*Ey;
                D3 d=8.711*toward+1.14*Ey,e=12.45*toward+.831*Ey;
                Beam(a,b,8.56,.34,cross,Carbon);
                Beam(b,c,8.56,.34,cross,Carbon);
                Beam(c,d,8.56,.34,cross,Charcoal);
                Beam(d,e,8.56,.28,cross,Charcoal);
                for(int j=-4;j<=4;j++){
                    var o=.922*j*cross;
                    Beam(a+o,b+o,.066,.397,cross,Iron);
                    Beam(b+o,c+o,.066,.397,cross,Iron);
                    Beam(c+o,d+o,.066,.397,cross,Iron);
                    Beam(d+o,e+o,.066,.319,cross,Iron);
                }
                var wall=side*4.72*cross;
                Rect(wall+3.08*Ey,14.25*outlet,2.52*Ey,.421*cross,Concrete);
                Rect(wall+5.713*Ey,14.27*outlet,.133*Ey,.44*cross,Clinker);
                Rect(wall-.461*side*cross+3.31*Ey,14.19*outlet,2.27*Ey,.063*cross,Carbon);
                for(int k=-1;k<=1;k+=2){
                    var p=wall+14.24*k*outlet;
                    Rect(p+4*k*outlet+1.05*Ey,4.41*outlet,.859*Ey,.32*cross,Clinker);
                    Beam(p+5.43*Ey,p+6.04*k*outlet+1.16*Ey,.37,.37,cross,Iron);
                    Beam(p+4.65*Ey,p+4.79*k*outlet+1.11*Ey,.64,.42,cross,Concrete);
                }
            }
            Pipe(7.08*Ey-4.435*cross,7.08*Ey+4.435*cross,.227,Iron,12,true);
            // Reinforced pedestals, six inclined load legs and relieving
            // sockets carry the table. There is room for steam on both sides.
            for(int k=0;k<6;k++){
                double angle=Trench+Tau*(k+.5)/6;
                var r=RadiusAt(angle);var q=Tangent(angle);
                var baseP=12.53*r;
                var p=baseP+2.02*Ey;var top=7.82*r+14.1*Ey;
                Rect(baseP+.594*Ey,2.86*r,.539*Ey,2.65*q,Concrete);
                Rect(baseP+1.44*Ey,1.95*r,.418*Ey,2.28*q,Clinker);
                Rect(baseP+1.91*Ey,1.779*r,.123*Ey,2.065*q,Iron);
                Rect(8.159*r+14.125*Ey,1.109*r,.569*Ey,1.86*q,Iron);
                Beam(p,top,2.18,2.163,q,Slate);
                var axis=Unit(top-p);
                for(int s=-1;s<=1;s+=2){
                    var x=1.087*s*q;
                    Beam(p+x,top+x,.258,2.467,q,Steel);
                    Beam(p+.712*x,top+.712*x,.103,2.251,q,Charcoal);
                    var outer=1.326*s*q;
                    for(int j=0;j<4;j++){
                        var ankle=p+outer+(-1.18+.792*j)*r;
                        Pipe(ankle-.096*Ey,ankle+.33*Ey,.102,Titanium,8,true);
                    }
                    Pipe(baseP+s*1.68*q+1.54*r+.642*Ey,top+s*1.44*q,.187,Nickel,10);
                }
                for(int j=1;j<5;j++){
                    var a=Lerp(p,top,j/5.0);
                    Rect(a,1.266*q,.092*axis,1.276*Cross(axis,q),j==2?Red:Steel);
                }
                // Splice plates, keeper nuts and slotted inspection covers
                // on the flame-facing support webs.
                var face=Cross(q,axis);
                for(int j=1;j<5;j++){
                    var collar=Lerp(p,top,j*.2);
                    for(int m=-1;m<=1;m+=2){
                        var patch=collar+1.281*face+.953*m*q;
                        Rect(patch,.171*q,.219*axis,.036*face,DarkMetal);
                        var stud=patch+.034*face;
                        Pipe(stud,stud+.067*face,.087,Titanium,6,true);
                        var ear=collar+1.23*m*q+.965*face;
                        Rect(ear,.058*q,.158*axis,.199*face,Iron);
                        Pipe(ear,ear+.101*m*q,.078,Silver,6,true);
                    }
                }
                for(int j=1;j<=3;j++){
                    var panel=Lerp(p,top,(j+.5)/5)+1.105*face;
                    Rect(panel,.634*q,.821*axis,.039*face,Iron);
                    Rect(panel+.043*face,.572*q,.751*axis,.022*face,j==3?Louver:Steel);
                    if(j<3){
                        Rect(panel+.068*face+.439*axis,.252*q,.058*axis,.017*face,Charcoal);
                        Rect(panel+.078*face-.516*axis,.182*q,.069*axis,.023*face,Ochre);
                    }
                    for(int m=-1;m<=1;m+=2){
                        var lockP=panel+.506*m*q+.057*face;
                        Pipe(lockP-.666*axis,lockP-.432*axis,.044,Nickel,7,true);
                        Pipe(lockP+.432*axis,lockP+.666*axis,.044,Nickel,7,true);
                    }
                }
                for(int m=-1;m<=1;m+=2){
                    var pipe=p+m*1.344*q+1.16*face+.073*axis;
                    var end=pipe+12.656*axis;
                    Duct(.064,m<0?Steel:DarkMetal,7,pipe-.5*face,pipe,end,end-.526*face);
                    for(int j=0;j<6;j++){
                        var band=pipe+(1.79+j*1.967)*axis;
                        Pipe(band,band+.153*axis,.089,j==2?Copper:Iron,8);
                        Rect(band+.079*axis-.144*m*q,.147*q,.051*axis,.073*face,Steel);
                    }
                }
                var jacks=7.172*r+17.52*Ey;
                Rect(jacks,1.67*r,.22*Ey,.655*q,Iron);
                for(int m=-1;m<=1;m+=2){
                    var strut=.528*m*q;
                    Pipe(jacks+strut+.503*r,jacks+strut-1.702*r,.124,Brass,8,true);
                }
            }
            const int n=72;
            Cylinder(13.77,17.2,8.922,DarkMetal,n);
            Cylinder(13.77,17.26,5.089,Iron,n);
            Flange(17.261*Ey,Ey,8.974,5.084,Grating,n);
            Flange(13.751*Ey,-1*Ey,8.976,5.084,Carbon,n);
            foreach(double y in new[]{13.811,14.748,16.57,17.197}){
                Band(y,9.063,.174,Steel,n);
                Band(y,5.041,.125,Titanium,n);
            }
            Band(16.842,9.016,.296,Orange,n);
            for(int i=0;i<48;i++){
                double a=Tau*i/48;
                var r=RadiusAt(a);var e=Tangent(a);
                Rect(8.94*r+15.405*Ey,.138*r,1.663*Ey,.107*e,Iron);
                Rect(5.087*r+15.51*Ey,.055*r,1.48*Ey,.067*e,Steel);
                Rect(7.338*r+17.345*Ey,1.316*r,.088*Ey,.073*e,DarkMetal);
                if(i%2==1){
                    Rect(7.376*r+17.716*Ey,.771*r,.449*Ey,.455*e,Steel);
                    Rect(7.376*r+18.035*Ey,.614*r,.25*Ey,.406*e,Iron);
                    Pipe(7.491*r+18.268*Ey,7.491*r+18.421*Ey,.144,Nickel,10,true);
                }
            }
        }
        internal const int DelugePorts=24;
        // Three interleaved banks sweep across different parts of the
        // deflector. Geometry and the rendered streams share these outlets.
        internal static void WaterPort(int k,out D3 stem,out D3 tip,out D3 axis,out double speed,out double reach)
        {
            double a=Tau*(k+.28)/DelugePorts;
            var radius=RadiusAt(a);
            double slope=(k%3==0?.289:k%3==1?.542:.826)+.081*Math.Sin(2.616*k+.527);
            double skew=(k%2==0?1:-1)*(.284+.173*Math.Sin(1.723*k+.976));
            double extension=.471+.092*Math.Sin(4.359*k+.253);
            stem=5.46*radius+13.51*Ey;
            axis=-1*radius+skew*Tangent(a)-slope*Ey;
            tip=stem+extension*axis;
            speed=10.893-2.064*slope+1.276*Math.Cos(2.238*k);
            reach=Math.Min(6.371,5.651-1.331*slope+.811*Math.Sin(1.517*k+.842));
        }
        void MountPlumbing()
        {
            LowerGallery();
            var outlet=RadiusAt(Trench);
            var cross=Tangent(Trench);
            Ring(13.02*Ey,Ey,6.795,.342,Silver,60,9);
            Ring(13.54*Ey,Ey,5.48,.198,Steel,56,8);
            Ring(14.468*Ey,Ey,9.414,.267,Steel,60,8);
            Ring(16.194*Ey,Ey,9.283,.155,Copper,60,7);
            for(int k=0;k<DelugePorts;k++){
                double a=Tau*(k+.28)/DelugePorts;
                var d=RadiusAt(a);var q=Tangent(a);
                WaterPort(k,out var ve,out var nozzle,out var axis,out _,out _);
                Pipe(ve+1.314*d-.446*Ey,ve,.156,Silver,8);
                Tube(ve,nozzle,.174,.089,Nickel,8);
                var face=Unit(axis);
                Pipe(nozzle-.114*face,nozzle-.052*face,.123,Steel,8,true);
                Flange(nozzle,face,.092,.069,Silver,8);
                Disc(nozzle-.011*face,face,.081,Black,8);
                Rect(9.12*d+14.471*Ey,.402*d,.23*Ey,.178*q,Iron);
                if(k%4==1){
                    Duct(.172,Steel,8,9.24*d+14.49*Ey,10.031*d+14.49*Ey,
                       10.031*d+16.19*Ey,9.23*d+16.19*Ey);
                    var light=9.09*d+15.85*Ey;
                    Rect(light,.159*d,.118*Ey,.327*q,Iron);
                    Rect(light+.17*d,.035*d,.085*Ey,.271*q,Lamp);
                }
                if(k%3==2){
                    var p=9.24*d+14.51*Ey;
                    var feet=12.583*d+2.28*Ey;
                    Duct(.181,Silver,8,p,p+.587*d,p+.587*d-.793*Ey,
                        feet+.589*d+.862*Ey,feet+.589*d,feet-1.287*Ey);
                }
            }
            for(int s=-1;s<=1;s+=2){
                var p=4.725*s*cross;
                Pipe(p-14.13*outlet+5.969*Ey,p+14.13*outlet+5.969*Ey,.201,Steel,9,true);
                for(int k=0;k<16;k++){
                    var a=p+(k-7.5)*1.664*outlet+5.969*Ey;
                    var b=a-.62*s*cross-.17*Ey;
                    Pipe(a,b,.091,Silver,7);
                    Disc(b,-s*cross,.087,Black,7);
                }
            }
            // Four buried high-volume feed lines surface alongside the mount.
            for(int j=0;j<4;j++){
                double a=Tau*(.80+j*.028);
                var d=RadiusAt(a);
                var p=14.534*d;
                Duct(.317,j==0?GasBlue:Steel,10,p-.38*Ey,p+2.184*Ey,
                    p-1.263*d+2.184*Ey,9.622*d+12.62*Ey,9.244*d+13.094*Ey,6.55*d+13.094*Ey);
                Pipe(p+.281*Ey,p+.83*Ey,.441,Iron,12,true);
            }
        }
        // A hold-down jaw rotates about local Z. The radial pivot is at
        // 5.74 m. The light jaw face meets the vehicle skirt at 4.72 m.
        void Retainer()
        {
            Pipe(-.393*Ez,.393*Ez,.248,Titanium,14,true);
            Pipe(-.418*Ez,.418*Ez,.173,Iron,14,true);
            for(int m=-1;m<=1;m+=2){
                var p=.208*m*Ez;
                var q=p-.212*Ex+1.571*Ey;
                Beam(p,q,.219,.297,Ez,Steel);
                Beam(q,q-.584*Ex,.237,.251,Ez,Ochre);
            }
            Box(-.791,1.571,0,.277,.282,.651,Iron);
            Box(-.911,1.587,0,.089,.205,.475,Nickel);
            Pipe(.102*Ex+.16*Ey,-.079*Ex+1.317*Ey,.12,Silver,10);
        }
        // Double ring access platform carried by triangular knee brackets.
        // The grating, scuppers and service loops remain visible from below.
        void LowerGallery()
        {
            WetStation();
            const int n=48;
            for(int i=0;i<n;i++){
                double a=Trench+(i+.5)*Tau/n;
                var d=RadiusAt(a);var q=Tangent(a);
                int span=i%8;
                if(span==3||span==4)continue;
                var c=9.025*d+13.411*Ey;
                var e=10.447*d+13.411*Ey;
                var next=10.447*RadiusAt(a+Tau/n)+13.411*Ey;
                var lip=10.492*d+13.285*Ey;
                Joist(c,e,q,.143,.196,Steel,Iron);
                Pipe(c-.109*Ey,lip,.097,Steel,6);
                Pipe(c-.141*Ey,e+.747*Ey,.068,Iron,5);
                Pipe(e,e+1.199*Ey,.058,Steel,6);
                if(span==2)continue;
                Sheet(c,e,next,9.025*RadiusAt(a+Tau/n)+13.411*Ey,Grating);
                Beam(e-.012*Ey,next-.012*Ey,.166,.091,Ey,Iron);
                Pipe(e+1.114*Ey,next+1.114*Ey,.047,Ochre,6);
                Pipe(e+.513*Ey,next+.513*Ey,.036,Steel,5);
                var down=13.221*Ey;
                Pipe(9.652*d+down,9.652*RadiusAt(a+Tau/n)+down,.083,Silver,6);
                if(span==6||span==0){
                    var box=lip-.184*Ey-.293*d;
                    Rect(box,.311*q,.178*Ey,.253*d,Iron);
                    Rect(box-.161*Ey,.244*q,.038*Ey,.192*d,Lamp);
                }
            }
            for(int m=0;m<6;m++){
                double a=Trench+Tau*(m+.5)/6;
                var d=RadiusAt(a);var q=Tangent(a);
                var root=12.53*d+2.02*Ey;
                var top=7.82*d+14.1*Ey;
                var y=Unit(top-root);
                var layer=Cross(q,y);
                for(int k=-1;k<=1;k+=2){
                    var side=k*q;
                    var start=root+1.293*side-.872*layer+.592*y;
                    var end=top+1.293*side-.811*layer-.715*y;
                    var pipe=start-1.042*y;
                    Pipe(pipe,end,.153,Nickel,9);
                    Pipe(start,Lerp(start,end,.49),.227,Iron,10);
                    Pipe(Lerp(start,end,.45),Lerp(start,end,.48),.272,Titanium,9);
                    for(int j=0;j<3;j++){
                        var p=Lerp(start,end,.072+j*.412);
                        Rect(p,.336*layer,.219*y,.138*q,Steel);
                        Stud(p+.14*side,side,.093,Iron);
                    }
                    var pad=root+1.287*side+.37*y;
                    var socket=top+1.195*side-.872*y;
                    Loom(socket,socket-2.103*y,.317*k*q-.289*layer,.069,Black);
                    var control=pad-.738*layer+.998*y;
                    Rect(control,.519*layer,.678*y,.143*q,Slate);
                    Rect(control+.168*side,.381*layer,.513*y,.054*q,Louver);
                    for(int j=0;j<4;j++){
                        var at=control+.216*side+.383*(j%2==1?-1:1)*layer+.541*(j<2?-1:1)*y;
                        Stud(at,side,.041,Silver);
                    }
                    var p0=top+1.065*side-.691*y;
                    Loom(p0,p0+1.787*side-.686*layer,-.469*Ey,.049,Black,7);
                    if(m!=1&&m!=2&&m!=3)continue;
                    // Inclined channel reinforcements and clipped signal cable
                    // immediately beside the armoured low-angle camera.
                    var low=root+1.126*layer+.741*side+.266*y;
                    var high=top+1.126*layer+.741*side-.38*y;
                    var mid=.5*(low+high);
                    Joist(low,high,q,.183,.138,Steel,Iron);
                    for(int j=0;j<3;j++){
                        var line=(.091+j*.083)*layer-.227*side;
                        Pipe(low+line,high+line,.034,j==1?Silver:Charcoal,6);
                        var at=mid+line;
                        Pipe(at-.232*y,at+.279*y,.057,Iron,7);
                    }
                    for(int j=0;j<12;j++){
                        var p=Lerp(low,high,(j+.37)/12);
                        Rect(p+.161*layer-.113*side,.176*layer,.037*y,.183*q,Iron);
                        Stud(p+.338*layer,layer,.039,Steel);
                    }
                }
                var hub=9.08*d+15.03*Ey;
                Rect(hub,.21*d,.379*Ey,.728*q,Steel);
                Rect(hub+.224*d,.028*d,.278*Ey,.531*q,Iron);
                SheetAt(hub+.254*d,.453*q,.058*Ey,Fastened);
            }
            // Trough-wall drain segments with real inspection plugs.
            for(int k=-1;k<=1;k+=2){
                var d=RadiusAt(Trench);var side=k*Tangent(Trench);
                for(int j=-7;j<=7;j++){
                    var c=1.812*j*d+5.137*side+2.782*Ey;
                    Rect(c,.107*d,.041*side,2.168*Ey,Clinker);
                    Rect(c+.053*side,.074*d,.031*side,2.101*Ey,Iron);
                    if(j%2==0){
                        var valve=c+.656*d+.176*side+1.991*Ey;
                        Rect(valve,.316*d,.264*Ey,.211*side,Iron);
                        Pipe(valve+.101*side,valve+.304*side,.176,Steel,8);
                        Disc(valve+.305*side,side,.137,Black,8);
                    }
                }
            }
        }

        void WetStation()
        {
            // Camera-facing deluge supports. Long slots expose the dark
            // recessed web between weatherproof connectors and splice plates.
            foreach(int k in new[]{0,1,2,5}){
                double a=Trench+Tau*(k+.5)/6;
                var d=RadiusAt(a);var q=Tangent(a);
                var p=12.53*d+2.02*Ey;var top=7.82*d+14.1*Ey;
                var y=Unit(top-p);var n=Cross(q,y);
                for(int j=0;j<4;j++){
                    var c=Lerp(p,top,.098+.2*j)+1.122*n;
                    for(int side=-1;side<=1;side+=2){
                        var x=side*q;
                        var o=c+.811*x-.117*n;
                        Rect(o,.083*n,.882*y,.066*q,Iron);
                        SheetAt(o+.085*n,.058*q,.803*y,Fastened);
                        for(int s=-1;s<=1;s+=2)
                            Stud(o+.088*n+.721*s*y,n,.048,Titanium);
                    }
                    var bar=c+.979*y;
                    Joist(bar-.869*q,bar+.869*q,n,.227,.138,Steel,DarkMetal);
                }
                for(int sign=-1;sign<=1;sign+=2){
                    var x=sign*q;
                    var start=1.094*x+1.279*n+p+.831*y;
                    var end=1.094*x+1.279*n+top-.873*y;
                    for(int b=0;b<3;b++){
                        var o=(.131*b-.138)*x;
                        Pipe(start+o,end+o,b==1?.069:.036,b==0?Charcoal:b==1?Steel:Silver,7);
                    }
                    for(int j=0;j<7;j++){
                        var q0=Lerp(start,end,j*.159+.017);
                        Rect(q0,.197*q,.126*n,.037*y,DarkMetal);
                        Stud(q0+.108*n,n,.038,Nickel);
                    }
                    var tap=Lerp(start,end,.683);
                    var junction=tap+.632*x-.073*n;
                    Pipe(tap,junction,.109,Steel,10);
                    Pipe(tap+.129*x,tap+.186*x,.16,DarkMetal,12);
                    Pipe(tap+.187*x,tap+.246*x,.156,Silver,12);
                    Pipe(junction-.276*y,junction+.241*y,.164,Iron,12,true);
                    Pipe(junction-.228*y,junction-.169*y,.197,Steel,12);
                    Pipe(junction+.146*y,junction+.196*y,.201,Steel,12);
                    var selector=junction+.292*n;
                    Pipe(junction,selector,.058,Nickel,9);
                    Ring(selector,n,.197,.025,k%2==0?Red:Iron,16,5);
                    for(int j=0;j<3;j++){
                        var arm=.197*(Math.Cos(Tau*j/3)*y+Math.Sin(Tau*j/3)*q);
                        Beam(selector,selector+arm,.032,.032,n,Steel);
                    }
                    Stud(selector,n,.044,Steel);
                    var valve=Lerp(start,end,.223)+.519*x;
                    Beam(valve,Lerp(start,end,.236),.166,.193,y,Steel);
                    Cover(valve-.237*n,.297*q,.393*y,.059,.377,Slate,Iron);
                    Cover(valve+.14*n,.247*q,.344*y,.058,.053,Steel,DarkMetal);
                    var dial=valve+.183*n+.141*y;
                    for(int j=-1;j<=1;j+=2){
                        var t=dial+j*.11*q;
                        Pipe(t,t+.054*n,.077,Iron,12,true);
                        Disc(t+.057*n,n,.058,ControlGlass,12);
                        Loom(valve-.376*y+.052*n+j*.087*q,start+.718*y+.137*j*q,
                            .159*n+.102*x,.033,Black,6);
                    }
                    var s0=valve-.093*y+.195*n;
                    SheetAt(s0,.186*q,.088*y,Charcoal);
                    for(int j=-1;j<=1;j++)Stud(s0+j*.091*q,n,.031,j==1?Ochre:Silver);
                    var c=Lerp(start,end,.82);
                    Loom(c-.133*x,junction+.215*y,.21*n-.149*y,.039,Iron,8);
                    Duct(.057,Steel,7,junction-.197*y,junction-.675*y,valve+1.271*y,valve+.287*y);
                    var lip=top+1.66*x-.116*y-.373*n;
                    for(int j=0;j<3;j++){
                        var h=lip-.198*j*y;
                        Loom(h,end-.188*j*y,(.346+.084*j)*x-.247*n,.037,j==1?Silver:Iron,7);
                    }
                }
            }
            // Thermal shield seams and attachment eyes seen looking up
            // through the centre of the active flame trench.
            for(int j=0;j<36;j++){
                double a=Tau*(j+.233)/36;
                var d=RadiusAt(a);var x=Tangent(a);
                var p=7.681*d+13.946*Ey;
                var q=6.336*d+13.946*Ey;
                Joist(p,q,x,.108,.184,Annealed,Iron);
                Stud(q-.085*Ey,-1*Ey,.061,Nickel);
                if(j%3!=1)continue;
                var r=p+.641*d-.069*Ey;
                Beam(r,p,.151,.188,x,Iron);
                Ring(r-.098*Ey,x,.193,.041,DarkMetal,12,5);
            }
        }
    }
}
