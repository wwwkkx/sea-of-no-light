using System;

namespace Wspace
{
    // Infall source used by tools/dark/navigation/infall.py. t at the
    // telescope is based on photon arrival times. The clock on board
    // integrates proper time from the independently matched emission radius.
    internal static class ClockPhysics
    {
        internal const double SecondsPerM=492.549094764;
        internal const double KerrA=.93, Start=13.7, Latitude=18.2;
        const double A2=KerrA*KerrA;
        static readonly double Z=Math.Sin(Latitude*Math.PI/180);
        static double Lapse(double r) =>
            (r*r+A2*Z*Z)/Math.Sqrt(2*r*(r*r+A2));

        internal static double ProperSeconds(double radius)
        {
            if(!(radius>=1+Math.Sqrt(1-A2) && radius<Start))return 0;
            // Composite Gauss-Legendre rule, symmetric point pairs.
            double h=(Start-radius)/16, value=0;
            for(int i=0;i<8;i++){
                double r=radius+(2*i+1)*h;
                double small=.3399810435848563*h, large=.8611363115940526*h;
                value+=.6521451548625461*(Lapse(r-small)+Lapse(r+small))+
                       .3478548451374539*(Lapse(r-large)+Lapse(r+large));
            }
            return value*h*SecondsPerM;
        }
    }
}
