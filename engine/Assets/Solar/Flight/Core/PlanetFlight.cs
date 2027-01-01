using System;
using System.Globalization;
using static Wspace.Flight.PlanetGrid;

namespace Wspace.Flight
{
    // Geographic inputs are always degrees east and clearance above local terrain.
    public struct PlanetView
    {
        public int Body;
        public double Latitude,Longitude,Clearance,Heading,Pitch,Fov;
        public PlanetView(int body,double latitude,double longitude,double clearance,double heading,double pitch,double fov=61)
        {
            Body=body; Latitude=latitude; Longitude=longitude; Clearance=clearance; Heading=heading; Pitch=pitch; Fov=fov;
        }
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,"{0},{1:R},{2:R},{3:R},{4:R},{5:R}",
                Body,Latitude,Longitude,Clearance,Heading,Pitch)+(Fov==61?"":","+Fov.ToString("R",CultureInfo.InvariantCulture));
        }
        public static bool TryRead(string input,out PlanetView pose)
        {
            pose=default;
            if(string.IsNullOrWhiteSpace(input) || input.Length>256)return false;
            var s=input.Split(',');
            if(s.Length!=6 && s.Length!=7)return false;
            double[] v=new double[7];
            v[6]=61;
            for(int j=0;j<s.Length;j++)
                if(!double.TryParse(s[j],NumberStyles.Float,CultureInfo.InvariantCulture,out v[j]) || !FlightMath.Finite(v[j]))return false;
            if(v[0]<0 || v[0]>=Celestial.Bodies || v[0]!=Math.Floor(v[0]) || !Celestial.Geographic((int)v[0]) ||
                Math.Abs(v[1])>90 || Math.Abs(v[2])>360 || v[3]<PlanetPilot.Lowest((int)v[0]) ||
                v[3]>40*Celestial.Radius((int)v[0]) || Math.Abs(v[4])>360 || Math.Abs(v[5])>90 || v[6]<25 || v[6]>110)return false;
            pose=new PlanetView((int)v[0],v[1],v[2],v[3],v[4],v[5],v[6]);
            return true;
        }
    }

    public sealed partial class FlightController
    {
        public PlanetPilot Planet { get; private set; }
        public bool Global => Planet!=null;
        // 0 carries the regional weather, 1 opens the sky and 2 thickens
        // water clouds or Martian dust. The authored tour has its own sky.
        // Each world retains its atmosphere or stellar exposure while visiting
        // another. A command-line weather choice follows the first world opened.
        readonly int[] weatherByBody=new int[Celestial.Bodies];
        int weatherOwner=-1;
        int planetWeather;
        public int PlanetWeather
        {
            get => planetWeather;
            set{
                if(value<0 || value>2)throw new ArgumentOutOfRangeException(nameof(value));
                if(planetWeather!=value && Global)InvalidateHistory();
                planetWeather=value;
            }
        }
        public double SeaLevel => Global ? Planet.Altitude : pose.H;
        D3 patchE,patchN,patchU,tangentE,tangentN;
        int patchNumber;
        bool towardOrbit;

        public PlanetView GeographicView
        {
            get {
                if(!Global)throw new InvalidOperationException("No geographic camera.");
                double offset=Composing?FlightMath.Wrap(pose.Yaw-photoEntry.Yaw):0;
                double clearance=FlightMath.Clamp(Planet.Clearance,PlanetPilot.MinimumClearance,40*Celestial.Radius(body));
                return new PlanetView(body,Planet.Latitude,Planet.Longitude,clearance,
                    FlightMath.Wrap(Planet.Heading+offset),pose.Pitch,pose.Fov);
            }
        }

        public void OpenPlanet(PlanetView target,Func<int,double,double,double> elevation)
        {
            if(!Celestial.Geographic(target.Body))throw new ArgumentOutOfRangeException(nameof(target));
            LeaveEclipse();
            var pilot=new PlanetPilot(elevation);
            pilot.Set(target.Body,target.Latitude,target.Longitude,target.Clearance,target.Heading,target.Pitch);
            TakeControl();
            if(weatherOwner>=0 && weatherOwner!=target.Body){
                weatherByBody[weatherOwner]=planetWeather;
                planetWeather=weatherByBody[target.Body];
            }
            weatherOwner=target.Body;
            Planet=pilot;
            body=target.Body;
            Paused=TourLight=false;
            towardOrbit=false;
            light=.5;
            time=tourTime=0;
            pose=new Pose{ Fov=target.Fov };
            queued=-1; previous=mode; morph=1;
            HistoryEpoch++;
            UpdatePlanetPose(true);
        }

        public void PlanetPose(PlanetView value,double seconds,double bank=0)
        {
            if(!Global || value.Body!=body)throw new InvalidOperationException("Open a planet before setting its view.");
            Planet.Set(body,value.Latitude,value.Longitude,value.Clearance,value.Heading,value.Pitch);
            pose.Fov=value.Fov;
            pose.Roll=bank;
            time=tourTime=seconds;
            UpdatePlanetPose(false);
        }

        void UpdatePlanetPose(bool force)
        {
            // Keep one fixed tangent chart while flying. Only its horizontal
            // origin is rebased, never the underlying geographic detail. The
            // rebase carries the heading so crossing a pole is continuous.
            D3 r=Planet.Radial;
            double radius=Celestial.Radius(body);
            double d=Dot(r,patchU);
            if(force || d<.99983){
                patchU=r;
                patchE=force || d<.98 ? Planet.East : Unit(tangentE-Dot(tangentE,r)*r);
                patchN=Cross(patchE,patchU);
                patchNumber++;
                d=1;
            }
            tangentE=Unit(patchE-Dot(patchE,r)*r);
            tangentN=Cross(tangentE,r);
            double yaw=Planet.Heading*FlightMath.Rad;
            D3 forward=Math.Sin(yaw)*Planet.East+Math.Cos(yaw)*Planet.North;
            pose.X=Dot(r,patchE)*radius/d;
            pose.Z=Dot(r,patchN)*radius/d;
            pose.H=Planet.Clearance;
            pose.Yaw=Math.Atan2(Dot(forward,tangentE),Dot(forward,tangentN))/FlightMath.Rad;
            pose.Pitch=Planet.Pitch;
        }

        FlightFrame PlanetFrame(FlightFrame f)
        {
            if(!Global)return f;
            f.Geographic=true;
            f.East=tangentE; f.North=tangentN; f.Radial=Planet.Radial;
            f.PatchE=patchE; f.PatchN=patchN; f.PatchU=patchU;
            f.PatchNumber=patchNumber;
            f.Ground=Planet.Ground;
            if(body==2){
                double altitude=f.Height+f.Ground;
                f.Cloud=FlightMath.Smooth(42500,49500,altitude)*(1-FlightMath.Smooth(66500,73500,altitude));
            }
            f.Radius+=f.Ground;
            return f;
        }

        void ApproachPlanet(bool up)
        {
            EndPhoto();
            Wide();
            cruise=null;
            Paused=false;
            if(Planet.IsTransit && up==towardOrbit){
                Planet.Step(0,new PilotInput{Takeover=true});
                return;
            }
            towardOrbit=up;
            double target=up ? Celestial.SurveyOrbit(body) : Celestial.GlideHeight(body);
            double amount=Math.Abs(Math.Log(target/Math.Max(2,Planet.Clearance)));
            // A low-altitude return should visibly lift off within the first
            // second. Leave a longer view of the air column on the way down.
            double seconds=up ? FlightMath.Clamp(.86+amount*.925,1.67,15.4)
                              : FlightMath.Clamp(1.11+amount*1.09,1.87,18.1);
            Planet.Approach(target,seconds*(ReducedMotion?1.55:1),lockNadir:true);
        }

        public void LeavePlanet()
        {
            if(!Global)return;
            LeaveEclipse();
            Planet=null;
            Select(body);
        }
    }
}
