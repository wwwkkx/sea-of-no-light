using System;
using static Wspace.LaunchMath;

namespace Wspace
{
    // An independently launched and prefilled transfer stage, rendezvousing
    // after two orbits. The depot, trim into a circular parking orbit and
    // rendezvous approach preceding the close range sequence are assumed.
    internal sealed partial class LaunchTrajectory
    {
        internal const double Rendezvous=10728,Dock=10795,Departure=10800;
        const int BurnTicks=3209,CoupledSeconds=324,CoastSeconds=52;
        internal const double EscapeBurn=BurnTicks*Dt,DepartureEnd=Departure+EscapeBurn;
        internal const double Undock=Departure+CoupledSeconds,LastOrbit=Undock+CoastSeconds;
        const double Wet=360.502505063289,EffectiveExhaust=452*9.80665;
        const double VesselMass=47,BackoffSeconds=4.2,BackoffSpeed=1.59;
        readonly Sample[] transfer=new Sample[Hz*CoupledSeconds+1];
        readonly Sample[] vesselCoast=new Sample[Hz*CoastSeconds+1];
        readonly Sample[] stageCoast=new Sample[Hz*CoastSeconds+1];

        static Rate Propulsion(Sample p,bool firing)
        {
            double r=EarthRadius+p.H,orbit=p.Tangent/r;
            double force=firing?Math.Min(4300,p.Mass*27.8):0;
            double a=force/p.Mass;
            return new Rate {
                Climb=p.Vertical,Travel=orbit,Flow=force/EffectiveExhaust,
                Up=p.Tangent*orbit-Mu/(r*r)+a*p.Vertical/p.Speed,
                Along=-p.Vertical*orbit+a*p.Tangent/p.Speed,
                Force=a,Angle=Math.Atan2(p.Tangent,p.Vertical)
            };
        }
        Sample Parking(double time)
        {
            const double r=EarthRadius+Target;
            double speed=Math.Sqrt(Mu/r);
            return new Sample {
                Angle=main[552*Hz].Angle+(time-552)*speed/r,
                H=Target,Vertical=0,Tangent=speed,Mass=Wet,Tilt=.5*Math.PI
            };
        }
        void PrepareDeparture()
        {
            var p=Parking(Departure);
            for(int i=0;i<transfer.Length;i++){
                bool firing=i<BurnTicks;
                var a=Propulsion(p,firing);
                p.Tilt=a.Angle;p.Force=a.Force;
                transfer[i]=p;
                var mid=a.Move(p,Dt*.5);
                p=Propulsion(mid,firing).Move(p,Dt);
            }

            // A clean release preserves the vessel's outgoing energy.
            // The spent stage backs away on four small clearance jets.
            var at=transfer[transfer.Length-1];
            Coast(at,VesselMass,false,vesselCoast);
            Coast(at,at.Mass-VesselMass,true,stageCoast);
        }
        internal static double SeparationPulse(double elapsed)
        {
            double u=Clamp(elapsed/BackoffSeconds,0,1);
            return 4*u*(1-u);
        }
        static Rate UnpoweredOrRetreat(Sample p,double elapsed,bool aft)
        {
            var rate=Propulsion(p,false);
            if(!aft || elapsed>=BackoffSeconds)return rate;
            double braking=1.5*BackoffSpeed/BackoffSeconds*SeparationPulse(elapsed);
            rate.Flow=braking*p.Mass/2180;
            rate.Up-=braking*p.Vertical/p.Speed;
            rate.Along-=braking*p.Tangent/p.Speed;
            rate.Force=-braking;
            return rate;
        }
        static void Coast(Sample p,double mass,bool aft,Sample[] samples)
        {
            p.Mass=mass;
            for(int i=0;i<samples.Length;i++){
                var a=UnpoweredOrRetreat(p,i*Dt,aft);
                p.Tilt=a.Angle;p.Force=a.Force;
                samples[i]=p;
                var mid=a.Move(p,Dt*.5);
                var b=UnpoweredOrRetreat(mid,(i+.5)*Dt,aft);
                if(i*Dt>=BackoffSeconds){p=b.Move(p,Dt);continue;}
                // The separation force starts at zero. Resolving its ramp
                // in both orbits avoids a tiny reverse excursion between the
                // first two Hermite knots while the mating surfaces touch.
                var c=UnpoweredOrRetreat(b.Move(p,Dt*.5),(i+.5)*Dt,aft);
                var d=UnpoweredOrRetreat(c.Move(p,Dt),(i+1)*Dt,aft);
                p=a.Move(p,Dt/6);p=b.Move(p,Dt/3);
                p=c.Move(p,Dt/3);p=d.Move(p,Dt/6);
            }
        }
        // Hydro-pneumatic buffer. Cubic Hermite conditions on stroke and
        // speed at first touch (149 mm, -0.10 m/s) and hard stop (0, 0).
        internal static double ReceiverTravel(double t)
        {
            double u=Clamp((t-Dock)*.5,0,1);
            return (1-u)*(1-u)*(.149+.098*u);
        }
        LaunchState DepartureAt(double t)
        {
            double end=t-Undock;
            var p=t<Departure?Parking(t):end<0?Interpolate(transfer,t-Departure):
                Interpolate(vesselCoast,end);
            var ship=Pose(p,t).Spin(.37);
            double dt=Math.Max(0,Dock-t);
            // Final 10 cm/s contact, approaching the load-bearing service
            // collar around the main engine. A soft-capture ring retracts
            // over two seconds before the structural hooks hard-lock.
            double gap=.10*dt+.0038*dt*dt+ReceiverTravel(t);
            double tr=Smooth(0,66,dt);
            var stage=ship.Offset(.29*tr,-7.032-gap,-.16*tr).Spin(.118*tr);
            if(end>0){
                // A small pitch rate builds with the integrated clearance
                // pulse, then carries on freely about the tank centre.
                var aft=Interpolate(stageCoast,end);
                double u=Math.Min(1,end/BackoffSeconds);
                double turn=BackoffSeconds*u*u*u*(1-.5*u)+Math.Max(0,end-BackoffSeconds);
                stage=Pose(aft,t).Spin(.37).Offset(0,-7.032-15.1,0)
                     .Pitch(.0086*turn).Spin(.0042*turn).Offset(0,15.1,0);
            }
            double thrust=Smooth(Departure-.23,Departure+.38,t)*
                (1-Smooth(DepartureEnd-.72,DepartureEnd+.24,t))*Math.Min(1,p.Mass*27.8/4300);
            double mass=t<Dock?VesselMass:p.Mass;
            double latch=Lift(Dock+.34,Dock+3.76,t)*(1-Lift(DepartureEnd+.25,Undock,t));
            return new LaunchState(t,ship,default,ship,default,default,0,0,0,p.AirSpeed,p.H,p.Speed,
                mass,1,p.Force,stage,thrust,latch,arrays:WingState(t));
        }
    }
}
