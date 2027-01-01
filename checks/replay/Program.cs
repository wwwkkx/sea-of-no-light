// A CPU-only driver for selected production equations. It needs no Unity packages.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Wspace.Flight;
using static Wspace.LaunchMath;
namespace Wspace
{
    internal static class Program
    {
        static readonly LaunchTrajectory FlightPath = new LaunchTrajectory();
        const double Missing=double.NaN;
        static double[] Compute(string phase,double t,double radius=0)
        {
            if(phase=="jupiter" || phase=="uranus")
            {
                var p=phase=="jupiter"?AssistData.Jupiter:AssistData.Uranus;
                p.At(t,out D3 r,out D3 v);
                double d=Magnitude(r);
                return new[]{d-p.Radius,Magnitude(v),Magnitude(v+p.Velocity),1000*p.Mu/(d*d)};
            }
            if(phase=="bridge")
            {
                double arc=t*TidalResponse.ProperRate;
                var ship=Ellis.Mission(arc);
                var mode=TidalResponse.At(arc);
                TidalResponse.EllisGradients(ship.L,ship.Impact,TidalResponse.Bank(arc)*Rad,
                    out _,out double cross,out double stretch);
                double span=ArrayLoad.Root+ArrayLoad.Beam;
                return new[]{ship.L,1000*mode.Bow,span*Math.Sqrt(cross*cross+stretch*stretch),span*Math.Abs(cross)};
            }
            if(phase=="kerr")
            {
                // The emission radius is an input from the separate null-ray solution.
                double eigenvalue=TidalResponse.KerrStretch(radius);
                // The plunge record uses the full, 36.126 m tip-to-tip baseline.
                // During the crossing, loads are measured from the hub to one tip.
                const double fullSpanMetres=36.126;
                return new[]{Missing,Missing,1e6*eigenvalue*fullSpanMetres,1e6*ArrayLoad.Bound(eigenvalue)};
            }
            var s=FlightPath.At(t);
            if(phase=="pad")
            {
                var a=FlightPath.Loads(t);
                return new[]{100*s.Throttle,a.Feed/1000,a.Evaporation,a.Deflector-273.15,LaunchTrajectory.CradleNewtons(t)/1e6};
            }
            if(phase=="climb")
            {
                return new[]{s.Altitude/1000,s.AirSpeed,s.Pressure/1000,FlightPath.Loads(t).Nose-273.15,s.Mass};
            }
            if(phase=="orbit")
                return new[]{s.Altitude/1000,s.InertialSpeed/1000,s.Throttle2*100,s.Acceleration,s.Mass};
            if(phase=="transfer")
                return new[]{s.Altitude/1000,s.InertialSpeed/1000,s.Throttle3*100,s.Arrays.Skew/Rad,s.Mass};
            throw new ArgumentException("Unknown phase "+phase);
        }
        static int Verify(TextReader data)
        {
            var errors=new Dictionary<string,double[]>();
            int frames=0,values=0,errorsOverLimit=0;
            string line;
            while((line=data.ReadLine())!=null)
            {
                if(string.IsNullOrWhiteSpace(line)||line.StartsWith("phase,")) continue;
                var cells=line.Trim().Split(',');
                string key=cells[0]; double clock=double.Parse(cells[2]);
                var calc=Compute(key,clock,key=="kerr"?double.Parse(cells[3]):0);
                if(!errors.TryGetValue(key,out var worst))errors[key]=worst=new double[calc.Length];
                for(int k=0;k<calc.Length;k++)
                {
                    if(cells[k+3].Length==0 || double.IsNaN(calc[k])) continue;
                    double error=Math.Abs(calc[k]-double.Parse(cells[k+3]));
                    if(double.IsNaN(error)||double.IsInfinity(error))throw new InvalidDataException(line);
                    // Mission clocks and fields are rounded to six decimal places in the record.
                    double allowed=(key=="jupiter"||key=="uranus")?(k==0?1e-5:1e-6):1e-3;
                    if(error>allowed){if(errorsOverLimit++<5)Console.Error.WriteLine($"{key} frame {cells[1]}, field {k+1} differs by {error:G4}");}
                    worst[k]=Math.Max(worst[k],error);values++;
                }
                frames++;
            }
            Console.WriteLine("Maximum absolute differences in the displayed units");
            foreach(var item in errors)Console.WriteLine(item.Key+"   "+string.Join(" ",Array.ConvertAll(item.Value,v=>v.ToString("G5"))));
            Console.WriteLine($"{frames} frames checked, {values} scalar comparisons.");
            if(errorsOverLimit!=0||frames!=4841||values!=18310||errors.Count!=8)return 1;
            Console.WriteLine("All checked samples agree within the documented rounding tolerances.");return 0;
        }
        static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            if(args.Length==1&&args[0]=="--verify")return Verify(Console.In);
            if(args.Length>=2)
            {
                var sample=Compute(args[0],double.Parse(args[1]),args.Length>2?double.Parse(args[2]):0);
                Console.WriteLine(string.Join(",",Array.ConvertAll(sample,v=>v.ToString("G12"))));return 0;
            }
            var a=Compute("climb",8.520833);
            Console.WriteLine($"T+8.52 s   altitude {a[0]:F4} km   airspeed {a[1]:F2} m/s");
            foreach(var p in new[]{AssistData.Jupiter,AssistData.Uranus})
                Console.WriteLine($"Flyby   periapsis altitude {p.Periapsis-p.Radius:F2} km   turn {p.Bend/Rad:F3} deg");
            var b=Compute("bridge",19.038236);
            Console.WriteLine($"Ellis model   tip deflection {b[1]:F3} mm   proper distance {b[0]:F4} throat radii");
            return 0;
        }
    }
}
