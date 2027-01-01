using System;
using System.Globalization;
using System.IO;
using Wspace.Flight;
using static Wspace.Flight.SkyEphemeris;

namespace Sol.Film
{
    // Pick a real ephemeris time for a desired photographic condition.
    // No change to body orientation, natural satellites or sky at render time.
    public static class Almanac
    {
        const double rad=Math.PI/180;
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static double Wrap(double a) => a-360*Math.Floor((a+180)/360);
        public static void Start(string archive) {
            Install(File.ReadAllBytes(Path.Combine(archive,"SolAstroOrbits.bytes")));
            InstallMoons(File.ReadAllBytes(Path.Combine(archive,"SolAstroMoons.bytes")));
        }
        public static string Choose(string shot,int body,double lat,double lon,double height,
            double aimAlt,double aimAz,int other=-1,double otherAlt=0,double phase=0,
            int from=2027,int until=2028)
        {
            D3 normal=PlanetPilot.Direction(lat,lon);
            D3 east=new D3(Math.Cos(rad*lon),0,Math.Sin(rad*lon));
            D3 north=Cross(east,normal);
            double best=double.MaxValue;
            double bestDay=0;
            string report="";
            void Visit(double day)
            {
                var axes=Fixed(body,day);
                D3 eye=Position(body,day)+axes.ToSky((Celestial.Radius(body)+height)*normal);
                D3 sun=Unit(-1*eye);
                D3 local=axes.ToBody(sun);
                double el=Math.Asin(Dot(normal,local))/rad;
                double az=Math.Atan2(Dot(east,local),Dot(north,local))/rad;
                double elErr=(el-aimAlt)/Math.Max(1,Math.Min(5,aimAlt/3.3));
                double azErr=Wrap(az-aimAz)/12;
                double loss=elErr*elErr+azErr*azErr;
                double alt=0,bearing=0,lit=0;
                if(other>=0){
                    var site=Observe(other,eye,day);
                    D3 target=axes.ToBody(site.Direction);
                    alt=Math.Asin(Dot(normal,target))/rad;
                    bearing=Math.Atan2(Dot(east,target),Dot(north,target))/rad;
                    lit=.5+.5*Dot(Unit(site.Target),site.Direction);
                    loss+=Math.Pow((alt-otherAlt)/2,2)+Math.Pow(Math.Max(0,phase-lit)*20,2);
                }
                if(loss<best){
                    best=loss;
                    bestDay=day;
                    report=string.Format(Inv,"{0},{1},{2},{3},{4:yyyy-MM-ddTHH:mm:ssZ},{5:F2},{6:F2},{7:F2},{8:F2},{9:F3},{10:F3}",
                        shot,body,lat,lon,Date(day),el,Wrap(az+180)+180,alt,Wrap(bearing+180)+180,lit,best);
                }
            }
            if(from<2024 || until>2044 || until<=from)throw new ArgumentOutOfRangeException(nameof(from));
            double day0=Day(new DateTime(from,1,1,0,0,0,DateTimeKind.Utc));
            double day1=Day(new DateTime(until,1,1,0,0,0,DateTimeKind.Utc));
            double step=body==9 || body==2 || body==3?.337:47.0/1440;
            for(double d=day0;d<day1;d+=step)Visit(d);
            for(int j=0;j<3;j++){
                double start=bestDay-step;
                for(int k=0;k<=40;k++){
                    double d=start+step*k/20;
                    if(d>=day0 && d<day1)Visit(d);
                }
                step*=.061;
            }
            return report;
        }
    }
}
