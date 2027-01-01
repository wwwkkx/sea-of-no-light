using System;
using System.Globalization;
using Wspace.Flight;
using Wspace.Planets;
using static Wspace.Flight.SkyEphemeris;

namespace Sol.Film
{
    // Schedule a real observation. Projection uses the player camera and
    // a spherical horizon, without local mountains, haze or intervening rings.
    // UTC includes the light-time adjustment in SkyEphemeris.Observe.
    public static class Alignment
    {
        const double Rad=Math.PI/180;
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static double Wrap(double a)=>a-360*Math.Floor((a+180)/360);
        readonly struct Frame
        {
            internal readonly int Host;
            internal readonly D3 Up,East,North,Forward,Right,Top,Point;
            internal readonly double Half,Horizon,Offset;
            internal Frame(PlanetView v,double roll,double seconds)
            {
                Host=v.Body;
                Offset=seconds/86400.0;
                Up=PlanetPilot.Direction(v.Latitude,v.Longitude);
                East=new D3(Math.Cos(v.Longitude*Rad),0,Math.Sin(v.Longitude*Rad));
                North=Cross(East,Up);
                Point=(Celestial.Radius(Host)+v.Clearance)*Up;
                Horizon=Math.Asin(Celestial.Radius(Host)/Length(Point));
                var frame=FlightFrame.Create(new Pose{H=v.Clearance,Yaw=v.Heading,Pitch=v.Pitch,
                    Roll=roll,Fov=v.Fov},v.Body,0,0,0,0,.5,0,true);
                Forward=Body(frame.Forward);
                Right=Body(frame.Right);
                Top=Body(frame.Up);
                Half=Math.Tan(v.Fov*.5*Rad);
            }
            D3 Body(D3 p)=>p.X*East+p.Y*Up+p.Z*North;
            internal D3 Eye(double day,out Axes axes)
            {
                day+=Offset;
                axes=Fixed(Host,day);
                return Position(Host,day)+axes.ToSky(Point);
            }
            internal void Light(D3 eye,Axes axes,out double el,out double az)
            {
                var body=axes.ToBody(Unit(-1*eye));
                el=Math.Asin(Dot(body,Up))/Rad;
                az=Wrap(Math.Atan2(Dot(body,East),Dot(body,North))/Rad+180)+180;
            }
            internal CameraSample Project(double day,int id)
            {
                var eye=Eye(day,out var basis);
                var place=Observe(id,eye,day+Offset);
                var d=basis.ToBody(place.Direction);
                double z=Dot(d,Forward);
                double width=Radius(id)/place.Distance;
                double above=Math.Acos(Math.Min(1,-Dot(d,Up)))-Horizon-width;
                var light=Unit(-1*place.Target);
                double illuminated=.5-.5*Dot(light,place.Direction);
                if(id>=9){
                    var relative=Relative(id,place.Emission);
                    if(Dot(relative,light)<0 && Length(Cross(relative,light))<Radius(Parent[id]))
                        illuminated=0;
                }
                return new CameraSample {
                    X=z>0?.5+.28125*Dot(d,Right)/(Half*z):-9,
                    Y=z>0?.5-.5*Dot(d,Top)/(Half*z):-9,
                    Lit=illuminated,Gap=above/Rad, Diameter=2160*width/Half/Math.Max(.12,z)
                };
            }
        }
        public struct CameraSample
        {
            public double X,Y,Lit,Gap,Diameter;
            public bool Visible=>X>.014 && X<.986 && Y>.03 && Y<.97 && Gap>0 && Lit>.04;
            public override string ToString()=>string.Format(Inv,"{0:F3},{1:F3},{2:F2},{3:F2},{4:F1}",X,Y,Lit,Gap,Diameter);
        }
        static Frame[] Views(string start,string end)
        {
            if(!PlanetView.TryRead(start,out var v))throw new ArgumentException(start);
            var move=new GeographicDolly(v,end,(a,b,c)=>0);
            var shots=new Frame[5];
            double length=double.Parse(end.Split(',')[0],Inv);
            for(int j=0;j<5;j++){
                double t=length*j*.25;
                var pose=move.At(t,out double bank);
                shots[j]=new Frame(pose,bank,t);
            }
            return shots;
        }
        static string Describe(Frame[] views,int id,double day)
        {
            var m=views[2];
            m.Light(m.Eye(day,out var axes),axes,out double alt,out double az);
            string s=string.Format(Inv,"{0:yyyy-MM-ddTHH:mm:ssZ},{1},{2:F2},{3:F2}",Date(day).AddMilliseconds(500),id,alt,az);
            if(id>=0)foreach(var f in views)s+=","+f.Project(day,id);
            return s;
        }
        public static string Check(string start,string end,int id,string utc)
        {
            double day=Day(DateTime.Parse(utc,Inv,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal));
            return Describe(Views(start,end),id,day);
        }
        public static string Search(string start,string end,int id,double el,double az,
            double x,double y,int from=2024,int until=2044)
        {
            var shots=Views(start,end);
            var m=shots[2];
            if(from<2024 || until>2044 || until<=from)throw new ArgumentOutOfRangeException(nameof(from));
            double begin=Day(new DateTime(from,1,1,0,0,0,DateTimeKind.Utc));
            double finish=Day(new DateTime(until,1,1,0,0,0,DateTimeKind.Utc));
            double best=1e12,choice=0;
            void Visit(double d)
            {
                if(d<begin || d>=finish)return;
                m.Light(m.Eye(d,out var axes),axes,out double a,out double b);
                double score=Math.Pow((el-a)/7,2)+Math.Pow(Wrap(az-b)/15,2);
                if(score>Math.Min(best,48) || a<3)return;
                var mid=m.Project(d,id);
                if(!mid.Visible)return;
                score+=Math.Pow((mid.X-x)/.14,2)+Math.Pow((mid.Y-y)/.21,2)+
                    Math.Pow(Math.Max(0,.77-mid.Lit)*2.6,2)+Math.Max(0,12-mid.Diameter)*.44;
                if(score>best)return;
                foreach(int j in new[]{0,4,1,3}){
                    var q=shots[j].Project(d,id);
                    score+=q.Visible?Math.Pow(Math.Max(0,2-q.Gap),2):4;
                    if(score>best)return;
                }
                best=score;choice=d;
            }
            double step=33.209/1440;
            for(double d=begin;d<finish;d+=step)Visit(d);
            if(best>=1e12)return "none";
            for(int j=0;j<3;j++){
                double baseDay=choice;
                for(int k=-60;k<=60;k++)Visit(baseDay+step*k/60);
                step*=.05;
            }
            return best.ToString("F3",Inv)+","+Describe(shots,id,choice);
        }
    }
}
