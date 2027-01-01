using System;
using System.Globalization;
using System.IO;
using Wspace.Flight;
using Wspace.Planets;
using static Wspace.Flight.FlightMath;

namespace Sol.Film
{
    // Lens path tests run in a small standalone CLR. The sampler is the
    // actual game's map stack, without the optional urban roof envelope.
    public static class LensCheck
    {
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        public static void InvalidInputs()
        {
            var first=new PlanetView(0,13.5,171,80,88,-8,36);
            string[] reject={
                "0,14,1,35,88,-9,51,0,0","12,-13.5,-9,35,88,-9,51,0,0",
                "4,120,-179,35,88,-9,51,0,0","4,14,-179,35,88,-9,51,-10",
                "4,14,-179,NaN,88,-9,51,-10,2","4,14,-179,35,88,-9,51,-10,182"
            };
            foreach(string s in reject){
                try{new GeographicDolly(first,s,(i,a,b)=>0);}
                catch(ArgumentException){continue;}
                throw new InvalidOperationException("Accepted invalid camera");
            }
            var diagonal=new GeographicDolly(new PlanetView(0,0,179.99995,80,359,-8,36),
                "2,0,-179.99995,20,1,-1,38,179,-179",(i,a,b)=>0);
            var centre=diagonal.At(1,out var bank);
            if(Math.Abs(Math.Abs(centre.Longitude)-180)>1e-9 || Math.Abs(centre.Heading-360)>1e-9 ||
                Math.Abs(bank-180)>1e-9 || Math.Abs(centre.Clearance-40)>1e-8)
                throw new InvalidOperationException("Camera wrapping");
        }
        public static string Run(string maps,string name,string start,string travel,string utc,int companion,int subframes)
        {
            string[] argv=travel.Split(',');
            double seconds=double.Parse(argv[0],Inv);
            if(!PlanetView.TryRead(start,out var v) ||
               !PlanetView.TryRead(v.Body+","+string.Join(",",argv,1,6),out var last))
                throw new ArgumentException(start+" / "+travel);
            int body=v.Body;
            using var surface=new PlanetSurface(new PlanetArchive(maps,body));
            surface.Prime(PlanetPilot.Direction(v.Latitude,v.Longitude),true,48);
            var lens=new GeographicDolly(v,travel,surface.Elevation);
            double S(PlanetView pose)=>pose.Clearance+surface.Elevation(body,pose.Latitude,pose.Longitude);
            double a=S(v)-v.Clearance,b=S(last)-last.Clearance;
            var before=lens.At(-1,out _);
            var after=lens.At(seconds+1,out _);
            if(before.ToString()!=v.ToString() || after.ToString()!=last.ToString())throw new ArithmeticException(name);
            double min=double.PositiveInfinity,clipping=0,maximum=0;
            var position=PlanetPilot.Direction(before.Latitude,before.Longitude);
            int wraps=0;
            for(int i=0;i<subframes;i++){
                double s=(i+.5)/subframes;
                double u=Mix(s,Ease(s),.3);
                var shot=lens.At(seconds*s,out double bank);
                var d=PlanetPilot.Direction(shot.Latitude,shot.Longitude);
                double l2=(d.X-position.X)*(d.X-position.X)+(d.Y-position.Y)*(d.Y-position.Y)+(d.Z-position.Z)*(d.Z-position.Z);
                if(!Finite(bank) || !Finite(shot.Clearance) || !Finite(shot.Heading) || !Finite(l2) ||
                    shot.Clearance<PlanetPilot.Lowest(body)-1e-8 || Math.Abs(shot.Latitude)>90)throw new ArithmeticException(name);
                double target=Mix(a,b,u)+Math.Exp(Mix(Math.Log(v.Clearance),Math.Log(last.Clearance),u));
                clipping=Math.Max(clipping,Math.Abs(S(shot)-target));
                min=Math.Min(min,shot.Clearance);
                maximum=Math.Max(maximum,Math.Sqrt(l2));
                if(Math.Abs(before.Longitude-shot.Longitude)>180)wraps++;
                before=shot;position=d;
            }
            if(maximum>.01 || wraps!=(name=="water"?1:0))throw new ArithmeticException(name+" origin");
            string alignment=body==8?"":Alignment.Check(start,travel,companion,utc);
            string[] info=alignment.Split(',');
            if(companion>=0){
                for(int i=0;i<5;i++){
                    double Value(int j)=>double.Parse(info[4+i*5+j],Inv);
                    if(Value(0)<.01 || Value(0)>.99 || Value(1)<.02 || Value(1)>.98 ||
                       Value(2)<.03 || Value(3)<=0 || Value(4)<=0)
                        throw new InvalidOperationException(name+" companion "+alignment);
                }
            }
            return string.Format(Inv,"{0},{1},{2},{3:F4},{4:F6},{5:G8},{6},{7}",
                name,body,subframes,min,clipping,maximum,wraps,alignment);
        }
    }
}
