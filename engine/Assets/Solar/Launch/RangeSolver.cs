using System;
using static Wspace.LaunchMath;

namespace Wspace
{
    // Reduced-order, seekable launch environment. SI units. Scenario values
    // approximate the visible response of the fictional pad and vehicle.
    // These are not certified material limits or a propellant model.
    internal struct RangeSample
    {
        public double Feed,Evaporation,WaterFilm,Condensate,Impulse;
        public double Deflector,Tile,Skirt,Bent,Deposit;
        public double Nose,HeatFlux,SteamFront;
        public double BuzzX,BuzzZ;
        internal static RangeSample Interpolate(RangeSample a,RangeSample b,double t)
            =>new RangeSample {
                Feed=Mix(a.Feed,b.Feed,t),Evaporation=Mix(a.Evaporation,b.Evaporation,t),
                WaterFilm=Mix(a.WaterFilm,b.WaterFilm,t),Condensate=Mix(a.Condensate,b.Condensate,t),
                Impulse=Mix(a.Impulse,b.Impulse,t),Deflector=Mix(a.Deflector,b.Deflector,t),
                Tile=Mix(a.Tile,b.Tile,t),Skirt=Mix(a.Skirt,b.Skirt,t),Bent=Mix(a.Bent,b.Bent,t),
                Nose=Mix(a.Nose,b.Nose,t),HeatFlux=Mix(a.HeatFlux,b.HeatFlux,t),
                Deposit=Mix(a.Deposit,b.Deposit,t),SteamFront=Mix(a.SteamFront,b.SteamFront,t),
                BuzzX=Mix(a.BuzzX,b.BuzzX,t),BuzzZ=Mix(a.BuzzZ,b.BuzzZ,t)
            };
    }

    internal sealed partial class LaunchTrajectory
    {
        internal const double FieldStart=-4,FieldEnd=197;
        const int FieldHz=80;
        // kg/s from the 24 modeled ports, with flow direction and opening
        // radius tied to their actual visible outlets. The two lateral rails
        // supply 32 further sprays along the trench.
        static double RingWater()
        {
            double kg=0;
            for(int j=0;j<LaunchMesh.DelugePorts;j++){
                LaunchMesh.WaterPort(j,out _,out _,out var axis,out double v,out _);
                kg+=997*Math.PI*.069*.069*v*Magnitude(axis);
            }
            return kg;
        }
        static readonly double RingSupply=RingWater();
        static readonly double Rails=32*997*Math.PI*.087*.087*9.6;
        internal static double CoolingWater=>RingSupply+Rails;
        const double AmbientK=290,BoilingK=369,SpecificHeat=4180;
        internal const double WaterEnergy=2260000+SpecificHeat*(BoilingK-AmbientK);
        internal const double PowerDuration=Staging-.20*((55-30)+.5*(20-19))-.48*(Staging-133)*.5;

        struct Face
        {
            internal double Temp,Wet,Damage,Heat,Stored,Rejected;
            internal double Tick(double heat,double feed,double capacity,double wash,double dt)
            {
                if(Temp==0)Temp=AmbientK;
                // Fluxes per square metre. The film first intercepts the
                // incident plume. Surplus coolant drains along the incline.
                // A liquid jet blankets only part of a tile. Sample the
                // contact fraction at the midpoint, before committing
                // phase change. A newly deposited sheet must not produce
                // timestep-dependent shielding in the dry stagnation line.
                double initial=Wet/(Wet+.074)*heat/WaterEnergy;
                double mid=Math.Max(0,Wet+.5*dt*(feed-initial-Wet/wash));
                Wet+=dt*feed;
                double flooded=mid/(mid+.074);
                double boiling=Math.Min(Wet,dt*heat*flooded/WaterEnergy);
                Wet-=boiling;
                double drainage=Math.Min(Wet,dt*mid/wash);
                Wet-=drainage;
                double rad=.82*5.670374419e-8*(Math.Pow(Temp,4)-Math.Pow(AmbientK,4));
                double cooling=dt*(rad+127*(Temp-AmbientK))+
                    drainage*SpecificHeat*(Math.Min(BoilingK,Temp)-AmbientK);
                double incoming=dt*heat;
                double lost=Math.Min((Temp-AmbientK)*capacity+incoming,boiling*WaterEnergy+cooling);
                Heat+=incoming;
                Rejected+=lost;
                Temp+=(incoming-lost)/capacity;
                Stored=capacity*(Temp-AmbientK);
                // Visible heat discolouration of a sacrificial facing.
                // No loss of load-bearing capacity is inferred from this.
                Damage=1-(1-Damage)*Math.Exp(-dt*Smooth(714,1180,Temp)*.92);
                return boiling/dt;
            }
        }

        struct RangeSolver
        {
            internal Face Crest,Washed,Skirt,Support;
            internal RangeSample Result;
            internal double SteamMass,SupplyMass,HeatIn,FlashHeat,SurfaceHeat;
            internal double Wall,Steam,FrontVelocity,Front;
            ElasticMode x,z;
            internal void Integrate(double time,double dt,Sample state)
            {
                double throttle=ChamberPower(time);
                double h=state.H,air=state.AirSpeed,rho=Density(h);
                double q=.5*rho*air*air;
                double ta=288.14-.00649*Clamp(h,0,11000);
                double mach=air/Math.Sqrt(1.4*287.05*ta);
                if(Wall==0)Wall=AmbientK;
                double recovery=ta+.89*air*air/(2*1005);
                // Sutton-Graves cold wall scaling, Earth atmosphere. Fade
                // outside the high-Mach regime and near the recovery limit.
                double cold=.00017415*Math.Sqrt(rho/1.14)*air*air*air;
                double approach=Clamp((recovery-Wall)/Math.Max(1,recovery-ta),0,1);
                double flux=cold*approach*Smooth(.81,3.2,mach);
                double loss=.81*5.670374419e-8*(Math.Pow(Wall,4)-Math.Pow(ta,4));
                Wall+=dt*(flux-loss-4.2*(Wall-AmbientK))/15300;
                Result.HeatFlux=flux;Result.Nose=Wall;

                // Gas momentum and thermal energy incident on the deluge.
                // Bulk exhaust power is inferred from the integrated mass
                // flow and effective speed. Geometric dilution grows with
                // distance above the refractory apex.
                double clear=Math.Max(0,h-LaunchProgram.Datum-StackMount);
                double gas=3360+190*(1-rho/1.225);
                double power=.5*throttle*FirstBurn*1000/PowerDuration*gas*gas;
                double cover=8.06/(8.06+.137*clear);
                double coupled=power*cover*cover*(1-Smooth(104,227,clear));
                double early=Smooth(-3.46,-3.05,time);
                double ring=RingSupply*early*(1-Smooth(2.24,5.28,time));
                double sides=Rails*Smooth(-2.96,-2.34,time)*(1-Smooth(4.05,9.31,time));
                // Limit flash mass by the intercepted energy and the
                // available water. Allocate the remainder to four surfaces.
                double flash=Math.Min(.572*ring+.093*sides,coupled*.026/WaterEnergy);
                double water=ring+sides-flash;
                double hot=.00247*coupled/65;
                // The pressure load on the apex pushes the film away
                // from the stagnation line. The wet side carries the
                // displaced mass. Do not apply this shielding to the
                // recessed supports. Use mean water momentum flux at
                // the nozzles as the pressure scale, in Pa.
                double incident=2*coupled/Math.Max(1,gas)/65;
                double liquid=997*10*10;
                double shield=liquid/(liquid+incident);
                double intercept=.0019*water;
                double crest=Crest.Tick(hot,intercept*shield/11,16100,.063,dt);
                double washed=Washed.Tick(.732*hot,(.081*water+intercept*(1-shield))/54,18600,.227,dt);
                double skirt=Skirt.Tick(.096*hot,.009*water/73,25300,.116,dt);
                double support=Support.Tick(.0126*hot,.0023*water/91,48300,.31,dt);
                double evap=flash+11*crest+54*washed+73*skirt+91*support;
                SupplyMass+=(ring+sides)*dt;SteamMass+=evap*dt;
                HeatIn+=coupled*dt;FlashHeat+=flash*WaterEnergy*dt;
                SurfaceHeat+=hot*(11+.732*54+.096*73+.0126*91)*dt;
                // Visible cloud is condensed droplets. The hot gas itself
                // does not turn into opaque white smoke at the bell.
                Steam+=dt*(evap-Steam/8.6);
                Result.Condensate+=dt*(Steam/8.6-Result.Condensate/13.7);
                double pressure=throttle*cover*cover;
                FrontVelocity+=dt*(38.6*pressure-.0064*FrontVelocity*Math.Abs(FrontVelocity)-.097*FrontVelocity);
                Front+=dt*FrontVelocity;
                Result.Impulse=pressure;
                Result.SteamFront=Front;
                Result.Feed=ring+sides;
                Result.Evaporation=evap;
                Result.WaterFilm=Washed.Wet;
                Result.Deflector=Crest.Temp;
                Result.Tile=Washed.Temp;
                Result.Skirt=Skirt.Temp;
                Result.Bent=Support.Temp;
                Result.Deposit=Crest.Damage;

                // Two base-excited mount modes. The aerodynamic part depends
                // on q and peaks through the transonic compression. The
                // structural impulse when the thrust path changes decays
                // under the same damping as the continuous forcing.
                double buffeting=q/21000*(.29+1.62*Math.Exp(-Math.Pow((mach-1)/.23,2)));
                double a=throttle*state.Force/17;
                double release=Smooth(0,.15,time)*(1-Smooth(.15,.68,time));
                double split=Math.Exp(-Math.Abs(time-Staging)/.067);
                double drive=a+.78*buffeting+1.26*release+.39*pressure;
                double yaw=Math.Sin(36.81*time)+.33*Math.Sin(87.28*time+.11)+.57*Math.Cos(23.21*time);
                double pitch=Math.Cos(49.04*time+.81)+.51*Math.Sin(44.33*time)+.23*Math.Cos(84.17*time);
                x.Advance(dt,.286*drive*yaw+5.37*split,6.24,.126);
                z.Advance(dt,.412*drive*pitch-3.91*split,8.38,.144);
                Result.BuzzX=x.X;Result.BuzzZ=z.X;
            }
        }

        // All dependent state is advanced in forward mission time, then
        // sampled from the same immutable history for arbitrary camera cuts.
        RangeSample[] rangeHistory;
        internal RangeSample Loads(double t)
        {
            if(t<=FieldStart)return new RangeSample{Nose=AmbientK,Deflector=AmbientK,Tile=AmbientK,
                Skirt=AmbientK,Bent=AmbientK};
            if(rangeHistory==null)CalculateRange();
            double at=Clamp((t-FieldStart)*FieldHz,0,rangeHistory.Length-1);
            int j=Math.Min(rangeHistory.Length-2,(int)at);
            return RangeSample.Interpolate(rangeHistory[j],rangeHistory[j+1],at-j);
        }
        void CalculateRange()
        {
            var env=new RangeSolver();
            rangeHistory=new RangeSample[(int)((FieldEnd-FieldStart)*FieldHz)+1];
            rangeHistory[0]=new RangeSample{Nose=AmbientK,Deflector=AmbientK,Tile=AmbientK,
                Skirt=AmbientK,Bent=AmbientK};
            for(int k=1;k<rangeHistory.Length;k++){
                double time=FieldStart+(k-.5)/FieldHz;
                env.Integrate(time,1.0/FieldHz,Interpolate(main,Math.Max(0,time)));
                rangeHistory[k]=env.Result;
            }
        }
    }
}
