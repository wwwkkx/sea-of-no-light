using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Wspace.Flight
{
    // Kept outside the portable flight folder so existing headless flight
    // tools need no launch assets or renderer references.
    public sealed partial class FlightController
    {
        LaunchProgram launchProgram;
        public LaunchProgram Launch=>launchProgram??(launchProgram=new LaunchProgram(this));
        internal void LaunchPose(PlanetView p,double seconds,double bank)
        {
            PlanetPose(p,seconds);
            pose.Roll=bank;
        }
    }
}

namespace Wspace
{
    // UTC offsets below refer to the simulated flight, not screen duration.
    // The film cursor is independent of the player frame rate and may seek.
    public sealed partial class LaunchProgram
    {
        public const double Latitude=38.647,Longitude=102.27832,Datum=1440.5,Duration=82.5;
        // Last earthbound pose in the camera's own x/y/z axes, in metres.
        // Verify-AresW reprojects the rig at the cut and checks all four
        // vectors. The next shot inherits the perspective of the entire hull.
        internal const double MatchFoV=36;
        internal static readonly LaunchBasis DepartureMatch=new LaunchBasis(
            V(-13.7959989,-6.2002677,86.8805335),
            V(-.2364649,-.8714488,.4297224),
            V(-.9708669,.2295529,-.0687241),
            V(-.0387545,-.4334541,-.9003419));
        /// <summary>Latitude and east longitude in degrees. Heights are metres above mean radius.</summary>
        public static double TerrainFloor(int body,double latitude,double longitude,double terrain)
        {
            if(body!=0 || Math.Abs(latitude-Latitude)>.0125 || Math.Abs(longitude-Longitude)>.032)
                return terrain;
            return LaunchSite.Floor(latitude,longitude,terrain);
        }

        public bool Active {get;private set;}
        public bool Firing {get;private set;}
        public bool Inspecting {get;private set;}
        public double Seconds {get;private set;}
        internal double FocusMetres {get;private set;}
        internal double LensStop {get;private set;}
        public double FlightSeconds=>state.Time;
        public bool InOrbit=>Firing && FlightSeconds>=LaunchTrajectory.Cutoff;
        public double Altitude=>state.Altitude;
        public double Speed=>state.InertialSpeed;
        public double DynamicPressure=>state.Pressure;
        public double StackTonnes=>state.Mass;
        public double SolarFraction=>state.Deploy;
        public int Shot {get;private set;}
        readonly FlightController pilot;
        LaunchTrajectory path;
        LaunchState state;
        PlanetPilot anchor;
        internal LaunchState Current=>Active && pilot.Planet==anchor ? state : LaunchTrajectory.Waiting;

        internal LaunchProgram(FlightController flight)
        {
            pilot=flight;
            state=LaunchTrajectory.Waiting;
            Shot=-1;
        }

        public PlanetView PadView
        {
            get {
                var site=LaunchTrajectory.Pad;
                var pos=site.At(-236,85,-237);
                var aim=site.At(-3,68,0);
                return Sight(pos,aim,36,false);
            }
        }

        static readonly double[] Cuts={0,5.8,9.4,12,20,25.5,31,36,39.7,44,48,52.65,56,60,68,71.34,72.15,73.6,Duration};
        static readonly double[] Times={-12,-6.2,-2.6,0,11,33,86,166,171,196,202,484,521,528,552,10795,10800,10803,LaunchTrajectory.LastOrbit};
        // Photographed time is affine inside a take. Orbital waits and
        // burns change epoch only at a cut. Slow motion is sampled from the
        // dynamics at its own times; no duplicated frames or optical flow.
        internal static readonly double[] FirstInstant={
            -12,-6.20833333333,-1.875,0.625,8.5,110.62,164.9,195.12,517.15,
            523.16,533.92,542.86,10776.25,10794.41,10796.88,10799.32,11126.36};
        internal static readonly double[] CameraRate={1,1,1,1,1,1,0.91,0.71,1,0.74,1,1,1,0.5,1,1,1};

        internal static int Cut(double second)
        {
            int n=0;
            while(n+2<Cuts.Length && second>=Cuts[n+1])n++;
            return n;
        }
        public static double MissionTime(double second)
        {
            double s=Clamp(second,0,Duration);
            int j=CameraCut(s);
            return FirstInstant[j]+(s-CameraCues[j])*CameraRate[j];
        }

        public void Begin(bool fire)
        {
            if(!pilot.Global || pilot.Body!=0){Stop();return;}
            pilot.TakeControl();
            pilot.Paused=false;
            anchor=pilot.Planet;
            Active=true;
            Firing=fire;
            Watch=Telemetry=false;SiteCamera=0;tempo=3;
            Inspecting=false;
            Shot=-1;
            Seconds=0;
            if(fire)Seek(0);
            else {
                state=LaunchTrajectory.Waiting;
                SiteView(0);
            }
        }
        public void Stop()
        {
            if(Inspecting)pilot.Paused=false;
            Active=Firing=Inspecting=Watch=Telemetry=false;
            Shot=-1;
            anchor=null;
            state=LaunchTrajectory.Waiting;
            Seconds=0;
        }
        public void Tick(double dt,bool manualTakeover)
        {
            if(!Active)return;
            if(!pilot.Global || pilot.Body!=0 || pilot.Planet!=anchor ||
               pilot.Composing || pilot.IsCruising || pilot.Eclipse || pilot.Planet.IsTransit){
                Stop();return;
            }
            if(!Firing){
                var f=pilot.Frame;
                var d=(f.Radius+f.Height)*f.Radial-LaunchTrajectory.Pad.P;
                if(Dot(d,d)>15000.0*15000.0)Stop();
                return;
            }
            // Keep the frozen hardware where it was when the pilot leaves
            // the camera rail. PlanetPilot already applied the input for this
            // frame. Unpausing resumes the same moment with a history cut.
            if(manualTakeover){
                Inspecting=true;pilot.Paused=true;
                return;
            }
            if(pilot.Paused || !(dt>0) || !FlightMath.Finite(dt))return;
            Seek(Math.Min(Duration,Seconds+Math.Min(.25,dt)*PlaybackRate));
        }

        PlanetView Sight(D3 eye,D3 aim,double fov,bool surface)
        {
            var p=Unit(eye);
            double lon=Math.Atan2(p.X,-p.Z);
            double lat=Math.Atan2(p.Y,Math.Sqrt(p.X*p.X+p.Z*p.Z));
            var east=V(Math.Cos(lon),0,Math.Sin(lon));
            var north=Cross(east,p);
            var ray=aim-eye;
            double e=Dot(ray,east),n=Dot(ray,north);
            double heading=Math.Atan2(e,n)/Rad;
            double pitch=Math.Atan2(Dot(ray,p),Math.Sqrt(e*e+n*n))/Rad;
            double ground=surface?pilot.Planet.Sampler(0,lat/Rad,lon/Rad):Datum;
            if(!FlightMath.Finite(ground))ground=Datum;
            return new PlanetView(0,lat/Rad,lon/Rad,Math.Max(PlanetPilot.MinimumClearance,
                Magnitude(eye)-LaunchTrajectory.EarthRadius-ground),heading,pitch,fov);
        }

        public void Seek(double second)
        {
            if(!pilot.Global || pilot.Body!=0 || !FlightMath.Finite(second)){Stop();return;}
            if(!Active || anchor!=pilot.Planet){
                pilot.TakeControl();
                anchor=pilot.Planet;
                Shot=-1;
            }
            second=Clamp(second,0,Duration);
            int shot=Cut(second);
            int take=CameraCut(second);
            if(Inspecting || Shot<0 || (Watch?Shot!=shot:CameraCut(Seconds)!=take) ||
                Math.Abs(second-Seconds)>.22)pilot.InvalidateHistory();
            Inspecting=false;
            Active=Firing=true;
            Shot=shot;
            Seconds=second;
            if(path==null)path=new LaunchTrajectory();
            state=path.At(MissionTime(second));
            Camera(shot,take,out var eye,out var aim,out var fov,out var bank);
            pilot.LaunchPose(Sight(eye,aim,fov,true),second,bank);
        }

        internal static readonly double[] CameraCues={
            0/24.0,139/24.0,243/24.0,303/24.0,492/24.0,678/24.0,849/24.0,1017/24.0,
            1161/24.0,1269/24.0,1380/24.0,1456/24.0,1594/24.0,1658/24.0,1776/24.0,1834/24.0,1902/24.0,Duration};
        internal static int CameraCut(double seconds)
        {
            int j=0;
            while(j+2<CameraCues.Length && seconds>=CameraCues[j+1])j++;
            return j;
        }

        // Derive the bank of a bolted-on camera in the exact observer
        // tangent frame used by FlightState. Keeping yaw and elevation
        // alone lets the skin slowly rotate when the vehicle pitches.
        static double RigBank(D3 eye,D3 aim,D3 across)
        {
            var forward=Unit(aim-eye);
            var right=Unit(Cross(eye,forward));
            var up=Cross(forward,right);
            return Math.Atan2(Dot(across,up),Dot(across,right))/Rad;
        }
        internal RangeSample WeatherAt(double t)
            =>Active && path!=null ? path.Loads(t) : default;

        // Project onto the limb in the local travel plane. tan(dip) is
        // evaluated from the geometric horizon, not a hand-animated pan.
        static double HorizonSlope(double height)
        {
            double q=Math.Max(0,height)/LaunchTrajectory.EarthRadius;
            return Math.Sqrt(q*(2+q));
        }

        // Per-take light meter. The iris pull at ignition is timed from
        // mission time, never from the plume's screen coverage. Seek, render
        // shutter samples and real-time playback consequently agree.
        internal float CameraExposure
        {
            get {
                if(Watch || !Firing)return -.25f;
                double s=Seconds;
                switch(CameraCut(s)){
                    case 0:return -.90f;
                    case 1:return .09f;
                    case 2:return (float)Mix(-.28,1.97,Smooth(10.60,11.97,s));
                    case 3:return (float)Mix(-.447,-.96,Smooth(15.67,19.36,s));
                    case 4:return -1.66f;
                    case 5:return (float)Mix(-.87,-.44,Smooth(29.55,34.07,s));
                    case 6:return -.23f;
                    case 7:return (float)Mix(-.93,-1.47,Smooth(43.25,46.18,s));
                    case 8:return -1.53f;
                    case 9:return -.25f;
                    case 10:return -1.93f;
                    case 11:return -2.13f;
                    case 12:return -.61f;
                    case 13:return -.803f;
                    case 14:return -.715f;
                    case 15:return -.58f;
                    default:return -2.28f;
                }
            }
        }

        void Camera(int shot,int take,out D3 eye,out D3 aim,out double lens,out double roll)
        {
            if(Watch){DetailCamera(shot,out eye,out aim,out lens,out roll);return;}
            double seconds=Seconds;
            double t=(seconds-CameraCues[take])/(CameraCues[take+1]-CameraCues[take]);
            var pad=LaunchTrajectory.Pad;
            var vehicle=state.Stack;
            var radial=Unit(vehicle.P);
            var along=Cross(radial,vehicle.Z);
            var track=new LaunchBasis(vehicle.P,along,radial,vehicle.Z);
            var ship=state.Craft;
            roll=0;
            double response=0,lag=0;
            switch(take){
                case 0:
                    // Blue hour. A lateral move outside the south checkpoint,
                    // looking past the lit canopy. The tower barely shifts.
                    eye=pad.At(-178.18+7.106*t,2.093+.213*t,-387.49+2.373*t);
                    aim=pad.At(-57.93+6.12*t,50.81+2.315*t,0);
                    lens=28.18;
                    break;
                case 1:
                    // Platform lift at the vapour vent. Move in elevation only.
                    eye=pad.At(-14.69+.48*t,121.35-4.67*t,-13.87-1.13*t);
                    aim=pad.At(1.19+.13*t,119.98-3.19*t,-1.66);
                    lens=24.41;
                    break;
                case 2:
                    // Armoured remote camera outside the water curtain.
                    eye=pad.At(-17.82,4.61,-12.57);
                    aim=pad.At(.21,14.46,-.57);
                    lens=38.31;
                    // Delay the pressure wave by the line of sight to the bells.
                    response=2.21;
                    lag=Magnitude(eye-pad.At(0,15.1,0))/339.7;
                    break;
                case 3:
                    // Long lens fixed to a head east of the tanks. Delay the
                    // operator's pan a fraction of a second as thrust builds.
                    eye=pad.At(418.71,15.28,-478.27);
                    var delayed=path.At(Math.Max(0,state.Time-.181));
                    var h=pad.ToLocal(delayed.Stack.P-pad.P);
                    aim=pad.At(-21,h.Y+4.77-33.85*Smooth(1.1,6.66,state.Time),23);
                    lens=21.49;
                    lag=Magnitude(eye-pad.At(0,15.1,0))/339.7;
                    response=.827*Smooth(-1.55,-.71,state.Time-lag)*(1-Smooth(4.1,12.71,state.Time));
                    break;
                case 4:
                    // Fixed port camera. The vehicle's weathered skin runs
                    // out of frame at left. The launch complex shrinks far
                    // faster than the changing angle of the horizon.
                    eye=vehicle.At(-5.377,26.86,-3.24);
                    aim=vehicle.At(-33.19,-52.76,-20.58);
                    lens=52.83;
                    roll=RigBank(eye,aim,vehicle.Apply(V(-.872,0,-.497)))+6.6;
                    response=.91;
                    break;
                case 5:
                    // Distant tracking plate, fixed focal length across the
                    // shadow boundary. A small parallax drift, no chase zoom.
                    eye=track.At(412-58*t,104-62*t,-725.3-94*t);
                    aim=track.At(-34,6+12*t,0);
                    lens=15.73;
                    roll=-2.23;
                    break;
                case 6:
                    // Look aft over the collar through hot staging and keep
                    // the same lens as the rolling first stage falls away.
                    eye=vehicle.At(-6.4,10.32,-2.75);
                    aim=vehicle.At(-9.85,-23.72,-7.13);
                    roll=RigBank(eye,aim,vehicle.Apply(V(.855,0,.51)))+7.5;
                    lens=55.17;
                    // Elastomer-isolated service camera. Preserve the
                    // first impulse without aliasing high modes at 24 Hz.
                    response=.68;
                    break;
                case 7:
                    // Open the view across the separation plane, with space
                    // above and below the shroud for both shells. Track the
                    // exposed payload while the two halves fall aft.
                    aim=vehicle.At(0,43.5-2.26*t,0)+(3.57+1.2*t)*along;
                    double aft=34.09-11.29*t;
                    double port=66.13+5.36*t;
                    double drop=HorizonSlope(state.Altitude)*Math.Sqrt(aft*aft+port*port);
                    eye=aim-aft*along-port*vehicle.Z+(drop+2.34-4.22*t)*radial;
                    lens=30.51;
                    roll=-5.77;
                    break;
                case 8:
                    // Look back down the track into the last light of the
                    // west. Keep the stage just above the tangent as the
                    // angle of depression changes with insertion altitude.
                    double lead=532+225*t,offset=392+64*t;
                    double distance=Math.Sqrt(lead*lead+offset*offset);
                    double dip=HorizonSlope(state.Altitude);
                    aim=vehicle.At(0,18.41,0)+(49-86*t)*along;
                    eye=aim+lead*along-offset*vehicle.Z+distance*(dip-.042+.036*t)*radial;
                    lens=16.82;
                    roll=-10.83;
                    break;
                case 9:
                    // From a camera on the disposable adapter, the coupling
                    // hardware stays fixed and the vehicle pulls clear.
                    eye=vehicle.At(-4.63,29.82,-2.81);
                    aim=vehicle.At(.17,39.13,.72);
                    roll=RigBank(eye,aim,vehicle.Apply(V(.515,0,-.857)))-4;
                    lens=54.8;
                    break;
                case 10:
                    // A short, fixed-length view from below the root. The
                    // drive pivot, the staggered hinge pins and the first bank
                    // of cover glass share a single focus pull.
                    eye=ship.At(4.914+.25*t,1.791-.07*t,3.286-.176*t);
                    aim=ship.At(3.052+.772*t,2.883+.081*t,.561);
                    roll=RigBank(eye,aim,ship.X)-13.78;
                    lens=29.028;
                    break;
                case 11:
                    aim=ship.P-1.17*(1-t)*along+(1.23-2.31*t)*radial;
                    eye=ship.P+(-18.57+6.24*t)*along+(18.13-3.44*t)*radial+
                        (49.48+4.21*t)*vehicle.Z;
                    lens=38.91;
                    roll=7.86;
                    break;
                case 12:
                    // Final metres of the transfer module on approach.
                    eye=ship.At(-14.87+.7*t,-10.41,16.16);
                    aim=ship.At(-.85,-9.39+.24*t,0);
                    roll=RigBank(eye,aim,ship.Y)-5.55;
                    lens=42.87;
                    break;
                case 13:
                    // 48 fps acquisition. Camera is fixed to a short boom on
                    // the service vessel looking across the compression stroke.
                    eye=ship.At(-5.71+.19*t,-6.22-.21*t,3.07-.51*t);
                    aim=ship.At(-2.22,-7.089,1.012);
                    roll=RigBank(eye,aim,ship.Y)-12.26;
                    lens=27.42;
                    break;
                case 14:
                    // Reverse angle on a load hook during the hard capture.
                    eye=ship.At(4.87,-8.34,3.41);
                    aim=ship.At(1.84,-7.16,1.8);
                    roll=RigBank(eye,aim,ship.Y)+4.76;
                    lens=31.9;
                    break;
                case 15:
                    eye=ship.At(-45.7+4*t,-29.39+2*t,71.23+4.4*t);
                    aim=ship.At(0,-21.61-.63*t,0);
                    lens=35.61;
                    roll=-4.26;
                    break;
                default:
                    // Separate insert after the escape burn. The spent unit
                    // withdraws under its four balanced clearance thrusters.
                    eye=ship.At(-47.2+1.2*t,-7.62+1.62*t,76.43-1.43*t);
                    aim=ship.At(0,-15.87+1.66*t,0)+(8.87+.63*t)*radial;
                    lens=36;
                    roll=-1.26*(1-t);
                    break;
            }
            // Measured focal plane on the subject. The aft adapter pulls
            // focus with the passive ring. On-board wide angles stop down.
            FocusMetres=Magnitude(aim-eye);
            LensStop=0;
            var node=eye;var sight=Unit(aim-eye);
            double ForwardDistance(D3 point)=>Dot(point-node,sight);
            switch(take){
                case 1:FocusMetres=Math.Max(3,FocusMetres-4.18);LensStop=2.54;break;
                case 2:LensStop=3.6;break;
                case 4:FocusMetres=22.7;LensStop=5.6;break;
                case 6:FocusMetres=7.98;LensStop=5.6;break;
                case 7:LensStop=3.5;break;
                case 9:FocusMetres=ForwardDistance(ship.At(0,-7.025,0));LensStop=2.8;break;
                case 10:FocusMetres=ForwardDistance(ship.At(3.027+.727*t,2.79+.088*t,.453));LensStop=3.05;break;
                case 12:LensStop=2.73;break;
                case 13:FocusMetres=ForwardDistance(ship.At(-2.04,-7.075,1.14));LensStop=2.97;break;
                case 14:FocusMetres=ForwardDistance(ship.At(1.732,-7.064,1.732));LensStop=2.381;break;
            }
            if(pilot.ReducedMotion){roll=0;return;}
            if(response>0){
                var modes=WeatherAt(state.Time-lag);
                var d=aim-eye;
                var right=Unit(Cross(Unit(eye),d));
                var up=Unit(Cross(d,right));
                double x=modes.BuzzX,z=modes.BuzzZ;
                if(take==6){
                    // One-sided, causal camera mount impulse response.
                    // The flight states and their clocks are untouched.
                    double weight=1;
                    for(int j=1;j<=12;j++){
                        double delay=j/240.0,w=Math.Exp(-delay/.0148);
                        var prior=WeatherAt(state.Time-lag-delay);
                        x+=w*prior.BuzzX;z+=w*prior.BuzzZ;weight+=w;
                    }
                    x/=weight;z/=weight;
                }
                aim+=response*Magnitude(d)*(x*right+z*up);
            }
        }
    }
}
