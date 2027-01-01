using System;
using System.Globalization;
using System.IO;

namespace AresW
{
    using Wspace;
    public static class PortTrack
    {
        // This recorder is intentionally separate from the Unity-facing program.
        // Only a gap between sequential edit cuts is eligible for the insert.
        public static void Export(string path)
        {
            var sim=new LaunchTrajectory();
            using var w=new StreamWriter(File.Open(path,FileMode.CreateNew));
            w.WriteLine("t,X_m,Y_m,Z_m,h_m,v_ms,ax,ay,az,bx,by,bz,cx,cy,cz");
            for(int n=0;n<317*24;n++){
                double t=200+(n+.5)/24.0;
                var s=sim.At(t);
                var f=s.Craft;
                var p=f.P;
                w.WriteLine(string.Join(",",Array.ConvertAll(new[]{t,p.X,p.Y,p.Z,s.Altitude,s.InertialSpeed,
                    f.X.X,f.X.Y,f.X.Z,f.Y.X,f.Y.Y,f.Y.Z,f.Z.X,f.Z.Y,f.Z.Z},x=>x.ToString("R",CultureInfo.InvariantCulture))));
            }
        }
    }
}
