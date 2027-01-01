using System;

namespace Wspace.Flight
{
    public enum AirSource
    {
        Vacuum, Star, Space, Reference, Profile, Extension, Fit
    }

    /// <summary>One representative atmospheric column per body. No live local weather data.</summary>
    public static partial class AirColumn
    {
        public readonly struct Sample
        {
            public readonly double Pressure, Kelvin, Density, ScaleHeight, Solar;
            public readonly AirSource Source;
            public bool InRange => Source!=AirSource.Vacuum && Source!=AirSource.Space && Source!=AirSource.Star;
            internal Sample(AirSource source,double p=0,double k=0,double density=0,double scale=1,double net=1)
            {
                Source=source;
                Pressure=p;
                Kelvin=k;
                Density=density;
                ScaleHeight=scale;
                Solar=net;
            }
        }

        // Altitudes above the model datum. Gas and ice giant zeroes represent
        // the nominal 1 bar radius, not a solid, flyable terrain layer.
        static readonly double[] G={9.80665,3.71,8.87,0,23.27,9.06,8.69,11.0,0,0};
        static readonly double[] Mass={28.9644,43.49,43.45,0,2.22,2.07,2.64,2.61,0,0};
        public static double Limit(int body)
        {
            var profile=(uint)body<Profiles.Length?Profiles[body]:null;
            return profile==null?0:profile[profile.Length-4];
        }
        public static double FirstProfile(int body) => body==1?7832.6:body==2?35700:0;
        public static double LastProfile(int body) => body==4?18508:Limit(body);
        public static Sample Read(int body,double datum)
        {
            if(!FlightMath.Finite(datum) || (uint)body>=Profiles.Length)return new Sample(AirSource.Space);
            var p=Profiles[body];
            if(p==null)return new Sample(body==8?AirSource.Star:AirSource.Vacuum);
            int low=0,high=p.Length/4-1;
            double h=FlightMath.Clamp(datum,-16000,Limit(body)+800000);
            while(high-low>1){
                int mid=(low+high)>>1;
                if(p[mid*4]<=h)low=mid;
                else high=mid;
            }
            int i=low*4;
            double u=(h-p[i])/(p[i+4]-p[i]);
            double weight=FlightMath.Unit(u);
            double kelvin=FlightMath.Mix(p[i+2],p[i+6],weight);
            double specific=8314.462618/Mass[body];
            double scale=specific*kelvin/G[body];
            double logP=FlightMath.Mix(p[i+1],p[i+5],weight);
            if(u<0)logP+=(p[i]-h)/scale;
            else if(u>1)logP+=(p[i+4]-h)/scale;
            double pressure=Math.Exp(logP);
            var source=datum>Limit(body)?AirSource.Space:
                datum<FirstProfile(body) || datum>LastProfile(body)?AirSource.Extension:
                body==0?AirSource.Reference:body==1 || body==2 || body==4?AirSource.Profile:AirSource.Fit;
            return new Sample(source,pressure,kelvin,pressure/(specific*kelvin),scale,
                FlightMath.Mix(p[i+3],p[i+7],weight));
        }

        // Normalised display layer between 10 and 40 km. This shape and
        // column amount are reference assumptions, not a local ozone forecast.
        public static void Ozone(double height,out double fractionPerMetre,out double above)
        {
            double x=FlightMath.Unit((height-10000)/30000);
            double t=x*(1-x);
            fractionPerMetre=t*t*.001;
            above=1-x*x*x*(10+x*(6*x-15));
        }

        // A small, dimensionless interpolation for the renderer. Use the sky
        // profile only at close range and maintain an analytic extension above
        // the last point to avoid switching optics at the instrument cutoff.
        public static double Fraction(int body, double pressure)
        {
            return pressure/(body==2?9.2e6:body==1?610:body==0?101325:100000);
        }
    }
}
