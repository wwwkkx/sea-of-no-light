using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Wspace;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Sol.Film
{
    // For each first-image corner cast one ray into the static pad mesh.
    // Neither the final image nor tracked displacements enter this test.
    internal static class RigGeometry
    {
        const double W=1280,H=720;
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static readonly LaunchBasis Pad=LaunchTrajectory.Pad;

        readonly struct View
        {
            internal readonly D3 Eye,Right,Up,Forward;
            internal readonly double F;
            internal View(FlightController pilot,int frame)
            {
                pilot.Launch.Seek((frame+.5)/24);
                var s=pilot.Frame;
                var basis=new LaunchBasis((s.Radius+s.Height)*s.Radial,s.East,s.Radial,s.North);
                Eye=Pad.ToLocal(basis.P-Pad.P);
                Right=Pad.ToLocal(basis.Apply(s.Right));
                Up=Pad.ToLocal(basis.Apply(s.Up));
                Forward=Pad.ToLocal(basis.Apply(s.Forward));
                F=.5*H/Math.Tan(s.Fov*Rad*.5);
                if(!(Eye.Y>400 && Eye.Y<1200 && F>680 && F<770))
                    throw new InvalidDataException("View at "+frame);
            }

            internal D3 Ray(double x,double y) => Forward+((x+.5-.5*W)/F)*Right+((.5*H-y-.5)/F)*Up;
            internal (double x,double y) Project(D3 p)
            {
                D3 rel=p-Eye;
                double k=F/Dot(rel,Forward);
                return (.5*W-.5+k*Dot(rel,Right),.5*H-.5-k*Dot(rel,Up));
            }
        }

        readonly struct Surface
        {
            internal readonly LaunchPart Kind;
            internal readonly LaunchShape Geometry;
            internal readonly LaunchBasis ToPad;
            internal Surface(LaunchItem item,LaunchShape geometry)
            {
                var p=item.Pose;
                ToPad=new LaunchBasis(Pad.ToLocal(p.P-Pad.P),Pad.ToLocal(p.X),Pad.ToLocal(p.Y),Pad.ToLocal(p.Z));
                Kind=item.Part;
                Geometry=geometry;
            }

            // Both windings are allowed. Stop at the closest intersection.
            internal double Depth(D3 eye,D3 dir,double hit)
            {
                D3 o=ToPad.ToLocal(eye-ToPad.P);
                D3 v=ToPad.ToLocal(dir);
                D3 offset=Geometry.Origin-o;
                if(Dot(offset,offset)-Math.Pow(Dot(v,offset),2)/Dot(v,v)>Geometry.Radius*Geometry.Radius)
                    return hit;
                var vs=Geometry.Vertices;
                var faces=Geometry.Indices;
                for(int i=0;i<faces.Length;i+=3){
                    var a=vs[faces[i]].P;
                    var ab=vs[faces[i+1]].P-a;
                    var ac=vs[faces[i+2]].P-a;
                    var q=Cross(v,ac);
                    double determinant=Dot(ab,q);
                    if(Math.Abs(determinant)<1e-11)continue;
                    var delta=o-a;
                    double u=Dot(delta,q)/determinant;
                    if(u<0 || u>1)continue;
                    var t=Cross(delta,ab);
                    double b=Dot(v,t)/determinant;
                    if(b<0 || u+b>1)continue;
                    double distance=Dot(ac,t)/determinant;
                    if(distance>0 && distance<hit)hit=distance;
                }
                return hit;
            }
        }

        internal static void Measure(FlightController pilot,string points,string destination)
        {
            var cameras=Enumerable.Range(492,49).Select(n=>new View(pilot,n)).ToArray();
            var start=cameras[0];
            var land=new LaunchAssembly();
            // Each ground mechanism is already clear by the first port view.
            land.Ground(12.140309343);
            var assets=new Dictionary<LaunchPart,LaunchShape>();
            var scene=new List<Surface>();
            for(int j=0;j<land.Count;j++){
                var item=land.Items[j];
                if(!assets.TryGetValue(item.Part,out var g))
                    assets.Add(item.Part,g=LaunchMesh.Build(item.Part));
                scene.Add(new Surface(item,g));
            }
            using var writer=new StreamWriter(new FileStream(destination,FileMode.CreateNew));
            writer.WriteLine("id,frame,part,height,px,py,flatx,flaty,eye_y");
            int index=0;
            foreach(var line in File.ReadLines(points)){
                var p=line.Split(',');
                double x=double.Parse(p[0],Inv),y=double.Parse(p[1],Inv);
                var ray=start.Ray(x,y);
                if(ray.Y>=-.1)throw new InvalidDataException("Ray above the site");
                var flat=start.Eye+(-start.Eye.Y/ray.Y)*ray;
                double hit=double.PositiveInfinity;
                string kind="Plane";
                foreach(var surface in scene){
                    var candidate=surface.Depth(start.Eye,ray,hit);
                    if(candidate<hit){kind=surface.Kind.ToString();hit=candidate;}
                }
                var xyz=double.IsFinite(hit)?start.Eye+hit*ray:flat;
                for(int i=0;i<cameras.Length;i++){
                    var v=cameras[i];
                    var a=v.Project(xyz);
                    var b=v.Project(flat);
                    writer.WriteLine(FormattableString.Invariant($"{index},{492+i},{kind},{xyz.Y:R},{a.x:R},{a.y:R},{b.x:R},{b.y:R},{v.Eye.Y:R}"));
                }
                index++;
            }
            if(index<8)throw new InvalidDataException("Missing points");
        }
    }
}
