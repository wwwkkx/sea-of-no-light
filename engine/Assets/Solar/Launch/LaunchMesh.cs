using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Wspace
{
    // A part is one rigid transform, not one GameObject per bolt. Geometry
    // construction and OBJ validation use no UnityEngine entry points.
    internal enum LaunchPart
    {
        Apron,Roads,Entrance,Control,Hangar,Power,Tanks,Range,Staff,Street,
        Mount,MountLines,Tower,TowerLines,Walkway,Feed,Grip,Clamp,
        Core,Service,EngineBay,GridFin,Upper,Vacuum,Cowling,Escape,
        Ferry,Panels,Arm,Aerial,Cooling,Drive,Hook,Collar,
        Approaches,Storage,Dispatch,Patrol,Freight,CoreBell,UpperBell,PayloadHook,WingHub,GripRail,Count
    }

    [StructLayout(LayoutKind.Sequential,Pack=4)]
    internal readonly struct LaunchVertex
    {
        internal readonly float x,y,z,nx,ny,nz;
        internal readonly uint paint;
        internal readonly float u,v;
        internal LaunchVertex(D3 p,D3 n,uint argb,double a,double b)
        {
            x=(float)p.X; y=(float)p.Y; z=(float)p.Z;
            nx=(float)n.X; ny=(float)n.Y; nz=(float)n.Z;
            paint=(argb&0xff00ff00)|((argb&255)<<16)|((argb>>16)&255);
            u=(float)a; v=(float)b;
        }
        internal D3 P=>V(x,y,z);
        internal D3 N=>V(nx,ny,nz);
    }

    internal sealed class LaunchShape
    {
        internal readonly LaunchVertex[] Vertices;
        internal readonly int[] Indices;
        internal readonly D3 Origin;
        internal readonly double Radius;
        internal LaunchShape(List<LaunchVertex> vertices,List<int> indices)
        {
            Vertices=vertices.ToArray(); Indices=indices.ToArray();
            double x=1e8,y=1e8,z=1e8,u=-1e8,v=-1e8,w=-1e8;
            foreach(var p in Vertices){
                x=Math.Min(x,p.x);y=Math.Min(y,p.y);z=Math.Min(z,p.z);
                u=Math.Max(u,p.x);v=Math.Max(v,p.y);w=Math.Max(w,p.z);
            }
            Origin=.5*V(x+u,y+v,z+w);
            Radius=.5*Magnitude(V(u-x,v-y,w-z));
        }
    }

    // Colour bytes are sRGB. The fourth byte selects the BRDF and the
    // physical scale of the detail normal and texture, in metres.
    internal static class LaunchFinish
    {
        // Exterior ceramic / graphite topcoat, woven internal shrouds,
        // ceramic marking ink and a single hot identification colour.
        internal const uint NightSkin=0x1C1B2026, Basalt=0x1C282E33, CarbonCloth=0x10232A30,
            BlackTile=0x05181C21, BlackInk=0x1D111920, Letter=0x1DE4E7E3, Cinnabar=0x1DE63D22,
            Signal=0x1DC6351F, BlueSteel=0x032C3238;
        internal const uint Chalk=0x00D7D7CE,Red=0x00B93922,Orange=0x00E17528,Ochre=0x00DAA43E,
            Slate=0x003D4851,Marine=0x00284152,Blue=0x00356375,Fog=0x009AA6A8,Black=0x0013181B,
            Paper=0x00EBEAE2,Mustard=0x00F2B433,PipeGrey=0x00A5A8A4,GasBlue=0x00537D8D,
            Shell=0x01E6E6DF,Shield=0x01232B32,Framed=0x01A3AAAE,
            Steel=0x02959D9F,Silver=0x02D0D7D9,Iron=0x02444E55,Charcoal=0x0224282B,
            Nickel=0x02AAAEAB,Brass=0x02CC995A,Copper=0x02BF7148,
            Mirror=0x03DDE0E4,Titanium=0x039CA6AF,DarkMetal=0x03485058,
            Foil=0x04D59941,Ceramic=0x05DADDD7,Carbon=0x0520252C,
            Glass=0x0614222D,ControlGlass=0x06223744,
            Panel=0x07192844,Sail=0x07213752,
            Wall=0x08D2CFC2,Siding=0x08869BA0,HangarWall=0x08A4AEAD,SteelBlue=0x084B6677,
            Concrete=0x09AEA798,Cement=0x09B8B09E,Clinker=0x0979776D,Gravel=0x09978B72,
            Tarmac=0x0A484946,ServiceRoad=0x0A64645E,
            Lamp=0x0BFBE5B2,Beacon=0x0CFF4B20,Engine=0x0DFAFAF1,
            WindowRow=0x0E2F454D,Louver=0x0F586165,Blanket=0x10DAD6C6,
            Glazed=0x11122135,Teal=0x12289FAA,PowerBlue=0x1331314A,
            Flood=0x14D8E5E8,Composite=0x153B4145,Grating=0x16606964,Stone=0x17AD9B7F,
            Rolled=0x19B1B7BA,Annealed=0x1A93887D,Fastened=0x1BA2A8A9;
    }

    internal sealed partial class LaunchMesh
    {
        readonly List<LaunchVertex> vertices=new List<LaunchVertex>(1024);
        readonly List<int> indices=new List<int>(2048);
        bool detailed;
        internal LaunchShape Pack()=>new LaunchShape(vertices,indices);
        internal static D3 RadiusAt(double a)=>V(Math.Cos(a),0,-Math.Sin(a));
        internal static D3 Tangent(double a)=>V(-Math.Sin(a),0,-Math.Cos(a));
        static D3 Ortho(D3 axis)=>Unit(Cross(Math.Abs(axis.Y)>.91?Ez:Ey,axis));
        static D3 Orthogonal(D3 axis,D3 proposed)=>Unit(proposed-Dot(proposed,axis)*axis);
        static D3 Safe(D3 a)=>Dot(a,a)<1e-16?Ey:Unit(a);
        int Add(D3 p,D3 n,uint paint,double u=0,double v=0)
        {
            int j=vertices.Count;
            vertices.Add(new LaunchVertex(p,n,paint,u,v));
            return j;
        }
        void Triangle(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        void Quad(int a,int b,int c,int d)
        {
            Triangle(a,b,c);Triangle(a,c,d);
        }
        void Face(D3 a,D3 b,D3 c,D3 d,D3 n,uint paint,double u,double v)
        {
            int j=Add(a,n,paint);
            Add(b,n,paint,u,0);Add(c,n,paint,u,v);Add(d,n,paint,0,v);
            Quad(j,j+1,j+2,j+3);
        }
        void Sheet(D3 a,D3 b,D3 c,D3 d,uint paint)
        {
            Face(a,b,c,d,Safe(Cross(b-a,d-a)),paint,Magnitude(b-a),Magnitude(d-a));
        }
        void SheetAt(D3 p,D3 x,D3 y,uint paint)
        {
            Sheet(p-x-y,p+x-y,p+x+y,p-x+y,paint);
        }
        void Sides(D3 p,D3 x,D3 y,D3 z,uint paint)
        {
            if(Dot(Cross(x,y),z)<0)x=-1*x;
            double s=2*Magnitude(x),t=2*Magnitude(y);
            D3 n=Safe(z);
            Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,n,paint,s,t);
            Face(p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,-1*n,paint,s,t);
        }
        // Half extents in arbitrary orthogonal directions.
        void Rect(D3 p,D3 x,D3 y,D3 z,uint paint)
        {
            Sides(p,x,y,z,paint);Sides(p,y,z,x,paint);Sides(p,z,x,y,paint);
        }
        void Box(D3 p,double x,double y,double z,uint paint)=>Rect(p,(x*.5)*Ex,(y*.5)*Ey,(z*.5)*Ez,paint);
        void Box(double x,double y,double z,double w,double h,double d,uint paint)=>Box(V(x,y,z),w,h,d,paint);
        void Beam(D3 a,D3 b,double width,double deep,uint paint)
        {
            var dir=Unit(b-a);var side=Ortho(dir);var up=Cross(dir,side);
            Rect(.5*(a+b),width*.5*side,deep*.5*up,.5*(b-a),paint);
        }
        void Beam(D3 a,D3 b,double width,double deep,D3 side,uint paint)
        {
            var dir=Unit(b-a);
            side=Orthogonal(dir,side);
            Rect(.5*(a+b),width*.5*side,deep*.5*Cross(dir,side),.5*(b-a),paint);
        }
        // Axial loft. Longitudinal and circumferential UVs are in metres,
        // with duplicate seam vertices so a derivative never spans the wrap.
        void Tube(D3 a,D3 b,double r,double s,uint paint,int count=10,bool caps=false,
            double start=0,double arc=Tau,bool inside=false)
        {
            if(detailed && count>=7 && count<=18 && arc==Tau)
                count=Math.Max(count,r>=.09?24:14);
            double length=Magnitude(b-a);
            if(length<1e-7)return;
            D3 along=(1/length)*(b-a);
            D3 across=Math.Abs(along.Y)>.99999?Orthogonal(along,Ex):Ortho(along);
            D3 front=Cross(along,across);
            int v=vertices.Count;
            double mean=.5*(r+s),slope=(r-s)/length;
            double k=(inside?-1:1)/Math.Sqrt(1+slope*slope);
            int coverA=-1,coverB=-1;
            if(caps){
                coverA=Add(a,-1*along,paint,r,r);
                coverB=Add(b,along,paint,s,s);
                v=vertices.Count;
            }
            for(int i=0;i<=count;i++){
                double angle=start+arc*i/count;
                double co=Math.Cos(angle),si=Math.Sin(angle);
                D3 radial=co*across+si*front;
                D3 n=k*(radial+slope*along);
                int j=Add(a+r*radial,n,paint,mean*arc*i/count,0);
                Add(b+s*radial,n,paint,mean*arc*i/count,length);
                if(j>v){
                    int p=j-(caps?4:2);
                    if(inside)Quad(p,p+1,j+1,j);
                    else Quad(p,j,j+1,p+1);
                }
                if(caps){
                    Add(a+r*radial,-1*along,paint,(co+1)*r,(si+1)*r);
                    Add(b+s*radial,along,paint,(co+1)*s,(si+1)*s);
                    if(j>v){Triangle(coverA,j+2,j-2);Triangle(coverB,j-1,j+3);}
                }
            }
        }
        void Pipe(D3 a,D3 b,double r,uint paint,int n=8,bool caps=false)=>Tube(a,b,r,r,paint,n,caps);
        void Can(double x,double y0,double z,double y1,double r,uint paint,int n=16,bool caps=true)
            =>Pipe(V(x,y0,z),V(x,y1,z),r,paint,n,caps);
        void Cylinder(double y0,double y1,double r,uint paint,int n=64,bool caps=false)
            =>Pipe(y0*Ey,y1*Ey,r,paint,n,caps);
        void Sleeve(double y0,double y1,double r,double r2,uint paint,int n=64,bool caps=false)
            =>Tube(y0*Ey,y1*Ey,r,r2,paint,n,caps);
        void Band(double y,double radius,double h,uint paint,int n=64)=>Cylinder(y-h*.5,y+h*.5,radius,paint,n);
        void Disc(D3 p,D3 normal,double r,uint paint,int n=16)
        {
            normal=Unit(normal);
            D3 u=Ortho(normal),v=Cross(normal,u);
            int c=Add(p,normal,paint,r,r);
            for(int i=0;i<n;i++){
                double s=r*Math.Sin(Tau*i/n),t=r*Math.Cos(Tau*i/n);
                Add(p+t*u+s*v,normal,paint,t+r,s+r);
                Triangle(c,c+1+i,c+1+(i+1)%n);
            }
        }
        void Flange(D3 p,D3 normal,double r,double inner,uint paint,int n=48,double start=0,double span=Tau)
        {
            normal=Unit(normal);
            D3 u=Math.Abs(normal.Y)>.99999?Ex:Ortho(normal),v=Cross(normal,u);
            for(int i=0;i<=n;i++){
                double a=start+span*i/n,co=Math.Cos(a),si=Math.Sin(a);
                D3 dir=co*u+si*v;
                int j=Add(p+inner*dir,normal,paint,inner*co,inner*si);
                Add(p+r*dir,normal,paint,r*co,r*si);
                if(i>0)Quad(j-2,j-1,j+1,j);
            }
        }
        void Ring(D3 p,D3 normal,double r,double tube,uint paint,int seg=24,int facets=5)
        {
            normal=Unit(normal);
            D3 u=Ortho(normal),v=Cross(normal,u);
            int initial=vertices.Count;
            for(int i=0;i<=seg;i++){
                double a=Tau*i/seg;
                D3 q=Math.Cos(a)*u+Math.Sin(a)*v;
                for(int j=0;j<facets;j++){
                    double theta=Tau*j/facets;
                    D3 n=Math.Cos(theta)*q+Math.Sin(theta)*normal;
                    Add(p+r*q+tube*n,n,paint,a*r,theta*tube);
                    if(i>0){
                        int b=initial+i*facets,c=b+(j+1)%facets;
                        Quad(b+j-facets,b+j,c,c-facets);
                    }
                }
            }
        }
        void Sphere(D3 center,double x,double y,double z,uint paint,int around=14,int latitude=8,
            double lo=-Math.PI*.5,double hi=Math.PI*.5)
        {
            int v=vertices.Count;
            for(int k=0;k<=latitude;k++){
                double lat=Mix(lo,hi,k/(double)latitude);
                double s=Math.Sin(lat),h=Math.Cos(lat);
                for(int j=0;j<=around;j++){
                    double phi=Tau*j/around,a=h*Math.Cos(phi),b=-h*Math.Sin(phi);
                    int i=Add(center+V(x*a,y*s,z*b),Unit(V(a/x,s/y,b/z)),paint,x*phi,y*lat);
                    if(k>0 && j>0){
                        int p=i-around-1;
                        if(k!=1 || lo>-1.57)Triangle(p-1,p,i);
                        if(k!=latitude || hi<1.57)Triangle(p-1,i,i-1);
                    }
                }
            }
        }
        // Round elbows with a quadratic bevel at
        // each socket. The parallel-transported section never flips.
        void Duct(double r,uint paint,int n,params D3[] path)
        {
            var list=new List<D3>(path.Length*4){path[0]};
            for(int k=1;k<path.Length-1;k++){
                var m=path[k];var a=path[k-1]-m;var b=path[k+1]-m;
                if(Dot(a,a)<1e-8 || Dot(b,b)<1e-8)continue;
                double turn=Math.Min(2.7*r,.42*Math.Min(Magnitude(a),Magnitude(b)));
                D3 from=m+turn*Unit(a),to=m+turn*Unit(b);
                for(int u=0;u<=3;u++){
                    double s=u/3.0;
                    list.Add((1-s)*(1-s)*from+2*s*(1-s)*m+s*s*to);
                }
            }
            list.Add(path[path.Length-1]);
            D3 side=Ortho(Safe(list[1]-list[0]));
            double total=0;
            for(int k=0;k<list.Count;k++){
                var p=list[k];
                var axis=Safe(list[Math.Min(k+1,list.Count-1)]-list[Math.Max(0,k-1)]);
                side=Math.Abs(Dot(axis,side))>.999?Ortho(axis):Orthogonal(axis,side);
                var other=Cross(axis,side);
                if(k>0)total+=Magnitude(list[k-1]-p);
                int t=vertices.Count;
                for(int j=0;j<n;j++){
                    var norm=Math.Cos(Tau*j/n)*side+Math.Sin(Tau*j/n)*other;
                    Add(p+r*norm,norm,paint,j*r*Tau/n,total);
                    if(k>0){int b=t+(j+1)%n;Quad(t+j-n,b-n,b,t+j);}
                }
            }
        }
        void Truss(D3 a,D3 b,D3 right,double width,double height,double girder,
            int spans,uint chord,uint web,bool allSides=true)
        {
            D3 delta=b-a;
            right=Orthogonal(Unit(delta),right);
            D3 up=Cross(Unit(delta),right);
            D3 x=.5*width*right,y=.5*height*up;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                var d=i*x+j*y;
                Beam(a+d,b+d,girder,girder,right,chord);
            }
            for(int n=0;n<=spans;n++){
                D3 o=a+(n/(double)spans)*delta;
                for(int i=-1;i<=1;i+=2){
                    Beam(o+i*x-y,o+i*x+y,.78*girder,.78*girder,web);
                    if(allSides || n==0 || n==spans)Beam(o+i*y-x,o+i*y+x,.78*girder,.78*girder,web);
                    if(n==spans)continue;
                    var next=o+(1.0/spans)*delta;
                    int sense=(n&1)==0?1:-1;
                    Pipe(o+i*x+sense*y,next+i*x-sense*y,girder*.37,web,5);
                    if(allSides)Pipe(o+i*y+sense*x,next+i*y-sense*x,girder*.37,web,5);
                }
            }
        }
        void Rail(D3 start,D3 end,double height,double spacing,uint paint,double r=.034)
        {
            var top=height*Ey;
            Pipe(start+top,end+top,r,paint,5);
            Pipe(start+.5*top,end+.5*top,.77*r,paint,5);
            int count=Math.Max(1,(int)Math.Ceiling(Magnitude(end-start)/spacing));
            for(int i=0;i<=count;i++){
                var c=Lerp(start,end,i/(double)count);
                Pipe(c,c+top,r,paint,5);
            }
        }
        // Folded plate sections. The wings catch light individually and the
        // web remains genuinely open between neighbouring beams. Secondary
        // steel uses three two-sided sheets instead of three closed boxes.
        void Joist(D3 a,D3 b,D3 wing,double width,double depth,uint finish,uint web)
        {
            var span=.5*(b-a);var p=.5*(a+b);
            var axis=Unit(span);var across=Orthogonal(axis,wing);
            var up=.5*depth*Cross(axis,across);
            var side=.5*width*across;
            SheetAt(p+up,span,side,finish);
            SheetAt(p-up,side,span,finish);
            SheetAt(p,up,span,web);
        }
        // A lighter four-sided continuous extrusion for short wire ropes,
        // slack safety loops and conduits. Sag is measured at the midpoint.
        void Loom(D3 a,D3 b,D3 sag,double radius,uint finish,int steps=6)
        {
            var run=b-a;
            if(Dot(run,run)<1e-9)return;
            var side=Cross(run,sag);
            side=Dot(side,side)<1e-12?Ortho(Unit(run)):Unit(side);
            double length=Magnitude(run);
            int count=detailed?10:4;
            if(detailed)steps=Math.Max(steps,9);
            for(int k=0;k<=steps;k++){
                double t=k/(double)steps;
                var p=a+t*run+(4*t*(1-t))*sag;
                var other=Cross(Unit(run+4*(1-2*t)*sag),side);
                int j=vertices.Count;
                for(int i=0;i<count;i++){
                    var n=Math.Cos(Tau*i/count)*side+Math.Sin(Tau*i/count)*other;
                    Add(p+radius*n,n,finish,i*radius*Tau/count,length*t);
                    if(k>0){
                        int x=j+i,y=j+(i+1)%count;
                        Quad(x-count,y-count,y,x);
                    }
                }
            }
        }
        // The face is modelled separately: an exposed fastener has a flat
        // machined cap and a visible projecting shank, also under raking light.
        void Stud(D3 p,D3 axis,double r,uint finish)
        {
            var end=p+.639*r*axis;
            Pipe(p-.116*r*axis,end,r,finish,6);
            Disc(end,axis,.992*r,finish,6);
        }
        // Octagonal milled covers, concentric lips, and protected glass.
        // x and y are orthogonal half extents. Back is ordinarily embedded.
        void Cover(D3 p,D3 x,D3 y,double corner,double depth,uint facing,uint edge)
        {
            var normal=Unit(Cross(x,y));
            var dh=depth*normal;
            var s=corner*Unit(x);var t=corner*Unit(y);
            var path=new[]{x-y+t,x+y-t,x+y-s,y-x+s,y-x-t,-1*x-y+t,-1*x-y+s,x-y-s};
            int front=Add(p+dh,normal,facing,Magnitude(x),Magnitude(y));
            var u=Unit(x);var v=Unit(y);
            for(int i=0;i<8;i++){
                var d=path[i];
                Add(p+d+dh,normal,facing,Magnitude(x)+Dot(d,u),Magnitude(y)+Dot(d,v));
                Triangle(front,front+1+i,front+1+(i+1)%8);
            }
            for(int i=0;i<8;i++){
                var a=p+path[i];var b=p+path[(i+1)%8];
                Sheet(a,b,b+dh,a+dh,edge);
            }
        }
        void WorkingLight(D3 face,D3 aim,int columns,int rows,uint lens)
        {
            var n=Unit(aim-face);
            var x=Unit(Cross(Ey,n));
            var y=Cross(n,x);
            var pivot=face-.362*n;
            var s=(.266*columns+.067)*x;
            var h=(.216*rows+.052)*y;
            Rect(pivot,s,h,.079*n,LaunchFinish.Iron);
            for(int i=0;i<columns;i++)for(int j=0;j<rows;j++){
                var p=face+.532*(i-.5*(columns-1))*x+.432*(j-.5*(rows-1))*y;
                Rect(p-.152*n,.257*x,.208*y,.134*n,LaunchFinish.Charcoal);
                SheetAt(p-.017*n,.237*x,.186*y,LaunchFinish.Silver);
                SheetAt(p,.212*x,.168*y,lens);
                SheetAt(p+.183*y+.084*n,.245*x,.106*n,LaunchFinish.Slate);
                for(int k=-1;k<=1;k+=2)SheetAt(p+.202*k*y-.108*n,.235*x,.081*n,LaunchFinish.Steel);
            }
            var foot=pivot-h-.383*Ey;
            for(int k=-1;k<=1;k+=2){
                var arm=k*s;
                Pipe(pivot+.967*arm,pivot+1.096*arm,.124,LaunchFinish.Silver,8);
                Beam(pivot+1.071*arm,foot+1.071*arm,.093,.146,x,LaunchFinish.Slate);
            }
            Pipe(foot-1.092*s,foot+1.092*s,.117,LaunchFinish.Iron,7);
            Loom(pivot+.483*s,foot+.273*s,-.301*n,.042,LaunchFinish.Black);
        }

        // The window centre is the point used by the flying light rig. The
        // yoke, cable and gasket cast real depth shadows, not painted halos.
        void OrbitLight(D3 window,D3 aim,D3 mount,uint source)
        {
            var f=Unit(aim-window);
            var x=Ortho(f);var y=Cross(f,x);
            var hub=window-.114*f;
            Tube(window-.176*f,window-.023*f,.069,.098,LaunchFinish.Steel,12,true);
            Pipe(window-.023*f,window,.102,LaunchFinish.Charcoal,16);
            Flange(window,f,.102,.074,LaunchFinish.Nickel,16);
            Disc(window+.002*f,f,.074,source,16);
            Ring(window-.015*f,f,.102,.008,LaunchFinish.Iron,16,4);
            for(int k=-1;k<=1;k+=2){
                var p=hub+k*.108*x;
                Pipe(hub,p,.035,LaunchFinish.Steel,7,true);
                Beam(p,mount+k*.046*x,.027,.043,x,LaunchFinish.Titanium);
            }
            Pipe(mount-.082*x,mount+.082*x,.041,LaunchFinish.Iron,10,true);
            Loom(window-.164*f,mount,.048*x,.008,LaunchFinish.Black);
        }
    }
}
