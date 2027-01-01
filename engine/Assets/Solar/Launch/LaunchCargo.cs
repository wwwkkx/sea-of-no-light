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
        // Articulated road tankers, deck trailers and a mobile hydraulic
        // crane. All cabins use opaque interiors behind coated glass.
        void Hauler(D3 c,double angle,int kind,uint paint)
        {
            var f=RadiusAt(angle);
            var s=Tangent(angle);
            D3 P(double x,double y,double z)=>c+x*s+y*Ey+z*f;
            void B(double x,double y,double z,double w,double h,double d,uint colour)
            {
                Rect(P(x,y,z),.5*w*s,.5*h*Ey,.5*d*f,colour);
            }
            B(0,1.052,5.461,2.584,.547,6.572,Iron);
            B(0,1.672,7.344,2.631,1.426,3.267,paint);
            B(0,2.816,7.282,2.575,1.067,3.088,ControlGlass);
            B(0,3.584,7.312,2.667,.539,3.11,paint);
            B(0,1.381,8.984,2.016,.694,.146,Louver);
            B(0,.875,9.078,2.781,.341,.349,DarkMetal);
            B(0,3.947,6.594,2.114,.268,.932,Steel);
            B(0,1.264,-1.78,2.919,.522,13.987,Steel);
            for(int m=-1;m<=1;m+=2){
                B(.921*m,1.417,9.063,.412,.207,.126,Lamp);
                B(1.412*m,2.889,8.243,.263,.449,.177,Iron);
                B(1.314*m,2.782,6.139,.123,1.091,.241,paint);
                B(1.306*m,2.689,8.668,.124,1.239,.138,paint);
                B(1.341*m,1.629,-1.771,.138,.179,13.949,Ochre);
                var exhaust=P(.971*m,1.57,5.503);
                Pipe(exhaust,exhaust+2.423*Ey,.148,Titanium,8,true);
                Pipe(P(.939*m,.847,-3.391),P(.939*m,.847,-.294),.333,Steel,8,true);
                for(int j=0;j<6;j++){
                    double z=j==0?7.34:j<3?5.277-1.422*j:-4.851-1.443*(j-3);
                    var hub=P(1.301*m,.681,z);
                    Pipe(hub-.338*m*s,hub+.168*m*s,.685,Charcoal,11,true);
                    Pipe(hub+.17*m*s,hub+.231*m*s,.389,Steel,9,true);
                }
            }
            if(kind==0){
                var a=P(0,3.111,-7.769);var b=P(0,3.111,4.117);
                Pipe(a,b,1.389,Blanket,16,true);
                for(int k=0;k<5;k++){
                    var q=Lerp(a,b,(k+.374)/5.0);
                    Ring(q,f,1.392,.059,k==1?Orange:Silver,13,4);
                }
                var end=a-.109*f;
                Pipe(end,a+.05*f,1.126,Nickel,16,true);
                Pipe(end-.2*f,end,.431,Iron,12,true);
                Pipe(P(-.61,1.859,-8.281),P(-.61,4.637,-8.281),.057,Steel,6);
                Pipe(P(.61,1.859,-8.281),P(.61,4.637,-8.281),.057,Steel,6);
                for(int k=0;k<6;k++)Beam(P(-.601,2.027+k*.47,-8.281),P(.601,2.027+k*.47,-8.281),.073,.072,Steel);
                B(0,4.579,-1.85,1.282,.176,12.719,Grating);
            }else if(kind==1){
                B(0,3.069,-1.815,2.791,2.839,13.738,paint);
                B(0,3.023,-8.712,2.622,2.664,.245,Louver);
                for(int k=0;k<11;k++)B(0,3.098,-8.428+k*1.326,2.86,2.882,.11,Steel);
            }else{
                for(int j=0;j<4;j++){
                    var tube=P(0,2.776,-6.844+j*3.291);
                    Pipe(tube-1.331*s,tube+1.331*s,1.089,Titanium,12,true);
                    Pipe(tube-1.347*s,tube+1.347*s,.58,Iron,10,true);
                    Ring(tube,s,1.1,.047,Orange,11,4);
                }
            }
        }
        void HydraulicCrane(D3 p,double yaw,double length,double angle)
        {
            var d=RadiusAt(yaw);var side=Tangent(yaw);
            Box(p+1.361*Ey,10.329,1.859,5.79,Ochre);
            Box(p+2.285*Ey,11.481,.514,5.943,Iron);
            Pipe(p+2.341*Ey,p+3.112*Ey,2.391,Steel,12,true);
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
                var v=V(sx,0,sz);
                var foot=p+5.932*v;
                Beam(p+2.232*v+1.306*Ey,foot+1.014*Ey,.47,.67,Iron);
                Pipe(foot,foot+.341*Ey,.914,Steel,8,true);
                Pipe(foot+.256*Ey,foot+1.603*Ey,.246,Titanium,8,true);
            }
            for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<4;j++){
                var hub=p+(-4.08+j*2.736)*Ex+1.128*Ey+2.694*sign*Ez;
                Pipe(hub-.442*sign*Ez,hub+.382*sign*Ez,1.156,Charcoal,12,true);
                Pipe(hub+.381*sign*Ez,hub+.48*sign*Ez,.596,Steel,9,true);
            }
            var hinge=p+4.265*Ey-1.731*d;
            var vdir=Math.Cos(angle)*d+Math.Sin(angle)*Ey;
            var nose=hinge+length*vdir;
            RigBoom(hinge,vdir,side,length);
            Rect(hinge-.521*d,2.583*d,1.168*Ey,1.984*side,Orange);
            Rect(hinge-2.867*d,.592*d,1.274*Ey,2.024*side,Iron);
            var cab=hinge+3.611*d+1.362*side;
            Rect(cab,1.316*d,1.207*Ey,.921*side,Ochre);
            Rect(cab+.36*Ey,1.391*d,.576*Ey,.966*side,Glass);
            for(int level=0;level<4;level++){
                double width=1.247-.202*level;
                var a=hinge+.24*level*length*vdir;
                var b=level==3?nose:hinge+(.24*level+.276)*length*vdir;
                Beam(a,b,width,width,side,level%2==0?Ochre:Steel);
                Beam(b-.452*vdir,b,width+.173,width+.173,side,Iron);
            }
            var bottom=hinge+3.779*d-.741*Ey;
            var mid=hinge+9.386*vdir;
            Pipe(bottom,Lerp(bottom,mid,.61),.262,Iron,8);
            Pipe(Lerp(bottom,mid,.54),mid,.173,Mirror,8);
            for(int m=-1;m<=1;m+=2){
                var line=.214*m*side;
                Pipe(nose+line,nose+line-7.591*Ey,.046,Black,5);
            }
            Pipe(nose-.447*side,nose+.447*side,.513,Orange,10,true);
            Box(nose-7.781*Ey,.673,.97,.781,Ochre);
            Ring(nose-8.493*Ey,side,.331,.094,Steel,10,4);
        }
        void ContainerRow(D3 p,int rows,int levels,double angle)
        {
            var d=RadiusAt(angle);var e=Tangent(angle);
            for(int i=0;i<rows;i++)for(int j=0;j<levels;j++){
                if(j==levels-1 && levels>1 && i%4==3)continue;
                var c=p+3.382*i*e+(1.461+2.724*j)*Ey;
                uint colour=(i+2*j)%5==1?SteelBlue:(i+2*j)%5==0?Siding:(i+2*j)%5==2?Red:Wall;
                Rect(c,6.04*d,1.332*Ey,1.264*e,colour);
                for(int m=-1;m<=1;m+=2){
                    Rect(c+5.99*m*d,.084*d,1.373*Ey,1.311*e,Iron);
                    Rect(c+6.101*m*d,.058*d,1.222*Ey,1.223*e,Louver);
                    Rect(c+1.318*m*Ey,6.087*d,.059*Ey,1.291*e,Steel);
                }
            }
        }
        void StorageYards()
        {
            InspectionRack();
            // Container transfer and compressed gas tanks between the paired
            // service roads. Keep the central pad apron free of parked vehicles.
            Pave(219,164,128,97,.038,Clinker);
            Pave(223,165,114,82,.071,Concrete);
            Pave(221,271,124,66,.041,Cement);
            Pave(32,-166,177,95,.046,Clinker);
            ContainerRow(V(275,0,204),9,2,0);
            ContainerRow(V(256,0,204),8,1,0);
            ContainerRow(V(188,0,196),6,2,Math.PI);
            ContainerRow(V(281,.048,-257),7,2,0);
            ContainerRow(V(258,.053,-259),9,1,0);
            HydraulicCrane(V(232,.068,171),.578,43,.904);
            HydraulicCrane(V(218,.051,-275),2.097,28,.719);
            Hauler(V(268,.065,147),.74,2,Orange);
            Hauler(V(310,.104,88),Math.PI,0,SteelBlue);
            Hauler(V(312,.082,-267),1.517,1,Siding);
            Hauler(V(25,.067,-205),Math.PI,0,Chalk);
            Hauler(V(-178,.081,47),1.594,2,Orange);
            Hauler(V(-176,.063,66),1.536,1,SteelBlue);
            Van(V(217,.042,201),1.04,Steel);
            for(int k=-1;k<=1;k++){
                var c=V(179+k*5.736,.082,145);
                Can(c.X,.087,c.Z,1.482,2.553,Concrete,10);
                Can(c.X,1.476,c.Z,12.873,1.943,Silver,14);
                Sphere(c+12.782*Ey,1.918,1.142,1.918,Steel,11,5,0,1.571);
                Can(c.X,10.186,c.Z,10.861,1.979,GasBlue,14,false);
                Duct(.148,Steel,7,c+6.933*Ey,c+6.933*Ey+2.65*Ez,c+2.65*Ez+2.565*Ey,c+7.736*Ez+2.565*Ey);
            }
            Pipe(V(170,2.611,152.736),V(188,2.611,152.736),.283,Iron,8,true);
            Box(211,5.353,129,29.541,.795,15.528,Siding);
            Box(211,5.864,129,29.828,.294,15.747,Red);
            for(int j=0;j<4;j++)for(int k=-1;k<=1;k+=2)
                Box(198+8.67*j,2.597,129+k*6.34,.506,5.051,.585,Steel);
            for(int j=0;j<3;j++)Hauler(V(204+j*8.666,.07,131),Math.PI*.5,0,j==1?GasBlue:Chalk);
        }
        // Inspection bridge linking the cryogenic service yard with the
        // west valve block. Handrails and fittings break up the low skyline.
        void InspectionRack()
        {
            var start=V(164.417,7.279,-291.8);
            var end=V(282.2,7.279,-291.8);
            RackServiceHead(V(271.881,7.279,-291.8),3);
            RackServiceHead(V(215.007,7.279,-291.8),2);
            var mid=.5*(start+end);
            Rect(mid,58.921*Ex,.107*Ey,1.761*Ez,Grating);
            for(int s=-1;s<=1;s+=2){
                var line=1.603*s*Ez;
                Joist(start+line-.438*Ey,end+line-.438*Ey,Ez,.371,.728,Steel,Iron);
                Rail(start+line,end+line,1.132,1.893,Ochre,.037);
                var tube=.718*s*Ez-.766*Ey;
                Pipe(start+tube,end+tube,.402,s==1?Silver:GasBlue,9);
                for(int j=0;j<16;j++){
                    var q=start+tube+(1.532+j*7.497)*Ex;
                    Pipe(q,q+.248*Ex,.479,Iron,9);
                    if(j%3!=1)continue;
                    Duct(.117,Steel,6,q+.476*Ex,q+.617*Ex+1.587*Ey,
                        q+2.798*Ex+1.587*Ey,q+2.798*Ex);
                    Box(q+1.984*Ex+1.594*Ey,.513,.492,.606,Ochre);
                }
            }
            for(int j=0;j<7;j++){
                var c=start+(4.583+j*18)*Ex;
                var baseP=c-7.279*Ey;
                Box(baseP+.398*Ey,2.345,.719,5.763,Concrete);
                for(int s=-1;s<=1;s+=2){
                    var side=1.679*s*Ez;
                    Joist(baseP+side+.647*Ey,c+side,Ex,.456,.465,Steel,Iron);
                    Box(baseP+side+.833*Ey,.766,.399,.916,Iron);
                    for(int k=-1;k<=1;k+=2){
                        var endP=c+side+2.211*k*Ex;
                        Joist(c+side-3.393*Ey,endP-.712*Ey,Ez,.212,.243,Iron,Steel);
                    }
                }
                Joist(c-1.847*Ez-1.331*Ey,c+1.847*Ez-1.331*Ey,Ex,.489,.241,Steel,Iron);
                var light=V(169+18*j,10.58,-293);
                var corner=light-1.169*Ez;
                Pipe(c-.964*Ez,corner-.46*Ey,.082,Iron,6);
                Pipe(corner-.523*Ey,corner+.163*Ey,.062,Steel,6);
                Pipe(corner+.124*Ey,light+.144*Ey,.064,Iron,6);
                Box(light+.083*Ey,1.118,.237,.349,Iron);
                Box(light,1.031,.117,.275,Lamp);
                if(j==0||j==3||j==6){
                    LandingLadder(baseP-1.893*Ez+.227*Ex,Ex,8.311,true);
                    Box(c+.783*Ey+1.083*Ez,3.574,1.441,1.214,Siding);
                    Box(c+V(0,.861,.449),3.275,1.161,.153,Louver);
                }
            }
            for(int k=-1;k<=1;k+=2){
                var a=(k<0?start:end)-.764*Ey;
                for(int s=-1;s<=1;s+=2){
                    var b=a+.718*s*Ez;
                    var stop=b+1.31*k*Ex;
                    Duct(.402,Silver,8,b-.121*k*Ex,stop,stop-6.677*Ey);
                    Pipe(stop-3.24*Ey,stop-3.743*Ey,.52,Iron,9);
                }
            }
            var gantry=V(184,.13,-284);
            for(int i=0;i<3;i++){
                var baseP=gantry+4.415*i*Ex;
                Pipe(baseP,baseP+1.023*Ey,1.841,Clinker,10,true);
                Pipe(baseP+.782*Ey,baseP+9.863*Ey,1.337,Silver,12);
                Sphere(baseP+9.816*Ey,1.333,1.241,1.333,Steel,12,5,0,Math.PI*.5);
                Pipe(baseP+4.2*Ey,baseP+4.69*Ey,1.365,SteelBlue,12);
                Duct(.181,Steel,6,baseP+9.122*Ey,baseP+9.122*Ey-1.966*Ez,
                    baseP+2.113*Ey-1.966*Ez,baseP+2.113*Ey-3.679*Ez);
            }
            Pipe(gantry+2.113*Ey-3.679*Ez,gantry+2.113*Ey-3.679*Ez+10.718*Ex,.231,Iron,7);
            Hauler(V(253,.031,-300),-.014,0,PipeGrey);
            Van(V(176,.041,-297),.33,Steel);
            Van(V(188,.041,-297),.012,Ochre);
            for(int j=0;j<6;j++){
                var road=V(173+j*17.693,.241,-302.768);
                Box(road,14.972,.382,1.141,Clinker);
                Box(road+.319*Ey,14.371,.349,.427,Cement);
                for(int k=0;k<3;k++){
                    var p=road+V(5.213*(k-1),.511,-.187);
                    Box(p,.431,.203,.087,Ochre);
                }
            }
        }
        void RigBoom(D3 pivot,D3 direction,D3 side,double length)
        {
            var top=pivot+length*direction;
            var back=pivot-3.191*Unit(V(direction.X,0,direction.Z))+1.419*Ey;
            var jaw=top+1.041*Ey;
            for(int m=-1;m<=1;m+=2){
                var line=m*.578*side;
                Pipe(back+.411*line,back+1.393*line,.567,Iron,12,true);
                Pipe(back+.716*line,back+1.118*line,.595,Steel,12);
                var a=back+.971*line+.29*Ey;
                var b=pivot+1.921*Ey+line;
                Pipe(a,b,.038,Black,4);
                Loom(b,jaw+.382*line,-.202*Ey,.037,Charcoal);
                Pipe(top+.392*line,jaw+.391*line,.117,Steel,6);
                for(int j=1;j<5;j++){
                    var p=pivot+(j*.192)*length*direction+.719*line;
                    Pipe(p-.167*Ey,p+1.121*Ey,.052,Iron,5);
                }
            }
            Pipe(jaw-.512*side,jaw+.512*side,.307,Iron,11,true);
            Pipe(jaw-.423*side,jaw+.423*side,.368,Steel,11);
            Pipe(top,jaw+.611*Ey,.051,Iron,5);
            Pipe(jaw+.583*Ey,jaw+.831*Ey,.097,Beacon,7);
        }

        void RackServiceHead(D3 c,int count)
        {
            // A raised valve gallery above the east service bridge breaks
            // the telephoto foreground into several actual depth layers.
            double length=1.691*count+1.47;
            double height=count==3?4.854:3.108;
            var top=c+height*Ey;
            for(int s=-1;s<=1;s+=2){
                var x=1.376*s*Ez;
                for(int k=-1;k<=1;k+=2){
                    var b=c+.932*length*k*Ex+x;
                    var u=b+height*Ey;
                    Joist(b-.396*Ey,u,Ex,.251,.268,Iron,Steel);
                    Box(b,.481,.342,.621,Steel);
                    Box(u+.118*Ey,.42,.211,.42,Iron);
                    Joist(u-.103*Ey,b+1.947*Ey-1.729*k*Ex,Ez,.129,.162,Steel,Iron);
                    Pipe(b+.316*Ey,u-1.581*k*Ex,.041,Silver,5);
                }
                var edge=top+x;
                Joist(edge-length*Ex,edge+length*Ex,Ez,.261,.439,Steel,Iron);
                Rail(edge+.143*Ey-length*Ex,edge+.143*Ey+length*Ex,1.09,1.533,Ochre,.044);
                Beam(edge-.331*Ey-length*Ex,edge-.331*Ey+length*Ex,.126,.177,Ez,Steel);
                for(int k=-1;k<=1;k+=2){
                    var p=edge+.146*Ey+k*.871*length*Ex;
                    Box(p+.471*Ey,.677,.822,.34,Siding);
                    Box(p+.514*Ey+.176*s*Ez,.514,.523,.068,Louver);
                }
            }
            Box(top+.138*Ey,2.017*length,.156,2.984,Grating);
            for(int k=0;k<count;k++){
                var p=c+3.436*(k-(count-1)*.5)*Ex;
                var y=height+.721+.478*(k%2);
                for(int j=-1;j<=1;j+=2){
                    var v=p+.661*j*Ez;
                    var elbow=v+.844*j*Ex+y*Ey;
                    var far=elbow-1.728*j*Ex;
                    Duct(.162,Steel,8,v-.861*Ey+.844*j*Ex,elbow,far,v-.861*Ey-.884*j*Ex);
                    Pipe(v+(y-.791)*Ey+.844*j*Ex,v+(y-.648)*Ey+.844*j*Ex,.197,Titanium,9);
                    Pipe(v+1.426*Ey+.844*j*Ex,v+1.668*Ey+.844*j*Ex,.204,Iron,10);
                    var shut=v+.481*j*Ex+y*Ey;
                    Pipe(shut-.17*Ex,shut+.17*Ex,.267,SteelBlue,9,true);
                    Pipe(shut,shut+.471*Ey,.056,Steel,8);
                    Ring(shut+.462*Ey,Ey,.273,.039,k==1?Red:Iron,12,4);
                    Beam(shut+.462*Ey-.251*Ex,shut+.462*Ey+.251*Ex,.059,.046,Iron);
                }
            }
            LandingLadder(c+.93*length*Ex-1.671*Ez,Ex,height+1.222,true);
            var mast=top-.78*length*Ex+.894*Ez;
            Pipe(mast,mast+2.67*Ey,.076,Steel,6);
            Pipe(mast+2.469*Ey,mast+2.793*Ey,.122,Iron,8,true);
            Pipe(mast+2.756*Ey,mast+2.897*Ey,.108,Beacon,8,true);
            Pipe(mast+2.63*Ey,mast+3.357*Ey,.031,Steel,5);
        }
    }
}
