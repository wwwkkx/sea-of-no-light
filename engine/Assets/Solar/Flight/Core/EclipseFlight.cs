using System;
using static Wspace.Flight.PlanetGrid;

namespace Wspace.Flight
{
    public sealed partial class PlanetPilot
    {
        internal void AimSky(double heading,double pitch)
        {
            SetHeading(heading);
            Pitch=FlightMath.Clamp(pitch,-90,90);
            freeLook=IsOrbit && Pitch>-88;
            centering=false;
            wheel=0;
        }

        internal void PointAt(D3 star)
        {
            double azimuth=Math.Atan2(Dot(East,star),Dot(North,star))/Rad;
            double altitude=Math.Asin(FlightMath.Clamp(Dot(Radial,star),-1,1))/Rad;
            AimSky(azimuth,altitude);
        }
    }

    public sealed partial class FlightController
    {
        public const double ScopeFov=2.45;
        bool historical,tracking,normalPaused;
        double normalLight,wideFov,wideAngle,widePitch;
        int normalWeather;
        public bool Eclipse => historical && Global && Body==0;
        public bool Tracking => Eclipse && tracking;
        public bool EclipseFootprint => Eclipse && Planet.IsOrbit && !tracking;
        public double ObserverHeight => EclipseFootprint?Math.Max(0,Planet.Ground):SeaLevel;
        public double UniversalTime => SolarEclipse.Start+SolarEclipse.Duration*light;
        public SolarEclipse Shadow => new SolarEclipse(UniversalTime);
        public double ClockRate => (ReducedMotion?7.5:12.0)*
            (1+14*FlightMath.LogEase(110000,2800000,Global?Planet.Clearance:0));

        public void OpenEclipse(bool local)
        {
            if(!Global || Body!=0 || Composing || Eclipse)return;
            TakeControl();
            normalLight=light;
            normalPaused=Paused;
            normalWeather=planetWeather;
            historical=true;
            tracking=false;
            TourLight=false;
            // Local inspection retains the current position, aim and weather.
            // The guided observation starts before second contact in Mexico.
            Paused=local;
            if(!local)PlanetWeather=1;
            EclipseTime(local?SolarEclipse.Peak(Planet.Radial,ObserverHeight):SolarEclipse.Greatest-427);
            if(!local)ToggleScope();
            HistoryEpoch++;
        }

        internal void RestoreEclipse(bool active,bool aim)
        {
            historical=active;
            tracking=aim;
            normalLight=.5;
            normalPaused=true;
            normalWeather=planetWeather;
            wideFov=61;
            wideAngle=Planet.Heading;
            widePitch=Planet.IsOrbit?-90:5;
        }

        public void EclipseTime(double seconds)
        {
            if(!Eclipse || !FlightMath.Finite(seconds))return;
            light=FlightMath.Unit((seconds-SolarEclipse.Start)/SolarEclipse.Duration);
            UpdateScope();
            HistoryEpoch++;
        }

        public void LeaveEclipse()
        {
            if(!Eclipse)return;
            EndPhoto();
            Wide();
            historical=false;
            light=normalLight;
            Paused=normalPaused;
            PlanetWeather=normalWeather;
            HistoryEpoch++;
        }

        void UpdateScope()
        {
            if(!Tracking || Composing)return;
            var sight=Shadow.At(Planet.Radial,SeaLevel);
            if(sight.Altitude<-.7){Wide();return;}
            Planet.PointAt(sight.Sun);
            UpdatePlanetPose(false);
        }

        public bool ToggleScope()
        {
            if(!Eclipse || Composing)return false;
            if(Tracking || pose.Fov<25){Wide();return true;}
            if(Shadow.At(Planet.Radial,SeaLevel).Altitude<0)return false;
            TakeControl();
            wideFov=pose.Fov;
            wideAngle=Planet.Heading;
            widePitch=Planet.Pitch;
            tracking=true;
            pose.Roll=0;
            pose.Fov=ScopeFov;
            UpdateScope();
            HistoryEpoch++;
            return true;
        }

        void Wide()
        {
            if(!Eclipse || (!tracking && pose.Fov>=25))return;
            tracking=false;
            Planet.AimSky(wideAngle,widePitch);
            pose.Fov=wideFov>=25?wideFov:61;
            pose.Roll=0;
            UpdatePlanetPose(false);
            HistoryEpoch++;
        }

        void SkyClock(double dt)
        {
            if(!Eclipse)return;
            light=Math.Min(1,light+ClockRate*dt/SolarEclipse.Duration);
            UpdateScope();
        }
    }
}
