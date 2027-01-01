using System;
using Wspace.Flight;

namespace Wspace
{
    /// <summary>
    /// Local arcs of the patched-conic mission. Evaluate hyperbolic anomaly
    /// from elapsed physical seconds. Camera time never feeds the integrator.
    /// Positions are planetocentric kilometres, velocities km/s, ICRS axes.
    /// </summary>
    internal readonly struct Flyby
    {
        internal readonly double Day, Radius, Mu, A, E, Scale, Transverse;
        internal readonly D3 Radial, Tangent, Sun, Pole, Velocity;

        internal Flyby(double day, double radius, double mu, double a, double e,
            D3 radial, D3 forward, D3 sun, D3 pole, D3 velocity)
        {
            Day=day; Radius=radius; Mu=mu; A=a; E=e;
            Radial=radial; Tangent=forward; Sun=sun; Pole=pole; Velocity=velocity;
            Scale=a*Math.Sqrt(a/mu);
            Transverse=Math.Sqrt(e*e-1);
        }

        internal double Periapsis => A*(E-1);
        internal double Excess => Math.Sqrt(Mu/A);
        internal double Bend => 2*Math.Asin(1/E);

        internal void At(double seconds, out D3 r, out D3 v)
        {
            double m=seconds/Scale;
            double x=Math.Abs(m)/E;
            double h=Math.Sign(m)*Math.Log(x+Math.Sqrt(x*x+1));
            for(int iteration=0;iteration<14;iteration++){
                double d=(E*Math.Sinh(h)-h-m)/(E*Math.Cosh(h)-1);
                h-=d;
                if(Math.Abs(d)<2e-14)break;
            }
            double sh=Math.Sinh(h), ch=Math.Cosh(h);
            r=A*((E-ch)*Radial+Transverse*sh*Tangent);
            v=Excess/(E*ch-1)*(-sh*Radial+Transverse*ch*Tangent);
        }
    }
}
