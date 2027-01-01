using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Wspace;
using Wspace.Flight;
using Wspace.Planets;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Sol.Film
{
    // Replay outside the renderer. Only the telemetry fields recorded by
    // Unity are directly comparable. All rig and joint distances are from
    // this reconstruction, not estimates extracted from the final pixels.
    public static class ExposureMotion
    {
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static string N(double x)
        {
            if(!double.IsFinite(x))throw new InvalidDataException("Nonfinite shutter state");
            return x.ToString("R",Inv);
        }
        public static void Run(string maps,string plan,string export,bool portCamera=false,bool adapterCamera=false)
        {
            using var archive=new PlanetArchive(maps,0);
            using var surface=new PlanetSurface(archive);
            var pilot=new FlightController();
            var program=pilot.Launch;
            var center=PlanetPilot.Direction(LaunchProgram.Latitude,LaunchProgram.Longitude);
            surface.Prime(center,true);
            surface.CaptureAt(center);
            double Terrain(int body,double lat,double lon)=>
                LaunchProgram.TerrainFloor(body,lat,lon,surface.Elevation(body,lat,lon));
            pilot.OpenPlanet(program.PadView,Terrain);
            program.Begin(true);
            if(adapterCamera){AdapterView.Measure(pilot,export);return;}
            if(portCamera){RigGeometry.Measure(pilot,plan,export);return;}
            using var output=new StreamWriter(new FileStream(export,FileMode.CreateNew));
            output.WriteLine("shot,index,planet,altitude_m,clock_s,cx,cy,cz,x,y,z,sx,sy,sz,rx,ry,rz,stage_gap_m,up_m,weight_t,pressure_Pa");
            double last=-1;
            foreach(string line in File.ReadLines(plan)){
                var parts=line.Split(',');
                int shot=int.Parse(parts[0],Inv);
                double second=double.Parse(parts[2],Inv);
                if(!(second>last))throw new InvalidDataException("Time inversion");
                last=second;
                var prefix=parts[0]+","+parts[1]+",";
                if(shot>=13){
                    if(shot>=14 && shot<=17){
                        bool jove=shot<=15;
                        var leg=jove?AssistData.Jupiter:AssistData.Uranus;
                        var cues=TransitTiming.Cuts;
                        int index=shot-13;
                        float u=(float)((second-cues[index])/(cues[index+1]-cues[index]));
                        if(u<0 || u>1)throw new InvalidDataException("Flight boundary");
                        double clock=TransitTiming.Offset(index,u);
                        leg.At(clock,out D3 pos,out D3 vel);
                        output.WriteLine(prefix+(jove?"4,":"6,")+N(1000*(Magnitude(pos)-leg.Radius))+","+N(clock));
                    }
                    else output.WriteLine(prefix+"-1,0");
                    continue;
                }
                var cuts=LaunchProgram.CameraCues;
                if(second<cuts[shot] || second>=cuts[shot+1])throw new InvalidDataException("Launch boundary");
                program.Seek(second);
                var s=program.Current;
                var f=pilot.Frame;
                if(!(f.Height>=1.999))throw new InvalidDataException("Camera crossed terrain");
                var eye=(f.Radius+f.Height)*f.Radial;
                var craft=s.Craft.P;
                var origin=s.Stack.P;
                var rig=s.Stack.ToLocal(eye-origin);
                double stageGap=shot==6?Magnitude(s.Booster.P-origin):0;
                var values=new[]{s.Altitude,s.Time,eye.X,eye.Y,eye.Z,craft.X,craft.Y,craft.Z,
                    origin.X,origin.Y,origin.Z,rig.X,rig.Y,rig.Z,stageGap,f.Height,s.Mass,s.Pressure};
                output.WriteLine(prefix+"0,"+string.Join(",",values.Select(N)));
            }
        }
    }
}
