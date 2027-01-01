using System;

namespace Wspace.Flight
{
    // Quadratically warped cube. Right-handed geographic directions are expressed
    // in a Unity tangent basis at render time. Faces are continuous at both poles.
    public static class PlanetGrid
    {
        public const int Core=480, Apron=4, Edge=Core+2*Apron;
        public const int Pixels=Edge*Edge, Stride=4*Pixels;
        public static int Tiles(int body) => body==0 ? 90 : 24;
        public static int ParentTiles(int body) => body==0 ? 15 : 6;
        public static int Start(int body, bool parent) => parent ? 0 : 6*ParentTiles(body)*ParentTiles(body);
        public static int Count(int body) => Start(body,false)+6*Tiles(body)*Tiles(body);
        public static int Id(int body, bool parent,int face,int x,int y)
        {
            int n=parent?ParentTiles(body):Tiles(body);
            return Start(body,parent)+(face*n+y)*n+x;
        }

        public static readonly D3[] Normal={new D3(0,0,-1),new D3(1,0,0),new D3(0,0,1),
            new D3(-1,0,0),new D3(0,1,0),new D3(0,-1,0)};
        public static readonly D3[] Right={new D3(1,0,0),new D3(0,0,1),new D3(-1,0,0),
            new D3(0,0,-1),new D3(1,0,0),new D3(1,0,0)};
        public static readonly D3[] Down={new D3(0,-1,0),new D3(0,-1,0),new D3(0,-1,0),
            new D3(0,-1,0),new D3(0,0,-1),new D3(0,0,1)};
        public static double Dot(D3 a,D3 b) => a.X*b.X+a.Y*b.Y+a.Z*b.Z;
        public static D3 Unit(D3 a) => (1/Math.Sqrt(Dot(a,a)))*a;
        public static D3 Cross(D3 a,D3 b) => new D3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        static double Warp(double t) => t*(.75+.25*Math.Abs(t));
        static double Inv(double q) => .5+q/(.75+Math.Sqrt(.5625+Math.Abs(q)));

        public static D3 Direction(int face,double u,double v)
        {
            return Unit(Normal[face]+Warp(2*u-1)*Right[face]+Warp(2*v-1)*Down[face]);
        }

        public static int Face(D3 p)
        {
            double x=Math.Abs(p.X),y=Math.Abs(p.Y),z=Math.Abs(p.Z);
            if(z>=x && z>=y)return p.Z<0?0:2;
            if(x>=y)return p.X>0?1:3;
            return p.Y>0?4:5;
        }

        public static void Project(D3 p,int face,out double u,out double v)
        {
            double d=1/Dot(p,Normal[face]);
            u=Inv(Dot(p,Right[face])*d); v=Inv(Dot(p,Down[face])*d);
        }

        // x and y are pixel-centre coordinates in the selected page, including apron.
        public static int Address(int body,bool parent,D3 p,out double x,out double y)
        {
            int face=Face(p);
            Project(p,face,out double u,out double v);
            int n=parent ? ParentTiles(body):Tiles(body);
            u=FlightMath.Unit(u)*n; v=FlightMath.Unit(v)*n;
            int ix=Math.Min((int)u,n-1),iy=Math.Min((int)v,n-1);
            x=Apron-.5+(u-ix)*Core;
            y=Apron-.5+(v-iy)*Core;
            return Id(body,parent,face,ix,iy);
        }
    }
}
