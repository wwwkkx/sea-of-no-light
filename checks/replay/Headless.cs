// Bind the production solvers to just the geometric quantities they use.
// These definitions are shared with LaunchProgram, LaunchMesh, LaunchMount,
// LaunchOdyssey and PlanetPilot, independent of Unity's rendering types.
using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
namespace Wspace.Flight
{
    internal static class PlanetPilot
    {
        internal static D3 Direction(double latitude,double longitude)
        {
            // Only called for the fixed latitude and longitude in LaunchProgram.
            double h=Math.Cos(latitude*Rad),lon=longitude*Rad;
            return new D3(h*Math.Sin(lon),Math.Sin(latitude*Rad),-h*Math.Cos(lon));
        }
    }
}
namespace Wspace
{
    internal static class LaunchProgram
    {
        public const double Latitude=38.647, Longitude=102.27832, Datum=1440.5;
    }
    internal static class LaunchMesh
    {
        internal const double CellSpan=3.796, CellRoot=.653;
        internal const int DelugePorts=24;
        internal static D3 RadiusAt(double a)=>new D3(Math.Cos(a),0,-Math.Sin(a));
        internal static D3 Tangent(double a)=>new D3(-Math.Sin(a),0,-Math.Cos(a));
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
    }
}
