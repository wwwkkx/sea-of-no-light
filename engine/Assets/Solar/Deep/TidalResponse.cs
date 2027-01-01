using System;

namespace Wspace
{
    // Geodesic deviation in the craft's rest frame. The static Ellis
    // spacetime has zero time-space curvature; geodesic motion through its
    // curved spatial sections generates a non-zero electric tidal tensor.
    internal static class TidalResponse
    {
        internal const int Count=4096;
        internal const double Spin=.93,MassSeconds=492.549095;
        static readonly ArrayLoad[] Through=Integrate(Count);
        internal readonly struct Bracket
        {
            internal readonly double X,Y,Z;
            internal Bracket(double x,double y,double z){X=x;Y=y;Z=z;}
        }
        static readonly Bracket[] Mount=IntegrateBracket();
        internal static readonly double ProperRate=Ellis.PerSecond/Math.Sqrt(1-Ellis.Beta*Ellis.Beta);

        // With the flight direction along ship Y, the eigenvectors are
        // the transverse in-plane direction and the normal to the orbit.
        // Both are parallel along this geodesic. Bank rotates the array
        // off those axes. Units 1/second² of proper time.
        internal static void EllisGradients(double l,double impact,double bank,
            out double normal,out double cross,out double stretch)
        {
            double u=1/(1+l*l);
            double radial=Ellis.PerSecond*Ellis.PerSecond*u*u/(1-Ellis.Beta*Ellis.Beta);
            double polar=radial*(1-2*impact*impact*u);
            double c=Math.Cos(bank),s=Math.Sin(bank);
            stretch=radial*c*c+polar*s*s;
            cross=(radial-polar)*s*c;
            normal=radial*s*s+polar*c*c;
        }
        internal static double Bank(double arc)
        {
            if(arc<Ellis.ToWing)return 38-24*arc/Ellis.ToWing;
            if(arc<=Ellis.ToReturn)return 14;
            return 14-27*(arc-Ellis.ToReturn)/(Ellis.FullArc-Ellis.ToReturn);
        }
        internal static ArrayLoad[] Integrate(int entries)
        {
            var data=new ArrayLoad[entries+1];
            double ds=Ellis.FullArc/entries;
            double dt=ds*Math.Sqrt(1-Ellis.Beta*Ellis.Beta)/Ellis.PerSecond;
            var traveller=Ellis.Mission(0);
            var flex=new ElasticMode();
            var cant=new ElasticMode();
            double lever=ArrayLoad.Beam+LaunchMesh.CellRoot;
            for(int i=1;i<=entries;i++){
                traveller.Advance(.5*ds);
                double bank=Bank((i-.5)*ds)*Math.PI/180;
                EllisGradients(traveller.L,traveller.Impact,bank,out _,out var cross,out var along);
                double x=ArrayLoad.Beam*ArrayLoad.PhiS+ArrayLoad.Root*ArrayLoad.Phi;
                const double rake=.119;
                double load=cross*x*Math.Cos(rake)/ArrayLoad.Phi2;
                flex.Advance(dt,load,ArrayLoad.FlexHz,ArrayLoad.FlexDamping);
                double inPlane=-Math.Sin(rake)*along*(Math.Cos(rake)+1.5*2.32/lever);
                cant.Advance(dt,inPlane,ArrayLoad.YokeHz,ArrayLoad.YokeDamping);
                data[i]=new ArrayLoad(flex.X,0,cant.X);
                traveller.Advance(.5*ds);
            }
            return data;
        }
        // Small-angle rotation of a camera on a 5.1 m inspection boom.
        // The camera head feels differential acceleration T*d relative to
        // the pin. For an end mass use torque / inertia = d x (T*d) / d².
        // These frequencies are a rig design assumption, not wormhole data.
        static Bracket[] IntegrateBracket()
        {
            var outboard=new Bracket[Count+1];
            double ds=Ellis.FullArc/Count,dt=ds*Math.Sqrt(1-Ellis.Beta*Ellis.Beta)/Ellis.PerSecond;
            var traveller=Ellis.Mission(0);
            var yaw=new ElasticMode();var pitch=new ElasticMode();var roll=new ElasticMode();
            const double dx=.17,dy=-3.56,dz=3.71;
            const double inertia=dx*dx+dy*dy+dz*dz;
            for(int i=1;i<=Count;i++){
                traveller.Advance(.5*ds);
                double bank=Bank((i-.5)*ds)*Math.PI/180;
                EllisGradients(traveller.L,traveller.Impact,bank,out var normal,out var cross,out var radial);
                double ax=radial*dx+cross*dz,az=cross*dx+normal*dz;
                pitch.Advance(dt,dy*az/inertia,.538,.073);
                yaw.Advance(dt,(dz*ax-dx*az)/inertia,.422,.061);
                roll.Advance(dt,-dy*ax/inertia,.376,.054);
                outboard[i]=new Bracket(pitch.X,yaw.X,roll.X);
                traveller.Advance(.5*ds);
            }
            return outboard;
        }
        internal static Bracket Camera(double arc)
        {
            double sample=Math.Max(0,Math.Min(Count,arc*(Count/Ellis.FullArc)));
            int i=Math.Min(Count-1,(int)sample);
            var a=Mount[i];var b=Mount[i+1];double u=sample-i;
            return new Bracket(a.X+(b.X-a.X)*u,a.Y+(b.Y-a.Y)*u,a.Z+(b.Z-a.Z)*u);
        }
        internal static ArrayLoad At(double arc)
        {
            double sample=Math.Max(0,Math.Min(Count,arc*(Count/Ellis.FullArc)));
            int index=Math.Min(Count-1,(int)sample);
            return ArrayLoad.Between(Through[index],Through[index+1],sample-index);
        }

        // Marck tidal eigenvalues for the E=1, Lz=Q=0 plunge. Rotating
        // the parallel frame leaves them invariant. At the equator the
        // tensile gradient reduces to (2+3a²/r²)/(r³ M²).
        internal static double KerrStretch(double r,double thetaDeg=71.8)
        {
            double h=Spin*Math.Cos(thetaDeg*Math.PI/180);
            double r2=r*r,h2=h*h,s=r2+h2,k=Spin*Spin;
            double inv=1/(s*s*s*MassSeconds*MassSeconds);
            double e=inv*r*(r2-3*h2);
            double b=inv*h*(3*r2-h2);
            double w=(k-h2)/s;
            double separation=Math.Sqrt(e*e+4*w*(1+w)*(e*e+b*b));
            return .5*(e+3*separation);
        }
    }
}
