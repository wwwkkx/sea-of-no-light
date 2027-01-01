using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Wspace
{
    // An orthonormal local frame. Its origin and every camera subtraction are
    // doubles, including throughout the high-speed stage separation shots.
    internal readonly struct LaunchBasis
    {
        internal readonly D3 P,X,Y,Z;
        internal LaunchBasis(D3 origin,D3 x,D3 y,D3 z) { P=origin; X=x; Y=y; Z=z; }
        internal static LaunchBasis Identity=>new LaunchBasis(default,Ex,Ey,Ez);
        internal D3 Apply(D3 d)=>d.X*X+d.Y*Y+d.Z*Z;
        internal D3 ToLocal(D3 p)=>new D3(Dot(p,X),Dot(p,Y),Dot(p,Z));
        internal D3 At(double x,double y,double z)=>P+x*X+y*Y+z*Z;
        internal LaunchBasis Offset(double x,double y,double z)=>new LaunchBasis(At(x,y,z),X,Y,Z);
        internal LaunchBasis Move(D3 delta)=>new LaunchBasis(P+delta,X,Y,Z);
        internal LaunchBasis Spin(double rad)
        {
            double c=Math.Cos(rad),s=Math.Sin(rad);
            return new LaunchBasis(P,c*X-s*Z,Y,s*X+c*Z);
        }
        internal LaunchBasis Bank(double rad)
        {
            double c=Math.Cos(rad),s=Math.Sin(rad);
            return new LaunchBasis(P,c*X+s*Y,c*Y-s*X,Z);
        }
        internal LaunchBasis Pitch(double rad)
        {
            double c=Math.Cos(rad),s=Math.Sin(rad);
            return new LaunchBasis(P,X,c*Y+s*Z,c*Z-s*Y);
        }
    }

    internal static class LaunchMath
    {
        internal const double Tau=2*Math.PI,Rad=Math.PI/180;
        internal static readonly D3 Ex=new D3(1,0,0),Ey=new D3(0,1,0),Ez=new D3(0,0,1);
        internal static D3 V(double x,double y,double z)=>new D3(x,y,z);
        internal static double Smooth(double a,double b,double x)=>FlightMath.Smooth(a,b,x);
        internal static double Mix(double a,double b,double t)=>a+(b-a)*t;
        internal static double Clamp(double a,double lo,double hi)=>Math.Max(lo,Math.Min(hi,a));
        internal static double Magnitude(D3 p)=>Math.Sqrt(Dot(p,p));
        internal static D3 Lerp(D3 a,D3 b,double t)=>(1-t)*a+t*b;
        internal static D3 SpinEarth(D3 p,double angle)
        {
            double c=Math.Cos(angle),s=Math.Sin(angle);
            return new D3(c*p.X+s*p.Z,p.Y,c*p.Z-s*p.X);
        }
        // A slow hydraulic move with continuous position, rate and acceleration.
        internal static double Lift(double a,double b,double t)
        {
            double u=Clamp((t-a)/(b-a),0,1);
            return Clamp(u*u*u*(10+u*(-15+6*u)),0,1);
        }
    }

    internal readonly struct LaunchState
    {
        internal readonly LaunchBasis Stack,Booster,Craft,Abort,Fairing,Transfer;
        internal readonly ArrayLoad Arrays;
        internal readonly double Time,Throttle,Throttle2,Pressure,AirSpeed,Altitude,InertialSpeed;
        internal readonly double Mass,Deploy,Acceleration,Throttle3,Latch,Gimbal;
        // Only used by the transonic condensation model below 25 km.
        internal double LowAtmosphereMach {
            get {
                double kelvin=Altitude<11000?288.14-.00649*Math.Max(0,Altitude):216.64;
                return AirSpeed/Math.Sqrt(1.4*287.05*kelvin);
            }
        }
        internal LaunchState(double time,LaunchBasis stack,LaunchBasis booster,LaunchBasis craft,
            LaunchBasis abort,LaunchBasis fairing,double throttle,double upper,double pressure,
            double airSpeed,double altitude,double inertialSpeed,double mass,double deployed,double acceleration,
            LaunchBasis transfer=default,double thrust=0,double latch=0,double gimbal=0,ArrayLoad arrays=default)
        {
            Time=time; Stack=stack; Booster=booster; Craft=craft; Abort=abort; Fairing=fairing;
            Throttle=throttle; Throttle2=upper; Pressure=pressure; AirSpeed=airSpeed;
            Altitude=altitude; InertialSpeed=inertialSpeed; Mass=mass; Deploy=deployed; Acceleration=acceleration;
            Transfer=transfer; Throttle3=thrust; Latch=latch; Gimbal=gimbal; Arrays=arrays;
        }
    }

    // Fictional reusable launch vehicle. Positions are Earth-fixed at render
    // time. The two-body propagation is in an inertial plane tangent to the
    // launch east vector. Relative wind includes Earth's projected rotation.
    // All rates are per simulation second, never per rendered frame.
    internal sealed partial class LaunchTrajectory
    {
        internal const double Staging=166,ShellRelease=196,Cutoff=521,Release=524;
        internal const double StackMount=79.1,PayloadY=39.1;
        internal const double EarthRadius=6371000,Mu=3.986004418e14,Omega=7.292115e-5;
        internal const double Target=207000;
        const int Hz=10,Length=558*Hz+1;
        const double Dt=1.0/Hz;
        // Mass is in tonnes. The upper-stage mass includes the retained
        // propellant reserve and a 47 tonne service and habitation package.
        const double LiftMass=5230,FirstBurn=3600,BoosterMass=260,FairingMass=9;
        const double UpperBurn=1002.08;
        static readonly double Spin=Omega*Math.Cos(LaunchProgram.Latitude*Rad);
        static readonly D3 Home=PlanetPilot.Direction(LaunchProgram.Latitude,LaunchProgram.Longitude);
        static readonly D3 East=V(Math.Cos(LaunchProgram.Longitude*Rad),0,Math.Sin(LaunchProgram.Longitude*Rad));
        static readonly D3 Normal=Cross(East,Home);
        internal static readonly LaunchBasis Pad=new LaunchBasis((EarthRadius+LaunchProgram.Datum)*Home,East,Home,Normal);

        struct Sample
        {
            public double H,Angle,Vertical,Tangent,Mass,Tilt,Force,Gimbal;
            public double AirSpeed
            {
                get{
                    double dx=Tangent-(EarthRadius+H)*Spin;
                    return Math.Sqrt(Vertical*Vertical+dx*dx);
                }
            }
            public double Speed=>Math.Sqrt(Vertical*Vertical+Tangent*Tangent);
        }
        struct Rate
        {
            public double Climb,Travel,Up,Along,Flow,Angle,Force;
            public Sample Move(Sample a,double dt)
            {
                a.H+=Climb*dt; a.Angle+=Travel*dt; a.Vertical+=Up*dt; a.Tangent+=Along*dt;
                a.Mass-=Flow*dt;
                return a;
            }
        }
        readonly Sample[] main=new Sample[Length];
        readonly Sample[] baseStage=new Sample[Hz*40+2];
        readonly Sample[] shell=new Sample[Hz*35+2];
        internal static double BoosterPower(double t)
        {
            double throttle=(1-.20*Smooth(30,49,t)*(1-Smooth(55,75,t)))*(1-.48*Smooth(133,Staging,t));
            return throttle;
        }
        // Nine inner chambers, nine even outer bells and nine odd outer
        // bells. Each bank is symmetric about the stack at ignition. The
        // three Bernstein sums add up to exactly 3f, so the fuel integral
        // and the force used by the clamps are the ones shown on screen.
        internal static D3 ChamberBanks(double t,double f)
        {
            if(t>=0)return V(f,f,f);
            double c=1-f;
            return V(1-c*c*c,f*f*(3-2*f),f*f*f);
        }
        internal static double ChamberPower(double t)=>
            BoosterPower(t)*Smooth(-1.55,-.07,t)*(1-Smooth(Staging-.2,Staging+.42,t));

        // Startup propellant is drawn before the release mass is sampled.
        // Integrate smoothstep analytically back from release.
        internal static double PrelaunchMass(double t)
        {
            if(t>=0)return LiftMass;
            double u=Clamp((t+1.55)/1.48,0,1);
            double spent=1.48*u*u*u*(1-.5*u)+Math.Max(0,t+.07);
            return LiftMass+(.81-spent)*FirstBurn/PowerDuration;
        }
        // Positive reaction is compressive. A negative value means the
        // latches are keeping the vehicle on the mount against thrust.
        internal static double CradleNewtons(double t)
        {
            if(t>=0)return 0;
            const double h=LaunchProgram.Datum+StackMount;
            double r=EarthRadius+h;
            double weight=PrelaunchMass(t)*1000*(Mu/(r*r)-Spin*Spin*r);
            double jet=ChamberPower(t)*FirstBurn*1000/PowerDuration*(3360+190*(1-Density(h)/1.225));
            return weight-jet;
        }
        static double Density(double h)=>1.225*Math.Exp(-h/7870);
        static Rate Acceleration(Sample p,double seconds,int engine)
        {
            double r=EarthRadius+p.H,gravity=Mu/(r*r),spin=p.Tangent/r;
            double rho=Density(p.H);
            double drag=.5*rho*80*.3*p.AirSpeed/(p.Mass*1000);
            double up=p.Tangent*spin-gravity-drag*p.Vertical;
            double along=-p.Vertical*spin-drag*(p.Tangent-Spin*r);
            double flow=0,thrust=0,tilt=p.Tilt;
            if(engine==1){
                // Compensate for the integrated throttle reductions. Vehicle
                // propulsion and propellant consumption share this one curve.
                flow=BoosterPower(seconds)*FirstBurn/PowerDuration;
                thrust=flow*(3360+190*(1-rho/1.225))/p.Mass;
                tilt=Rad*(67*Smooth(11,117,seconds)+6*Smooth(104,Staging,seconds));
            }
            else if(engine==2){
                // Radial guidance uses the second derivative of a cubic to
                // reach the nominal orbit with a small residual climb rate.
                flow=UpperBurn/(Cutoff-Staging);
                thrust=flow*3690/p.Mass;
                double dt=Math.Max(2,Cutoff-seconds);
                double correction=6*(Target-p.H)/(dt*dt)-4*p.Vertical/dt;
                double vertical=Clamp((correction-up)/thrust,-.41,.89);
                double blend=Smooth(Staging,Staging+15,seconds);
                tilt=Math.Acos(Mix(Math.Cos(73*Rad),vertical,blend));
            }
            return new Rate { Climb=p.Vertical,Travel=spin,Up=up+thrust*Math.Cos(tilt),
                Along=along+thrust*Math.Sin(tilt),Flow=flow,Angle=tilt,Force=thrust };
        }
        static Sample Step(Sample p,double t,int engine,out Sample sampled)
        {
            var rate=Acceleration(p,t,engine);
            p.Tilt=rate.Angle; p.Force=rate.Force;
            sampled=p;
            var middle=rate.Move(p,Dt*.5);
            return Acceleration(middle,t+Dt*.5,engine).Move(p,Dt);
        }
        static Sample Detach(Sample p,double mass,double speed,Sample[] path,double eventTime)
        {
            // Spring impulse, including the small equal and opposite impulse
            // on the remaining stack. Detached hardware follows a ballistic arc.
            var released=p;
            released.Mass=mass;
            p.Mass-=mass;
            double dv=speed*p.Mass/(p.Mass+mass);
            double c=Math.Cos(p.Tilt),s=Math.Sin(p.Tilt);
            released.Vertical+=dv*c; released.Tangent+=dv*s;
            p.Vertical-=(speed-dv)*c; p.Tangent-=(speed-dv)*s;
            for(int j=0;j<path.Length;j++)
                released=Step(released,eventTime+j*Dt,0,out path[j]);
            return p;
        }
        internal LaunchTrajectory()
        {
            double start=LaunchProgram.Datum+StackMount;
            var p=new Sample{H=start,Mass=LiftMass,Tangent=Spin*(EarthRadius+start)};
            for(int i=0;i<Length;i++){
                if(i==Staging*Hz)p=Detach(p,BoosterMass,-2.4,baseStage,Staging);
                if(i==ShellRelease*Hz)p=Detach(p,FairingMass,0,shell,ShellRelease);
                int engine=i<Staging*Hz?1:(i<Cutoff*Hz?2:0);
                p=Step(p,Dt*i,engine,out main[i]);
            }
            PrepareSteering();
            PrepareDeparture();
            PrepareWings();
        }
        // Integrate the point mass along the commanded thrust vector. For
        // drawing, split it into a continuous body attitude and the trim of
        // the steerable bells. Nine of 27 pivot on the booster and one of
        // six on the upper stage. Equal thrust per nozzle is assumed.
        void PrepareSteering()
        {
            const int at=(int)(ShellRelease*Hz), blend=Hz*2;
            double shift=0,rate=0;
            for(int i=0;i<main.Length;i++){
                double t=i*Dt;
                double turn=Clamp((t-11)/106,0,1);
                bool first=t<Staging;
                double bank=first?-.136*turn*(1-turn):.041*(Lift(171,196,t)-Lift(220,383,t));
                double error=Math.Atan2(Math.Sin(bank),(first?2:5)+Math.Cos(bank));
                if(i==at){
                    // The shed mass changes commanded thrust at jettison.
                    // Match angular velocity and position at the joint, then
                    // hand the correction back to the stage over two seconds.
                    var a=main[i-2];var b=main[i-1];
                    double slope=b.Tilt-a.Tilt;
                    shift=b.Tilt+slope-(main[i].Tilt+error);
                    rate=slope-(main[i+1].Tilt-main[i].Tilt);
                    double initial=main[i].Angle+b.Tilt+slope;
                    double angular=b.Angle-a.Angle+slope;
                    for(int j=0;j<shell.Length;j++)
                        shell[j].Tilt=initial+j*angular-shell[j].Angle;
                }
                if(i>=at && i<at+blend){
                    double u=(i-at)/(double)blend;
                    error+=(1-u)*(1-u)*((1+2*u)*shift+blend*u*rate);
                    bank=error+Math.Asin(Clamp(5*Math.Sin(error),-1,1));
                }
                main[i].Tilt+=error;
                main[i].Gimbal=bank;
            }
        }
        // Cubic Hermite interpolation of the propagated position retains the
        // actual frame velocity even under close, high-rate telephoto tracking.
        static double Cubic(double a,double b,double da,double db,double u)
        {
            double w=u*(1-u);
            return Mix(a,b,u*u*(3-2*u))+Dt*w*(da*(1-u)-db*u);
        }
        static Sample Interpolate(Sample[] samples,double t)
        {
            double u=Clamp(t*Hz,0,samples.Length-1);
            int j=Math.Min(samples.Length-2,(int)u);
            u-=j;
            var a=samples[j];var b=samples[j+1];
            return new Sample {
                H=Cubic(a.H,b.H,a.Vertical,b.Vertical,u),
                Angle=Cubic(a.Angle,b.Angle,a.Tangent/(EarthRadius+a.H),b.Tangent/(EarthRadius+b.H),u),
                Vertical=Mix(a.Vertical,b.Vertical,u), Tangent=Mix(a.Tangent,b.Tangent,u),
                Mass=Math.Abs(a.Mass-b.Mass)>5 ? a.Mass : Mix(a.Mass,b.Mass,u),
                Force=Mix(a.Force,b.Force,u),Tilt=Mix(a.Tilt,b.Tilt,u),Gimbal=Mix(a.Gimbal,b.Gimbal,u)
            };
        }
        static LaunchBasis Pose(Sample p,double t)
        {
            double c=Math.Cos(p.Angle),s=Math.Sin(p.Angle);
            D3 radial=SpinEarth(c*Home+s*East,t*Omega);
            D3 fwd=SpinEarth(c*East-s*Home,t*Omega);
            var empty=new LaunchBasis((EarthRadius+p.H)*radial,fwd,radial,SpinEarth(Normal,t*Omega));
            return empty.Bank(-p.Tilt);
        }
        internal static LaunchState Waiting
        {
            get {
                var basePose=Pad.Offset(0,StackMount,0);
                return new LaunchState(-12,basePose,basePose,basePose.Offset(0,PayloadY,0),basePose,basePose,
                    0,0,0,0,LaunchProgram.Datum+StackMount,(EarthRadius+LaunchProgram.Datum+StackMount)*Spin,PrelaunchMass(-12),0,0);
            }
        }
        // Integral of the velocity from a half-sine separation pulse. 'width'
        // is the actuator stroke time. Free drift starts with no velocity step.
        internal static double Stroke(double time,double width)
        {
            if(time<=0)return 0;
            if(time>=width)return time-.5*width;
            return .5*(time-width/Math.PI*Math.Sin(Math.PI*time/width));
        }
        internal const double EscapeStart=ShellRelease-.30;
        internal static double EscapePower(double u)=>Smooth(0,.16,u)*(1-Smooth(.896,2.08,u));
        static double MotorDistance(double u)
        {
            // Twice-integrated smoothstep. The same rise, hold and burnout
            // define the motor luminosity. The escape assembly then coasts.
            double Ramp(double s,double width){
                if(s<0)return 0;
                if(s<width){
                    double x=s/width;
                    return width*width*x*x*x*x*(.25-.1*x);
                }
                double t=s-width;
                return .15*width*width+.5*t*(width+t);
            }
            return Ramp(u,.16)-Ramp(u-.896,2.08-.896);
        }
        internal LaunchState At(double t)
        {
            if(t>=Rendezvous)return DepartureAt(t);
            double now=Math.Max(0,t);
            var sample=Interpolate(main,now);
            var axis=Pose(sample,now);
            var booster=axis;
            if(t>=Staging){
                double u=t-Staging;
                var drift=Interpolate(baseStage,u);
                booster=Pose(drift,now).Offset(0,-30,0)
                    .Bank(2.92*Lift(.75,19.8,u)).Pitch(-.24*Smooth(.8,11.5,u)).Offset(0,30,0);
            }
            var shroud=t<ShellRelease?axis:Pose(Interpolate(shell,t-ShellRelease),now);
            double rise=MotorDistance(t-EscapeStart);
            var escape=shroud.Offset(0,16.74*rise,-2.382*rise);
            var ship=axis.Offset(0,PayloadY,0);
            if(t>Release){
                // Relative motion in the short camera interval after unlatching.
                double elapsed=t-Release;
                double separation=2.8*Stroke(elapsed,.29)+.41*Stroke(elapsed-2,.57);
                const double ratio=47/(LiftMass-FirstBurn-BoosterMass-UpperBurn-FairingMass);
                ship=ship.Offset(0,separation*(1-ratio),.015*Stroke(elapsed,.29))
                    .Spin(.37*Smooth(2,23,elapsed)).Pitch(-.095*Smooth(6,25,elapsed));
                axis=axis.Offset(0,-separation*ratio,0).Pitch(.04*Smooth(3,13,elapsed));
            }
            double a=ChamberPower(t);
            double b=Smooth(Staging-.35,Staging+.33,t)*(1-Smooth(Cutoff-.8,Cutoff+.16,t));
            double dynamicPressure=.5*Density(sample.H)*sample.AirSpeed*sample.AirSpeed;
            return new LaunchState(t,axis,booster,ship,escape,shroud,a,b,dynamicPressure,
                sample.AirSpeed,sample.H,sample.Speed,t>=Release?47:t<0?PrelaunchMass(t):sample.Mass,ArrayProgress(t),
                t<0?0:sample.Force,gimbal:sample.Gimbal,arrays:DeployResponse(t));
        }
    }
}
