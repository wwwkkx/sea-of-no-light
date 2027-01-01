using System;
using UnityEngine;
using Wspace.Flight;
using static Wspace.Flight.SkyEphemeris;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Wspace
{
    internal enum FarView { Minor, Giant, Ice, Passage, Lens, Galaxy, Particles }

    // Rotation takes a ray from camera space to our local inertial frame.
    // Craft and rock positions are in metres relative to the optical centre.
    // The planet intersection uses a second basis measured in equatorial radii.
    internal struct VoyageCamera
    {
        internal FarView View;
        internal ArrayLoad Arrays;
        internal Q Rotation, Attitude;
        internal V Boost, Sun, Direct, Ambient, Craft, Observer, Centre, Pole, East, Prime;
        internal float Fov, EV, Bloom, Drive, Scale, Clock, L, Axis, Range, Tilt, BodyTime;
        internal float Shift, EmissionRadius;
        internal double Julian, Altitude, Speed, SolarSpeed;
        internal int Body;
        internal bool Ship;

        internal static V FromSky(D3 v)=>new V((float)v.X,(float)v.Z,(float)v.Y);
        internal static V Point(float fov,float x,float y,float z)
        {
            float h=2*z*Mathf.Tan(.5f*fov*Mathf.Deg2Rad);
            return new V(x*h,y*h,z);
        }
        internal static Q Aim(V at,V up,float fov,float x,float y,float roll=0)
        {
            return Q.LookRotation(at,up)*Q.AngleAxis(roll,V.forward)*
                Q.FromToRotation(Point(fov,x,y,1),V.forward);
        }
        internal void At(float x,float y,float z) => Craft=Rotation*Point(Fov,x,y,z);
        internal void Track(V heading,V towards,float bank)
        {
            V z=V.ProjectOnPlane(towards,heading);
            if(z.sqrMagnitude<1e-5f)z=V.ProjectOnPlane(V.right,heading);
            Attitude=Q.LookRotation(z,heading)*Q.AngleAxis(bank,V.up);
        }
    }

    internal sealed partial class Voyage
    {
        internal void Telemetry(out int planet,out double metres)
        {
            planet=Pose.View==FarView.Giant?Pose.Body:-1;
            metres=planet==-1?0:Pose.Altitude*1000;
        }

        const float RadToDeg=57.295779513f;
        static float S(float u) => u*u*(3-2*u);
        static float Mix(float a,float b,float t)=>a+(b-a)*t;
        static V Sky(D3 v)=>VoyageCamera.FromSky(v);
        static V RGB(float r,float g,float b)=>new V(r,g,b);
        static V Away(D3 v)=>Sky(Unit(v));
        static readonly Q Belt=Q.LookRotation(Away(AssistData.DebrisSpeed),Sky(new D3(0,-.397777,.917482)));
        static readonly Q Gateway=Q.LookRotation(Away(AssistData.Mouth),V.up);

        void Resolve()
        {
            var p=new VoyageCamera{Rotation=Q.identity,Attitude=Q.identity,Sun=new V(-.85f,.39f,-.39f).normalized,
                Direct=RGB(5.2f,5.04f,4.79f),Ambient=RGB(.045f,.051f,.066f),Fov=42,Bloom=.16f,
                Body=-1,Ship=true,Scale=1,EV=-.23f,Clock=(float)Seconds,Range=136,Tilt=78};
            float u=(float)((Seconds-Cuts[Shot])/(Cuts[Shot+1]-Cuts[Shot]));
            u=Mathf.Clamp01(u);
            if(Particles)DustLens(ref p);
            else if(Galaxy)GalacticLens(ref p);
            else if(Study)Inspect(ref p);
            else if(Manual)Tunnel(ref p,u);
            else if(Shot==0)MainBelt(ref p,u);
            else if(Shot<=4)Slingshot(ref p,u,Shot<=2);
            else if(Shot<=6)Kuiper(ref p,u);
            else if(Shot<=9)Tunnel(ref p,u);
            else Endgame(ref p,u);
            if(PilotEye && !Manual && !Study){
                // A camera at the vehicle, not a third-person pass with
                // the ship hidden. The giant flyby uses a nadir tracking
                // instrument. The forward window covers the debris and throat.
                if(p.View==FarView.Ice || p.View==FarView.Minor)p.Observer+=p.Craft;
                V look=p.Attitude*V.up;
                V horizon=p.Attitude*V.forward;
                if(p.View==FarView.Giant){
                    look=p.Centre.normalized;
                    horizon=p.Pole;
                }
                if(p.View==FarView.Lens){
                    look=V.forward;
                    horizon=V.up;
                }
                p.Rotation=Q.LookRotation(look,horizon);
                p.Fov=p.View==FarView.Lens?Mathf.Max(9.9f,p.Fov):
                    p.View==FarView.Giant?Mathf.Clamp(1.71f*Mathf.Asin(1/p.Centre.magnitude)*RadToDeg+17,23,66):69;
                p.Ship=false;
                p.Craft=V.zero;
            }
            if(!Study){
                p.Fov=2*RadToDeg*Mathf.Atan(Mathf.Tan(.5f*p.Fov*Mathf.Deg2Rad)/Magnification);
                p.Rotation*=Q.Euler(Pitch,Yaw,0);
            }
            Pose=p;
        }

        void MainBelt(ref VoyageCamera p,float u)
        {
            // A brief tracking shot passing an irregular rubble pile.
            p.View=FarView.Minor;
            p.Body=-2;
            var first=LaunchProgram.DepartureMatch;
            p.Fov=(float)LaunchProgram.MatchFoV;
            p.Clock=TransitTiming.Offset(Shot,u);
            p.Observer=new V(0,0,6080*u);
            p.Rotation=Q.Euler(-4+5*u,6-11*u,14-4*u);
            p.Sun=new V(.812f,.481f,-.237f).normalized;
            // Coordinates here are already expressed in camera axes.
            V Rig(D3 d)=>new V((float)d.X,(float)d.Y,(float)d.Z);
            var location=Rig(first.P);
            float h=2*location.z*Mathf.Tan(.5f*p.Fov*Mathf.Deg2Rad);
            p.At(Mix(location.x/h,.22f,u),Mix(location.y/h,.104f,u),Mix(location.z,283,u));
            Q intro=Q.LookRotation(Rig(first.Z),Rig(first.Y));
            p.Attitude=p.Rotation*Q.Euler(-6*u,-14*u,9*u)*intro;
            p.Drive=0;
            p.Direct=RGB(6.1f,5.9f,5.63f);
            p.Ambient=RGB(.119f,.127f,.149f);p.EV=-.28f;
            p.Julian=AssistData.BeltEpoch+p.Clock/86400.0;
        }

        void Slingshot(ref VoyageCamera p,float u,bool jove)
        {
            Flyby leg=jove?AssistData.Jupiter:AssistData.Uranus;
            p.Body=jove?4:6;p.View=FarView.Giant;
            double offset=TransitTiming.Offset(Shot,u);
            leg.At(offset,out var r,out var v);
            p.Julian=leg.Day+offset/86400.0;
            p.Altitude=Length(r)-leg.Radius;
            p.Speed=Length(v);
            p.SolarSpeed=Length(v+leg.Velocity);
            p.Clock=(float)(offset/1000.0);
            p.BodyTime=(float)offset;
            var basis=Fixed(p.Body,p.Julian-69.184/86400.0);
            p.Centre=Sky((-1/leg.Radius)*r);
            p.Sun=Sky(leg.Sun);
            p.Pole=Sky(basis.Pole);p.Prime=Sky(basis.Prime);p.East=Sky(basis.East);
            V front=p.Centre.normalized;
            V across=-V.ProjectOnPlane(p.Sun,front).normalized;
            V up=V.Cross(front,across);
            V normal=V.Cross(Away(r),Away(v)).normalized;
            // Keep lights fixed in the sky. The eye can change lenses and
            // roll without rotating the actual direction to the Sun.
            if(Shot==1){
                // At the earlier orbital epoch, frame the foil and the
                // shoulder of a solar wing against the rising limb.
                p.Fov=32;
                p.Rotation=VoyageCamera.Aim(front,up,p.Fov,.346f-.091f*u,.061f,21+4*u);
                p.At(-.525f+.207f*u,-.129f+.136f*u,46+76*u);
                p.Track(Away(v),normal,48-21*u);
            }else if(Shot==2){
                // A single prime lens for 583 output frames. The camera
                // pans past the vessel from an offset, co-moving trajectory.
                p.Fov=14.37f;
                p.Rotation=VoyageCamera.Aim(front,up,p.Fov,.396f-.162f*u,-.082f+.145f*u,17.8f-4.2f*u);
                p.At(-.69f+.831f*u,.154f-.259f*u,1600+320*u);
                p.Track(Away(v),normal,28+12*u);
            }else if(Shot==3){
                // The December 2099 transfer crosses the equator farther out.
                p.Fov=25.8f;
                p.Rotation=VoyageCamera.Aim(front,up,p.Fov,-.319f+.23f*u,-.151f+.252f*u,-24+9*u);
                p.At(.389f-.24f*u,-.102f+.185f*u,153+237*u);
                p.Track(Away(v),normal,31-24*u);
            }else{
                p.Fov=29.6f;
                p.Rotation=VoyageCamera.Aim(front,up,p.Fov,-.27f-.13f*u,-.14f+.21f*u,-27+7*u);
                p.At(-.183f+.462f*u,-.121f+.229f*u,417-309*u);
                p.Track(Away(v),normal,-33+12*u);
            }
            // The scene meter compensates for the inverse-square falloff
            // of both ship and planet. Planetshine is much weaker than key.
            float phase=Mathf.Clamp01(.42f-.53f*V.Dot(front,p.Sun));
            float cover=V.Dot(front,p.Sun)>0 && V.Cross(p.Centre,p.Sun).magnitude<1 ? 0:1;
            p.Direct=RGB(5.98f,5.84f,5.67f)*cover;
            p.Ambient=(jove?RGB(.254f,.178f,.117f):RGB(.167f,.385f,.462f))*(.23f+phase);
            // In a backlit shot the luminous area falls much faster than
            // the apparent diameter. Ease the aperture open, with a hard
            // cap so an eclipse can remain an eclipse. Do not relight the
            // dark hemisphere or move the Sun to follow the lens.
            float illuminated=Mathf.Clamp01(.5f-.5f*V.Dot(front,p.Sun));
            float meter=Mathf.Clamp(Mathf.Log(.484f/Mathf.Max(.072f,illuminated),2),0,2.6f);
            p.EV=-.1f-.87f*meter;p.Bloom=.129f;
        }

        void Kuiper(ref VoyageCamera p,float u)
        {
            p.View=FarView.Ice;
            p.Body=Shot==5?-3:-4;
            p.Julian=AssistData.IceEpoch;
            p.Sun=Q.Inverse(Belt)*(-Away(AssistData.Ice));
            p.Clock=TransitTiming.Offset(Shot,u);
            p.Observer=new V(0,0,(float)(1000*Length(AssistData.DebrisSpeed))*p.Clock);
            if(Shot==5){
                // Crossing the line of sight at constant speed. Maintain
                // the measured scale of both lobes, with a fixed prime lens.
                p.Fov=35.7f;
                var bearing=new V(-13900,24000,15070)-p.Observer;
                p.Rotation=VoyageCamera.Aim(bearing,V.up,p.Fov,.207f-.234f*u,
                    -.056f+.128f*u,-2.9f+5.7f*u);
                p.At(-.666f+.644f*u,.102f-.199f*u,Mix(169,283,u));
                p.Observer-=p.Craft;
                p.Track(V.forward,V.up,24-2*u);
            }else{
                // The camera follows a straight high-speed trajectory. All
                // apparent parallax comes from real three-dimensional shards.
                // A constant overcrank on the flight clock. Pan gently
                // alongside the bus rather than whip round the vehicle.
                float arc=Mathf.Sin((.078f+.844f*u)*Mathf.PI);
                p.Fov=54.7f;
                p.Rotation=Q.Euler(-4.5f-6.4f*arc,9.1f+39.8f*u,-12-8.4f*arc+9*u);
                float depth=Mix(126,80,u)-53*arc;
                p.At(-.258f+.534f*u,-.066f+.121f*u,depth);
                float transverse=new Vector2(p.Craft.x,p.Craft.y).magnitude;
                if(transverse>58)p.Craft*=58/transverse;
                p.Observer-=p.Craft;
                p.Track(V.forward,V.up,22+u*2.2f);
            }
            p.Direct=RGB(5.72f,5.64f,5.53f);
            float dark=Shot==6?S(Mathf.InverseLerp(.46f,.89f,u)):0;
            p.Ambient=Shot==5?RGB(.072f,.061f,.067f):RGB(.109f,.127f,.161f)*(1+.27f*dark);
            p.EV=Shot==5?-.62f:-.74f-.26f*dark;p.Bloom=.132f;
        }

        void Tunnel(ref VoyageCamera p,float u)
        {
            p.View=FarView.Passage;
            p.Julian=AssistData.MouthEpoch;
            p.Sun=Q.Inverse(Gateway)*-Away(AssistData.Mouth);
            p.Range=147;p.Tilt=78;
            if(Manual){
                p.L=(float)Traveller.L;p.Axis=(float)Traveller.Angle;
                p.Clock=(float)(164+Traveller.Distance*1.47);
                p.Fov=66;
                // Unit tangent of the timelike trajectory expressed in
                // the current orthonormal tetrad, including turning paths.
                float radial=(float)Traveller.RadialRate;
                float lateral=(float)(Traveller.Impact/Ellis.Areal(Traveller.L));
                var course=new V(lateral,0,radial).normalized;
                if(Comoving)p.Boost=course*(float)Ellis.Beta;
                p.Rotation=Q.LookRotation(Reverse?-course:course,V.up);
                p.Ship=false;
            }else{
                // Worldline parameterized by spatial arc length. The cuts
                // take place at l/a = -2.95 and +3.35. No singularity at
                // the throat. Solve from the same initial event when seeking.
                double arc=TransitTiming.Arc(Shot,u);
                var path=Ellis.Mission(arc);
                p.Arrays=TidalResponse.At(arc);
                float bank=(float)TidalResponse.Bank(arc);
                p.L=(float)path.L;p.Axis=(float)path.Angle;
                var course=new V((float)(path.Impact/Ellis.Areal(path.L)),0,(float)path.RadialRate);
                p.Boost=course.normalized*(float)Ellis.Beta;
                if(Shot==7){
                    // A long lens allows the apparent size and field
                    // distortion to change solely through forward travel.
                    p.Fov=34;
                    p.Rotation=VoyageCamera.Aim(V.forward,V.up,p.Fov,.197f-.229f*u,.046f-.064f*u,-7+5*u);
                    p.At(-.436f+.289f*u,-.105f-.017f*u,104+88*u);
                    p.Track(course,V.up,bank);
                }else if(Shot==8){
                    // A port camera attached to a real knuckle, with an
                    // offset bracket over the bus. Apply the proper-time
                    // flex of the whole inner bay and the slope of leaf 2.
                    p.Fov=78.5f;
                    p.Track(course,V.up,bank);
                    float root=(float)p.Arrays.Angle(-1,0)*RadToDeg;
                    float angle=(float)p.Arrays.Angle(-1,1)*RadToDeg;
                    float cant=(float)p.Arrays.Scissor*RadToDeg;
                    var load=TidalResponse.Camera(arc);
                    Q elastic=Q.Euler((float)load.X*RadToDeg,(float)load.Y*RadToDeg,(float)load.Z*RadToDeg);
                    Q fork=Q.AngleAxis(cant,V.forward);
                    Q support=fork*Q.AngleAxis(-angle,V.up)*elastic;
                    var pivot=new V(-2.967f,-2.818f,0);
                    var beam=new V(-3.766f,-.45f,0);
                    var elbow=pivot+fork*Q.AngleAxis(-root,V.up)*beam;
                    var bracket=new V(.17f,-3.56f,3.71f);
                    p.Craft=-(p.Attitude*(elbow+support*bracket));
                    var rig=p.Attitude*support*Q.Inverse(p.Attitude);
                    p.Rotation=rig*Q.LookRotation(course,p.Attitude*V.forward)*Q.Euler(-4.3f,11.6f,-5.8f);
                }else{
                    // Reversing the view reveals our side behind the craft.
                    p.Fov=39;
                    p.Rotation=VoyageCamera.Aim(V.back,V.up,p.Fov,-.08f-.197f*u,.043f,15-7*u);
                    p.At(.221f+.144f*u,-.099f+.091f*u,184-102*u);
                    p.Track(course,V.up,bank);
                }
            }
            float other=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.65f,1.1f,p.L));
            V nearKey=new V(-Mathf.Sin(p.Axis),0,-Mathf.Cos(p.Axis));
            float bearing=2.114f-p.Axis;
            V farKey=new V(Mathf.Sin(bearing),-1.838f,Mathf.Cos(bearing)).normalized;
            p.Sun=V.Slerp(nearKey,farKey,other).normalized;
            p.Direct=V.Lerp(RGB(4.28f,4.29f,4.31f),RGB(6.76f,3.87f,1.62f),other);
            p.Ambient=V.Lerp(RGB(.146f,.176f,.225f),RGB(.269f,.187f,.119f),other);
            p.Bloom=.172f;
            p.EV=Manual?-.51f:Shot==8?.115f:Shot==7?-.16f:-.91f;
            p.BodyTime=(float)((Seconds-196.04166666667)/TidalResponse.MassSeconds);
        }

        void Endgame(ref VoyageCamera p,float u)
        {
            p.View=FarView.Lens;
            p.Julian=AssistData.MouthEpoch;
            p.Body=-5;
            p.Sun=new V(-.49f,.08f,.87f).normalized;
            p.Direct=RGB(8.54f,4.94f,2.49f);
            p.Ambient=RGB(.156f,.087f,.045f);
            p.Bloom=.2f;
            p.EV=-.29f;
            if(Shot==10){
                p.Range=TransitTiming.Range(u);
                p.Tilt=TransitTiming.Tilt(u);
                p.BodyTime=(float)((Seconds-196.04166666667)/TidalResponse.MassSeconds);
                p.Fov=17.42f;
                p.Rotation=VoyageCamera.Aim(V.forward,V.up,p.Fov,.17f-.153f*u,.04f,-17+8*u);
                p.At(-.393f+.186f*u,-.087f+.068f*u,Mix(253,744,u));
                p.Track(V.forward,V.up,-28+15*u);
            }else{
                int plate=TransitTiming.Plate(Seconds,out var v,out var reception);
                var image=Plunge.At(reception);
                p.Range=Plunge.Camera;
                p.Tilt=Plunge.Inclination;
                p.Shift=image.z;
                p.EmissionRadius=image.w;
                p.Arrays=new ArrayLoad(ArrayLoad.Bound(TidalResponse.KerrStretch(image.w)),0,0);
                p.BodyTime=reception*Plunge.TimeSpan;
                // Separate, fixed focal lengths. The central ray is the
                // ray-traced image. A co-moving insert at cinematographic
                // scale is required for the otherwise subpixel spacecraft.
                V dir=new V(image.x,image.y,Mathf.Sqrt(1-image.x*image.x-image.y*image.y));
                float distance,bank;
                if(plate==0){
                    p.Fov=10.6f;
                    p.Rotation=VoyageCamera.Aim(V.forward,V.up,p.Fov,.196f-.165f*v,.054f-.084f*v,-8.81f+3.01f*v);
                    distance=814+187*v;
                    bank=-17+4*v;
                }else if(plate==1){
                    p.Fov=21.63f;
                    p.Rotation=VoyageCamera.Aim(dir,V.up,p.Fov,-.31f+.192f*v,-.091f+.124f*v,-14+4*v);
                    distance=109+28*v;
                    bank=-14.5f+5.6f*v;
                }else if(plate==2){
                    // Last close study of the service deck and the reflected
                    // disk. Keep the actual bundle axis on the aft receiver.
                    p.Fov=7.78f;
                    p.Rotation=VoyageCamera.Aim(dir,V.up,p.Fov,.253f-.182f*v,.092f-.105f*v,-18+3*v);
                    distance=68+14*v;
                    bank=1.1f+4.1f*v;
                }else if(plate==3){
                    p.Fov=6.85f;
                    p.Rotation=VoyageCamera.Aim(dir,V.up,p.Fov,-.09f+.154f*v,-.097f+.130f*v,6.8f-3.96f*v);
                    distance=191+135*v;
                    bank=14.5f+5.7f*v;
                }else{
                    p.Fov=13.78f;
                    p.Rotation=VoyageCamera.Aim(V.forward,V.up,p.Fov,.127f-.056f*v,-.019f+.034f*v,2.42f-2.73f*v);
                    distance=994+326*v;
                    bank=33+4*v;
                }
                p.Craft=dir*distance;
                float yaw=plate==0?-43+7*v:plate==1?-32+8*v:plate==2?-18+5.5f*v:
                    plate==3?-9+5*v:3+6*v;
                float pitch=plate==0?-19.2f+2*v:plate==1?-16.3f+3*v:plate==2?-12.6f+2.2f*v:
                    plate==3?-8+1.4f*v:-5+2*v;
                V heading=Q.Euler(pitch,yaw,0)*V.forward;
                p.Track(heading,V.up,bank);
                // Relative bolometric intensity g^4. A warm display grade
                // makes the loss of short wavelengths visible without an
                // artificial fade or a geometry switch at the horizon.
                float g=Mathf.Min(1,image.z/.65731575f);
                float radiant=g*g*g*g;
                V red=RGB(1,g*g,Mathf.Pow(g,4.1f))*radiant;
                p.Direct=V.Scale(p.Direct,red);
                p.Ambient=V.Scale(p.Ambient,red);
            }
        }

        void Inspect(ref VoyageCamera p)
        {
            p.View=FarView.Minor;
            p.Julian=SkyEphemeris.Clock;
            p.Body=ObjectId;
            p.Ship=false;
            p.Clock=(float)objectTime;
            p.Fov=36;
            float angle=(float)(objectTime*3.7%360);
            p.Rotation=Q.Euler(10+Pitch,Yaw+angle,0);
            p.Observer=p.Rotation*new V(0,0,-1-Mathf.Max(.29f,3.37f/Magnification));
            p.Sun=new V(-.78f,.34f,-.54f).normalized;
            p.Direct=RGB(5.05f,4.92f,4.68f);
            p.EV=-.36f;
        }
    }
}
