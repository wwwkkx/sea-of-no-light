// Shared between the HDRP player and the desktop field viewer. All distances in metres.
using System;

namespace Wspace.Flight
{
    public struct D3
    {
        public readonly double X, Y, Z;
        public D3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static D3 operator -(D3 a, D3 b) { return new D3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static D3 operator +(D3 a, D3 b) { return new D3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static D3 operator *(double k, D3 a) { return new D3(k * a.X, k * a.Y, k * a.Z); }
    }

    public static class Celestial
    {
        public const int Bodies = 10, Fields = 5, Qualities = 4, Upscalers = 10;
        static readonly string[] BodiesById = {
            "Earth", "Mars", "Venus", "Mercury", "Jupiter", "Saturn", "Uranus", "Neptune", "Sun", "Moon"
        };
        static readonly string[] PlacesById = {
            "Arctic fjords", "Valles Marineris", "Lava valleys", "Inner orbit", "Storm belts",
            "Ring plane", "Ice giant", "Outer orbit", "Solar corona", "Mare Tranquillitatis"
        };
        // Approximate mean reference radii. The flight deck deliberately compresses travel times.
        static readonly double[] Radii = {
            6371000, 3389500, 6051800, 2439400, 69911000, 58232000, 25362000, 24622000, 695700000, 1737400
        };
        static readonly string[] FieldsById = { "Galaxy", "Nebula", "Sphere", "Rings", "Scatter" };
        static readonly string[] Tiers = { "Low", "Medium", "High", "Ultra" };
        static readonly string[] Reconstruction = {
            "Native TAA", "DLAA", "DLSS Quality", "DLSS Balanced", "DLSS Performance",
            "DLSS Ultra Performance", "FSR Quality", "FSR Balanced", "FSR Performance", "STP Quality"
        };

        static readonly string[] ChineseNames={"地球","火星","金星","水星","木星","土星","天王星","海王星","太阳","月球"};
        public static string Chinese(int body) {return ChineseNames[body];}
        public static string Name(int body) { return BodiesById[body]; }
        public static string Place(int body) { return PlacesById[body]; }
        public static double Radius(int body) { return Radii[body]; }
        public static double SurveyOrbit(int body) {
            return Radius(body)*(body==5?3.66:body==6?3.34:1.72);
        }
        // The first three retain their original, non-geographic scripted terrain.
        public static bool Landable(int body) { return (uint)body < 3; }
        public static bool Geographic(int body) { return (uint)body < Bodies; }
        public static bool Star(int body) => body==8;
        public static double GlideHeight(int body) => Star(body)?880000:CloudWorld(body)?120:46;
        public static bool CloudWorld(int body) { return (uint)(body - 4) <= 3; }
        public static bool Airless(int body) { return body == 3 || body == 9; }
        public static bool Solid(int body) { return (uint)body <= 3 || body == 9; }
        // Pixels in a full longitude circuit. Packed chart resolution is separate.
        public static int MapWidth(int body)
        {
            switch(body){
                case 0:return 5400;
                case 1:return 5760;
                case 2:case 3:case 9:return 8192;
                case 4:return 3600;
                case 5:return 1800;
                case 6:case 7:return 720;
                case 8:return 1440;
                default:throw new ArgumentOutOfRangeException(nameof(body));
            }
        }
        public static string Field(int mode) { return FieldsById[mode]; }
        public static string Quality(int quality) { return Tiers[quality]; }
        public static string Upscaler(int index) { return Reconstruction[index]; }
        public static string Phase(double height)
        {
            if (height > 1050000) return "Deep space";
            if (height > 68000) return "Orbit";
            if (height > 7200) return "Upper atmosphere";
            if (height > 1600) return "Cloud deck";
            return "Surface";
        }
    }

    /// <summary>
    /// Movement axes are rates in [-1,1]. Yaw and Pitch are impulses in degrees, positive
    /// right and up. Zoom is measured in wheel detents, positive inward. Clear impulses
    /// after Step. A Takeover impulse hands control to the pilot without changing the view.
    /// </summary>
    public struct PilotInput
    {
        public double Forward, Strafe, Lift, Yaw, Pitch, Zoom;
        public bool OrbitDrag, Boost, Takeover;
        // View-plane units, +y up. The horizontal range is [-aspect,aspect].
        public bool PointerDrag;
        public double PreviousX, PreviousY, PointerX, PointerY;
    }

    /// <summary>
    /// Snapshot in a tangent frame. Ground datum Y=0, planetary centre (0,-Radius,0).
    /// Keep world anchors in doubles until subtracting Origin. Local is the eye relative
    /// to Origin, on a fixed-size grid so that a large vertical offset costs no precision.
    /// </summary>
    public struct FlightFrame
    {
        public int Body, Mode, PreviousMode;
        public double Time, TourTime, Light, X, Height, Z, Radius;
        public double Yaw, Pitch, Roll, Fov, Space, Air, Surface, Cloud, Morph;
        public D3 Right, Up, Forward, Origin, Local;
        public bool Geographic;
        public int PatchNumber;
        public double Ground;
        public D3 East, Radial, North, PatchE, PatchU, PatchN;
        public D3 RelativeToOrigin(D3 anchor) { return anchor - Origin; }
        public D3 CameraRelative(D3 anchor) { return RelativeToOrigin(anchor) - Local; }

        internal static FlightFrame Create(Pose pose, int body, int mode, int previous,
            double time, double tourTime, double light, double morph, bool geographic=false)
        {
            FlightFrame f = new FlightFrame();
            f.Time = time; f.TourTime = tourTime; f.Light = light;
            f.Body = body; f.Mode = mode; f.PreviousMode = previous;
            f.X = pose.X; f.Height = pose.H; f.Z = pose.Z; f.Radius = Celestial.Radius(body);
            f.Yaw = pose.Yaw; f.Pitch = pose.Pitch; f.Roll = pose.Roll; f.Fov = pose.Fov;
            f.Morph = FlightMath.Ease(morph);

            double yaw = f.Yaw * FlightMath.Rad, pitch = f.Pitch * FlightMath.Rad, roll = f.Roll * FlightMath.Rad;
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            D3 right = new D3(cy, 0, -sy), up = new D3(-sy * sp, cp, -cy * sp);
            f.Forward = new D3(sy * cp, sp, cy * cp);
            f.Right = Math.Cos(roll) * right + Math.Sin(roll) * up;
            f.Up = Math.Cos(roll) * up - Math.Sin(roll) * right;

            f.Origin = new D3(Snap(f.X), Snap(f.Height), Snap(f.Z));
            f.Local = new D3(f.X, f.Height, f.Z) - f.Origin;
            // C1 partition of unity. Ascending uses exactly the same curves as descending.
            f.Space = 1;
            if (geographic || Celestial.Landable(body))
            {
                double h = f.Height;
                f.Surface = 1 - FlightMath.LogEase(2000, 68000, h);
                f.Space = FlightMath.LogEase(18000, 1050000, h);
                f.Air = Math.Max(0, 1 - f.Surface - f.Space);
                f.Cloud = FlightMath.Smooth(1600, 2800, h) * (1 - FlightMath.Smooth(4800, 7200, h));
                if(Celestial.Airless(body))f.Air=f.Cloud=0;
                if(Celestial.Star(body)){
                    f.Cloud=0;
                    f.Surface=0;
                    f.Space=FlightMath.LogEase(13500000,560000000,h);
                    f.Air=1-f.Space;
                }else if(Celestial.CloudWorld(body)){
                    f.Cloud=1-FlightMath.LogEase(28000,138000,h);
                    f.Space=FlightMath.LogEase(65000,2600000,h);
                    f.Surface=0;
                    f.Air=1-f.Space;
                }
            }
            return f;
        }

        static double Snap(double metres) { return Math.Floor(metres / 4096.0 + 0.5) * 4096.0; }
    }

    internal struct Pose
    {
        public double X, H, Z, Yaw, Pitch, Roll, Fov;
    }

    internal static class FlightMath
    {
        public const double Rad = Math.PI / 180;
        public static bool Finite(double x) { return !double.IsNaN(x) && !double.IsInfinity(x); }
        public static double Clamp(double x, double lo, double hi) { return Math.Max(lo, Math.Min(hi, x)); }
        public static double Unit(double x) { return Clamp(x, 0, 1); }
        public static double Ease(double t) { return t * t * (3 - 2 * t); }
        public static double Smooth(double lo, double hi, double t) { return Ease(Unit((t - lo) / (hi - lo))); }
        public static double LogEase(double lo, double hi, double h)
        {
            if (h <= lo) return 0;
            if (h >= hi) return 1;
            return Ease(Math.Log(h / lo) / Math.Log(hi / lo));
        }
        public static double Mix(double a, double b, double t) { return a + (b - a) * t; }
        public static double Wrap(double a) { return a - Math.Floor((a + 180) / 360) * 360; }
        public static double MixAngle(double a, double b, double t) { return Wrap(a + Wrap(b - a) * t); }
    }
}
