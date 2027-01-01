using System;
using static Wspace.LaunchMath;

namespace Wspace
{
    // Exact update for a damped second-order mode with constant forcing
    // during the interval. Inputs and time are SI in the hardware frame.
    internal struct ElasticMode
    {
        internal double X,Rate;
        internal void Advance(double dt,double forcing,double hz,double damping)
        {
            double w=Tau*hz,z=damping*w,k=w*Math.Sqrt(1-damping*damping);
            double decay=Math.Exp(-z*dt),c=decay*Math.Cos(k*dt),s=decay*Math.Sin(k*dt)/k;
            double target=forcing/(w*w),x=X-target;
            X=target+c*x+s*(Rate+z*x);
            Rate=c*Rate-s*(w*w*x+z*Rate);
        }
    }

    // Motion on four rigid, pin-connected leaves. Bow is the deflection
    // normal to the panels, in metres. Skew is the rotation of the yoke,
    // in radians. The modes are scenario parameters, not hardware ratings.
    internal readonly struct ArrayLoad
    {
        internal const double Beam=4*LaunchMesh.CellSpan,Root=2.32+LaunchMesh.CellRoot;
        internal const double FlexHz=.49,YokeHz=1.13,FlexDamping=.079,YokeDamping=.058;
        internal const double Phi2=33.0/140,Phi=3.0/8,PhiS=11.0/40;
        internal readonly double Bow,Skew,Scissor;
        internal ArrayLoad(double common,double skew,double row)
        { Bow=common; Skew=skew; Scissor=row; }

        // Shape x²(3-x)/2, clamped at the root. Integrate slope over each
        // real panel and apply it before advancing to the next knuckle.
        static double Shape(double x)=>x*x*(3-x)*.5;
        internal double Angle(int port,int j)
        {
            double step=Shape(.25*(j+1))-Shape(.25*j);
            return Math.Asin(Clamp(-port*Bow*step/LaunchMesh.CellSpan,-.35,.35));
        }
        internal static ArrayLoad Between(ArrayLoad a,ArrayLoad b,double f)
            =>new ArrayLoad(Mix(a.Bow,b.Bow,f),Mix(a.Skew,b.Skew,f),Mix(a.Scissor,b.Scissor,f));

        // Eigenvalue bound on the normal displacement in a slowly varying
        // field. Used when the forcing period is hours rather than seconds.
        internal static double Bound(double gradient)
            =>gradient*(Root*Phi+Beam*PhiS)/(Phi2*Math.Pow(Tau*FlexHz,2));
    }

    internal sealed partial class LaunchTrajectory
    {
        // The actual thrust history of the departure burn drives the hinge
        // in the plane of the array. Integrate once and keep a small seekable 30 Hz table.
        const int ResponseRate=30;
        readonly float[] deflections=new float[ResponseRate*(CoupledSeconds+CoastSeconds)+1];
        // The array drive uses a 32 s command with zero velocity and
        // acceleration on the stops. A compliant root is driven by angular
        // acceleration. Apply the computed load equally to mirrored yokes.
        const int SpreadSeconds=32,ServoHz=120;
        readonly float[] linkResponse=new float[ServoHz*(SpreadSeconds+14)+1];
        internal static double ArrayProgress(double mission)=>Clamp((mission-Release-4)/SpreadSeconds,0,1);
        internal static double ArrayStroke(double fraction)=>Lift(.012,.858,fraction);
        internal ArrayLoad DeployResponse(double t)
        {
            double u=(t-Release-4)*ServoHz;
            if(u<=0 || u>=linkResponse.Length-1)return default;
            int k=(int)u;
            return new ArrayLoad(0,0,Mix(linkResponse[k],linkResponse[k+1],u-k));
        }
        void PrepareWings()
        {
            double command(double tick)=>.119*ArrayStroke(tick/(SpreadSeconds*ServoHz));
            var yoke=new ElasticMode();
            for(int i=1;i<linkResponse.Length;i++){
                double a=command(i+.5)+command(i-1.5)-2*command(i-.5);
                yoke.Advance(1.0/ServoHz,-a*ServoHz*ServoHz,ArrayLoad.YokeHz,ArrayLoad.YokeDamping);
                linkResponse[i]=(float)yoke.X;
            }
            var bend=new ElasticMode();
            for(int i=1;i<deflections.Length;i++){
                int k=(i-1)*Hz/ResponseRate;
                double accel=k<BurnTicks?transfer[k].Force:0;
                // Uniform in-plane forcing. Moment / rotational inertia of
                // a uniform leaf train on the root pivot gives 3a/(2L).
                bend.Advance(1.0/ResponseRate,-1.5*accel/(ArrayLoad.Beam+LaunchMesh.CellRoot),
                    ArrayLoad.YokeHz,ArrayLoad.YokeDamping);
                deflections[i]=(float)bend.X;
            }
        }
        internal ArrayLoad WingState(double mission)
        {
            if(mission<Departure)return default;
            double at=Clamp((mission-Departure)*ResponseRate,0,deflections.Length-1);
            int j=Math.Min(deflections.Length-2,(int)at);
            return new ArrayLoad(0,Mix(deflections[j],deflections[j+1],at-j),0);
        }
    }
}
