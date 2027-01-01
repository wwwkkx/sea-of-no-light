using System;
using System.IO;
using System.Collections.Generic;
using Wspace;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;

namespace Sol.Film
{
    // Rebuild a vertical slice through the open space between the upper
    // stage and the ship. No observed image coordinates enter the solve.
    internal static class AdapterView
    {
        const double Width=1280, Height=720, Column=660;

        readonly struct Section
        {
            internal readonly D3 Eye,Normal,Up,Forward;
            internal readonly double F;
            internal Section(FlightController pilot)
            {
                var s=pilot.Frame;
                var basis=new LaunchBasis((s.Radius+s.Height)*s.Radial,s.East,s.Radial,s.North);
                Eye=basis.P;
                Up=basis.Apply(s.Up);
                Forward=basis.Apply(s.Forward);
                F=.5*Height/Math.Tan(.5*s.Fov*Rad);
                Normal=F*basis.Apply(s.Right)-(Column+.5-.5*Width)*Forward;
                if(Math.Abs(s.Fov-54.8)>.001)throw new InvalidDataException("Unexpected adapter field of view");
            }

            // x is proportional to signed distance from the plane through
            // the camera centre and the selected vertical column.
            internal D3 Transform(D3 vector)=>V(Dot(vector,Normal),F*Dot(vector,Up),Dot(vector,Forward));

            internal static double Edge(D3 a,D3 b,bool hull,double best)
            {
                if((a.X<0)==(b.X<0))return best;
                double f=a.X/(a.X-b.X);
                double z=a.Z+f*(b.Z-a.Z);
                if(z<=.05)return best;
                double y=Height*.5-.5-(a.Y+f*(b.Y-a.Y))/z;
                return hull?Math.Max(y,best):Math.Min(y,best);
            }

            internal double Outline(LaunchItem item,LaunchShape mesh,bool hull,double best)
            {
                var map=new LaunchBasis(Transform(item.Pose.P-Eye),Transform(item.Pose.X),
                    Transform(item.Pose.Y),Transform(item.Pose.Z));
                var ps=new D3[mesh.Vertices.Length];
                for(int i=0;i<ps.Length;i++)ps[i]=map.P+map.Apply(mesh.Vertices[i].P);
                var triangles=mesh.Indices;
                for(int i=0;i<triangles.Length;i+=3){
                    D3 a=ps[triangles[i]],b=ps[triangles[i+1]],c=ps[triangles[i+2]];
                    if((a.X<0)==(b.X<0) && (a.X<0)==(c.X<0))continue;
                    best=Edge(a,b,hull,best);
                    best=Edge(b,c,hull,best);
                    best=Edge(c,a,hull,best);
                }
                return best;
            }
        }

        internal static void Measure(FlightController pilot,string file)
        {
            var assembly=new LaunchAssembly();
            var cache=new Dictionary<LaunchPart,LaunchShape>();
            using var output=new StreamWriter(new FileStream(file,FileMode.CreateNew));
            output.WriteLine("frame,sample,mission_s,axial_m,ship_edge,adapter_edge");
            // The adapter take uses five equal time steps per frame.
            for(int frame=1413;frame<=1457;frame++)
            for(int sample=0;sample<5;sample++){
                pilot.Launch.Seek((frame+(sample+.5)/5)/24);
                var state=pilot.Launch.Current;
                var slice=new Section(pilot);
                var delta=state.Stack.ToLocal(state.Craft.P-state.Stack.P);
                double gap=delta.Y-LaunchTrajectory.PayloadY;
                assembly.Clear();
                assembly.Vehicle(state);
                double ship=double.NegativeInfinity,baseEdge=double.PositiveInfinity;
                for(int j=0;j<assembly.Count;j++){
                    var item=assembly.Items[j];
                    bool hull=item.Part==LaunchPart.Ferry||item.Part==LaunchPart.Arm||
                              item.Part==LaunchPart.Panels||item.Part==LaunchPart.WingHub;
                    if(!hull && item.Part!=LaunchPart.Upper && item.Part!=LaunchPart.PayloadHook)continue;
                    if(!cache.TryGetValue(item.Part,out var mesh))
                        cache.Add(item.Part,mesh=LaunchMesh.Build(item.Part));
                    if(hull)ship=slice.Outline(item,mesh,true,ship);
                    else baseEdge=slice.Outline(item,mesh,false,baseEdge);
                }
                if(!double.IsFinite(ship+baseEdge+gap))throw new InvalidDataException("Missing boundary");
                output.WriteLine(FormattableString.Invariant($"{frame},{sample},{state.Time:R},{gap:R},{ship:R},{baseEdge:R}"));
            }
        }
    }
}
