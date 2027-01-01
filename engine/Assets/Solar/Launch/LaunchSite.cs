using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.Flight.PlanetGrid;

namespace Wspace
{
    // Civil layout shared by camera terrain clearance and the mesh builder.
    // Local X east, Y up, Z north. Everything here is fictitious.
    internal static partial class LaunchSite
    {
        internal const double East=472,North=349,Skirt=42,GantryX=22.3,GantryZ=3.4;
        internal const double Trench=15*Rad;
        internal static readonly double[] FeedLevels={30.616,76.28,105.74};
        internal readonly struct Block
        {
            internal readonly double X,Z,W,H,D;
            internal Block(double x,double z,double w,double h,double d)
            { X=x;Z=z;W=w;H=h;D=d; }
            internal double Top(double x,double z)
            {
                double distance=Math.Max(Math.Abs(x-X)-W*.5,Math.Abs(z-Z)-D*.5);
                double margin=Clamp(H*.15,1.7,Math.Min(12,Math.Max(2.2,Math.Min(W,D)*.429)));
                return distance<.45+margin ? (H+.45)*(1-Smooth(.45,.45+margin,distance)) : 0;
            }
        }
        internal static readonly Block
            Assembly=new Block(-244,-24,104,136,100),
            Operations=new Block(-248,-163,112,24,64),
            Infirmary=new Block(-388,-166,65,13,65),
            Response=new Block(-390,-61,62,11,40),
            Crew=new Block(-390,32,68,15,61),
            Testing=new Block(-252,164,99,18,68),
            Integration=new Block(-386,163,76,28,83),
            Admin=new Block(-250,-270,107,13,48),
            Staff=new Block(-389,-271,75,17,54),
            Data=new Block(-252,271,108,14,52),
            Warehouse=new Block(-388,270,68,12,51),
            MotorPool=new Block(68,-272,110,12,54),
            FreshWater=new Block(-7,169,49,12,41),
            Electrical=new Block(362,264,111,16,61),
            Compressor=new Block(360,61,97,12,43),
            Hydrogen=new Block(379,-269,83,14,46),
            Security=new Block(-166,-330,9,4,16),
            Gate=new Block(-145,-330,36,7.5,13);
        static readonly Block[] solids={
            Assembly,Operations,Infirmary,Response,Crew,Testing,Integration,Admin,Staff,
            Data,Warehouse,MotorPool,FreshWater,Electrical,Compressor,Hydrogen,Security,Gate,
            // Occupied roofs and the overhead link, separate from the
            // main footprints so a low approach still works at the doors.
            new Block(-354,332,9,7,13),
            new Block(-248,-163,62,30,27), new Block(-383,99,6,10.5,75.42),
            new Block(-252,164,27,40.2,27), new Block(-349,-166,12.4,5,25.7),
            new Block(-390,33,45,19.9,19),new Block(-270,264,18,25,16),
            new Block(23,-149,42.3,8.1,22.7), new Block(85,-181,40,11,23),
            new Block(59,163,37,15,37),new Block(108,163,37,15,37),
            new Block(GantryX,GantryZ,13.9,150.4,14.1),
            new Block(0,0,18.7,18.52,18.7),new Block(0,0,10.38,137.34,10.38),
            new Block(-62,165,23.7,56.8,23.7),new Block(374,-41,47,46,49),
            new Block(366,161,96,8,78),new Block(378,-158,91,18,68)
        };
        internal static readonly D3[] Masts={V(-76,158,-26),V(67,158,-66),V(9,158,83)};
        internal static readonly D3[] Spheres={
            V(201,17.6,-168),V(254,17.6,-168),
            V(198,19.6,24),V(256,19.6,24),V(225,17.6,-43)
        };
        internal static double Floor(double lat,double lon,double terrain)
        {
            var p=LaunchTrajectory.Pad;
            var n=PlanetPilot.Direction(lat,lon);
            var dt=1/Dot(n,p.Y);
            var d=(dt*(LaunchTrajectory.EarthRadius+LaunchProgram.Datum))*n-p.P;
            double x=Dot(d,p.X),z=Dot(d,p.Z);
            double edge=Math.Max(Math.Abs(x)-East,Math.Abs(z)-North);
            double approach=edge>-.5?RoadFloor(x,z):-1e6;
            if(edge>=Skirt && approach<-100)return terrain;
            double floor=.27;
            if(edge>0)floor-=16*edge/Skirt;
            else{
                foreach(var obj in solids)floor=Math.Max(floor,obj.Top(x,z));
                foreach(var a in Spheres){
                    double q=(x-a.X)*(x-a.X)+(z-a.Z)*(z-a.Z);
                    double r=a.Y-2.48;
                    if(q<(r+4)*(r+4))
                        floor=Math.Max(floor,(a.Y+Math.Sqrt(Math.Max(0,r*r-q)))*
                            (1-Smooth(r,r+4,Math.Sqrt(q))));
                }
                foreach(var mast in Masts){
                    double r=Math.Sqrt((x-mast.X)*(x-mast.X)+(z-mast.Z)*(z-mast.Z));
                    if(r<8)floor=Math.Max(floor,mast.Y*(1-Smooth(1.7,8,r)));
                }
            }
            floor=Math.Max(floor,approach);
            return Math.Max(terrain,dt*(LaunchTrajectory.EarthRadius+LaunchProgram.Datum+floor)-LaunchTrajectory.EarthRadius);
        }
    }
}
