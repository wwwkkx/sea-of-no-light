using System;

namespace Wspace
{
    /// <summary>
    /// Massless symmetric Ellis geometry. Proper radius l is signed. The
    /// sphere at l=0 has finite area 4 pi a^2. Both infinities share angular
    /// coordinates. Units here are a (length) and a/c (time).
    /// </summary>
    internal static class Ellis
    {
        // A scenario choice, never an astronomical observation.
        internal const double ThroatKm=180000;
        internal const double LightSpeed=299792.458;
        // The scrub controls select a point on the same trajectory. Changing
        // playback speed never changes the local speed or the moving camera.
        internal const double PerSecond=.56;
        internal const double Beta=PerSecond*ThroatKm/LightSpeed;
        internal static double Areal(double l) => Math.Sqrt(1+l*l);
        internal static double Critical(double l) => Math.Atan2(1,Math.Abs(l));

        // Off-axis mission. Arc lengths from the positive square root of
        // ds/dl = sqrt((1+l^2)/(1+l^2-b^2)), in throat radii.
        internal const double MissionStart=-10.95, MissionImpact=.724;
        internal const double ToWing=8.0629692818, ToReturn=15.2727281106, FullArc=23.9276980037;
        internal static Traveller Mission(double arc,bool returning=false)
        {
            var t=new Traveller();
            t.Aim(MissionStart,MissionImpact);
            if(returning){
                // Time reversal must retain the accumulated angle. Starting
                // on the far pole with angle zero would choose another sky.
                t.Advance(FullArc);
                t.Distance=0;t.RadialRate=-t.RadialRate;t.Impact=-t.Impact;
            }
            if(arc!=0)t.Advance(arc);
            return t;
        }

        // Symmetric elliptic integral R_F. The same duplication process
        // is used by the shader in single precision. The singular separatrix
        // has no image at infinity and is handled explicitly in the shader.
        internal static double RF(double x,double y,double z)
        {
            if(x<0 || y<0 || z<=0 || x+y==0)return double.PositiveInfinity;
            for(int i=0;i<24;i++){
                double m=(x+y+z)/3;
                double a=(m-x)/m, b=(m-y)/m, d=-a-b;
                if(Math.Max(Math.Abs(a),Math.Abs(b))<.00075) {
                    double e2=a*b-d*d, e3=a*b*d;
                    return (1+(-.1+e2/24-3*e3/44)*e2+e3/14)/Math.Sqrt(m);
                }
                double p=Math.Sqrt(x),q=Math.Sqrt(y),r=Math.Sqrt(z);
                double lambda=p*q+r*(p+q);
                x=(x+lambda)*.25; y=(y+lambda)*.25; z=(z+lambda)*.25;
            }
            throw new ArithmeticException("Elliptic integral outside camera range");
        }

        // kr is the cosine along increasing l, measured in the static tetrad.
        // Return the full angle, including all windings, with no painted rim.
        internal static double Sweep(double l,double kr,out int infinity)
        {
            kr=Math.Min(1,Math.Max(-1,kr));
            double r2=1+l*l;
            double q=r2*(1-kr*kr);
            if(q<1){
                infinity=kr<0?-1:1;
                double s=l/Math.Sqrt(r2);
                return Math.Sqrt(q)*(RF(0,1-q,1)-infinity*s*RF(1/r2,1-q*s*s,1));
            }
            infinity=l<0?-1:1;
            if(q==1){
                if(kr*l>0)return .5*Math.Log((1+Math.Sqrt(r2))/(Math.Sqrt(r2)-1));
                infinity=0;
                return double.PositiveInfinity;
            }
            double c2=(q-1)/(l*l);
            double t=Math.Sqrt(Math.Max(0,1-c2));
            return RF(0,(q-1)/q,1)-Math.Sign(kr*l)*t*RF(c2,1-t*t/q,1);
        }

        /// <summary>
        /// Geodesic in its invariant orbital plane, parameterized by spatial
        /// arc length. The ultrastatic metric makes speed constant for all
        /// freely falling observers. d²l/ds² = b² l / (l²+1)².
        /// </summary>
        internal struct Traveller
        {
            internal double L, RadialRate, Impact, Angle, Distance;
            double criticalOrigin;

            internal void Aim(double start,double impact)
            {
                double r=Areal(start);
                if(!(Math.Abs(impact)<=r) || !(Math.Abs(start)>1e-9))
                    throw new ArgumentOutOfRangeException(nameof(impact));
                L=start;
                Angle=Distance=0;
                Impact=impact;
                RadialRate=-Math.Sign(start)*Math.Sqrt(Math.Max(0,1-impact*impact/(1+L*L)));
                criticalOrigin=Math.Abs(impact)==1?start:0;
            }
            internal void Set(double l,double incidence)
            {
                criticalOrigin=0; L=l; Angle=Distance=0;
                RadialRate=Math.Cos(incidence); Impact=Areal(l)*Math.Sin(incidence);
            }
            internal double NormSquared => RadialRate*RadialRate+Impact*Impact/(1+L*L);
            internal double ProperSeconds(double beta)
            {
                if(beta<=0 || beta>=1)throw new ArgumentOutOfRangeException(nameof(beta));
                return Distance*ThroatKm/LightSpeed*Math.Sqrt(1-beta*beta)/beta;
            }
            double Force(double l) => Impact*Impact*l/((1+l*l)*(1+l*l));
            double Turn(double l) => Impact/(1+l*l);
            internal void Advance(double distance)
            {
                if(criticalOrigin!=0){
                    // On the separatrix roundoff in a long numerical orbit
                    // eventually picks a random exit. Solve the exact first
                    // integral in log |l|. The throat is approached forever.
                    Distance+=distance;
                    double r0=Areal(criticalOrigin);
                    double target=r0+Math.Log(Math.Abs(criticalOrigin)/(1+r0))-Distance;
                    double x=target>1?Math.Log(target):target-1+Math.Log(2);
                    for(int i=0;i<8;i++){
                        double r=Areal(Math.Exp(x));
                        x-=(r+x-Math.Log(1+r)-target)/r;
                    }
                    L=Math.Sign(criticalOrigin)*Math.Exp(x);
                    double radius=Areal(L);
                    RadialRate=-L/radius;
                    Angle=Impact*(Distance+radius-r0);
                    return;
                }
                if(Impact==0){L+=distance*RadialRate; Distance+=distance;return;}
                int n=Math.Max(1,(int)Math.Ceiling(Math.Abs(distance)*80));
                double h=distance/n;
                for(int i=0;i<n;i++){
                    double v1=RadialRate, a1=Force(L);
                    double l2=L+.5*h*v1, v2=v1+.5*h*a1, a2=Force(l2);
                    double l3=L+.5*h*v2, v3=v1+.5*h*a2, a3=Force(l3);
                    double l4=L+h*v3, v4=v1+h*a3, a4=Force(l4);
                    Angle+=h*(Turn(L)+2*Turn(l2)+2*Turn(l3)+Turn(l4))/6;
                    L+=h*(v1+2*v2+2*v3+v4)/6;
                    RadialRate+=h*(a1+2*a2+2*a3+a4)/6;
                }
                Distance+=distance;
            }
        }
    }
}
