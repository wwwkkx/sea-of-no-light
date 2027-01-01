using System;
using System.Globalization;
using System.IO;
using Wspace;

namespace AresW
{
    public static class SteamInlet
    {
        public static void Export(string file){
            var path=new LaunchTrajectory();
            using var f=new StreamWriter(new FileStream(file,FileMode.CreateNew));
            f.WriteLine("t,feed,boil,retained,impulse,h,gas,vesselT,exhaust,duty");
            for(int k=-4*80;k<=20*80;k++){
                double t=k/80.0;
                var s=path.At(t);
                var a=path.Loads(t);
                double clear=Math.Max(0,s.Altitude-LaunchProgram.Datum-LaunchTrajectory.StackMount);
                double gas=s.Throttle*3600*1000/LaunchTrajectory.PowerDuration;
                double cover=8.06/(8.06+.137*clear);
                double capture=cover*cover*(1-LaunchMath.Smooth(104,227,clear));
                f.WriteLine(FormattableString.Invariant($"{t:R},{a.Feed:R},{a.Evaporation:R},{a.Condensate:R},{a.Impulse:R},{clear:R},{gas:R},{a.Nose:R},{capture:R},{s.Throttle:R}"));
            }
            var cuts=LaunchProgram.CameraCues;
            double highest=0;
            for(int i=0;i+1<cuts.Length;i++){
                double a=LaunchProgram.MissionTime(cuts[i]);
                double rate=(LaunchProgram.MissionTime(cuts[i+1]-.0000001)-a)/(cuts[i+1]-cuts[i]-.0000001);
                if(rate>1.00000001 || rate<=0)throw new Exception("Out of range");
                highest=Math.Max(rate,highest);
                Console.WriteLine($"Take {i:D2}, mission {a:F4} s, speed {rate:F5}");
            }
            Console.WriteLine($"Largest time derivative in launch segment {highest:F8}.");
        }
    }
}
