using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Wspace
{
    internal static class SmallBodies
    {
        internal readonly struct Entry
        {
            internal readonly string Name,Chinese;
            internal readonly int Shape,Map;
            internal readonly float Material;
            internal bool Survey => Shape>=0 || Map>=0;
            internal Entry(string en,string zh,int shape,int texture,float material)
            {Name=en;Chinese=zh;Shape=shape;Map=texture;Material=material;}
        }
        internal const int Pluto=1;
        internal static readonly Entry[] Data={
            new Entry("486958   Arrokoth","486958   Arrokoth · 天空",0,-1,3),
            new Entry("134340   Pluto","134340   冥王星",-1,0,5),
            new Entry("Charon","卡戎",-1,1,6),
            new Entry("1   Ceres","1   谷神星",1,-1,0),
            new Entry("4   Vesta","4   灶神星",2,-1,1),
            new Entry("101955   Bennu","101955   贝努",3,-1,2),
            new Entry("25143   Itokawa","25143   丝川",4,-1,1),
            new Entry("Iron meteorite","铁陨石",-2,-1,7)
        };
        internal static int Total => Data.Length;
    }

    // All meshes share an indexed path. One draw per shape and distance
    // class, no per-rock GameObjects, colliders, or transient allocations.
    internal sealed class RockGroup : IDisposable
    {
        internal ComputeBuffer Vertices, Instances;
        internal GraphicsBuffer Faces;
        internal int Count, PolygonCount;
        internal Texture2D Map;
        internal Vector4 First;
        internal float Margin=float.PositiveInfinity;

        internal void Set(V[] xyz,int[] triangles)
        {
            var normals=new V[xyz.Length];
            for(int t=0;t<triangles.Length;t+=3){
                int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                V n=V.Cross(xyz[b]-xyz[a],xyz[c]-xyz[a]);
                normals[a]+=n;normals[b]+=n;normals[c]+=n;
            }
            V[] data=new V[xyz.Length*3];
            for(int i=0;i<xyz.Length;i++){
                data[3*i]=xyz[i];
                data[3*i+2]=new V(1,0,1);
                data[3*i+1]=normals[i].sqrMagnitude>1e-18f?
                    normals[i]/Mathf.Sqrt(normals[i].sqrMagnitude):xyz[i].normalized;
            }
            Vertices=new ComputeBuffer(data.Length,12){name="SOL  /  Rock points"};
            Vertices.SetData(data);
            Faces=new GraphicsBuffer(GraphicsBuffer.Target.Index,triangles.Length,4);
            Faces.SetData(triangles);
            PolygonCount=triangles.Length/3;
        }
        // Optional displaced, ray-sampled meshes for the three close passes.
        // The unmodified DSK remains available in the survey and viewer.
        internal bool Relief(int id)
        {
            var basePath=Environment.GetEnvironmentVariable("SOL_FEATURE_RELIEF");
            if(string.IsNullOrWhiteSpace(basePath))return false;
            using(var f=File.OpenRead(Path.Combine(basePath,"relief-"+id+".bin")))
            using(var b=new BinaryReader(f)){
                if(System.Text.Encoding.ASCII.GetString(b.ReadBytes(8))!="SOLSOIL1" ||
                    b.ReadInt32()!=id)throw new InvalidDataException("Surface key");
                int points=b.ReadInt32(),faces=b.ReadInt32();
                if(points<24 || points>2900000 || faces<64 || faces>5000000 ||
                    f.Length!=20L+points*36L+faces*12L)throw new InvalidDataException("Relief dimensions");
                var wire=b.ReadBytes(36*points);
                var triangles=b.ReadBytes(12*faces);
                Vertices=new ComputeBuffer(points*3,12){name="SOL  /  Surface field"};
                var array=new float[9*points];
                Buffer.BlockCopy(wire,0,array,0,wire.Length);
                var packed=new V[points*3];
                for(int j=0;j<packed.Length;j++)
                    packed[j]=new V(array[3*j],array[3*j+1],array[3*j+2]);
                Vertices.SetData(packed);
                var indices=new int[faces*3];
                Buffer.BlockCopy(triangles,0,indices,0,triangles.Length);
                for(int j=0;j<indices.Length;j++)
                    if((uint)indices[j]>=(uint)points)throw new InvalidDataException("Relief topology");
                Faces=new GraphicsBuffer(GraphicsBuffer.Target.Index,indices.Length,4);
                Faces.SetData(indices);PolygonCount=faces;
                Debug.Log($"SOL_RELIEF part={id} points={points} faces={faces}");
            }
            return true;
        }

        internal void Read(int shape,int map)
        {
            var file=Resources.Load<TextAsset>("SolRocks");
            if(!file)throw new InvalidDataException("Missing shape models");
            try{
                using(var stream=new MemoryStream(file.bytes,false))
                using(var bin=new BinaryReader(stream)){
                    if(System.Text.Encoding.ASCII.GetString(bin.ReadBytes(8))!="SOLROCK3")
                        throw new InvalidDataException("Shape header");
                    for(int j=0;j<5;j++){
                        int nv=bin.ReadInt32(),nt=bin.ReadInt32();float radius=bin.ReadSingle();
                        if(nv<4 || nv>65535 || nt<4 || nt>142000 || !(radius>0))
                            throw new InvalidDataException("Invalid model dimensions");
                        if(shape!=j){
                            stream.Position+=(nv+nt)*6;
                            continue;
                        }
                        V[] pos=new V[nv];
                        int[] idx=new int[nt*3];
                        for(int i=0;i<nv;i++)
                            pos[i]=new V(bin.ReadInt16(),bin.ReadInt16(),bin.ReadInt16())/32760;
                        for(int i=0;i<idx.Length;i++)idx[i]=bin.ReadUInt16();
                        if(shape==0)Neck(ref pos,ref idx,radius);
                        Set(pos,idx);
                        return;
                    }
                    if(map<0 || map>1)throw new InvalidDataException("Unknown map");
                    for(int j=0;j<=map;j++){
                        int size=bin.ReadInt32();
                        if(size<100 || size>4000000 || stream.Position+size>stream.Length)
                            throw new InvalidDataException("Invalid surface map");
                        if(j<map){stream.Position+=size;continue;}
                        Map=new Texture2D(2,2,TextureFormat.RGBA32,true,false){
                            name="SOL  /  New Horizons",filterMode=FilterMode.Trilinear,
                            wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,
                            hideFlags=HideFlags.HideAndDontSave};
                        if(!ImageConversion.LoadImage(Map,bin.ReadBytes(size),true))
                            throw new InvalidDataException("Surface map decoder");
                    }
                }
            }finally{Resources.UnloadAsset(file);}
        }

        // The Porter shape model contains two closed component surfaces.
        // Keep those vertices intact and fit a thin regolith saddle in the
        // gap using the CA07 photometric width from Stern et al. (2021).
        // This layer is inferred, and never written back to the survey mesh.
        static void Neck(ref V[] xyz,ref int[] tri,float km)
        {
            const int bands=24,steps=80;
            int start=xyz.Length,t=tri.Length;
            Array.Resize(ref xyz,start+(bands+1)*steps);
            Array.Resize(ref tri,t+6*steps*bands);
            for(int i=0;i<=bands;i++)for(int j=0;j<steps;j++){
                float u=2f*i/bands-1;
                float a=j*2*Mathf.PI/steps,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float baseX=-4.76f+.19f*c-.26f*s;
                float y=-.21f+.16f*u,z=-.07f+.36f*u;
                float r=3.115f+.58f*u*u+.079f*Mathf.Cos(3*a+.22f)+.058f*Mathf.Sin(5*a+3*u);
                r*=Mathf.Min(1,4*(1-Mathf.Abs(u))+.5f);
                int k=start+i*steps+j;
                xyz[k]=new V(baseX+1.74f*u,y+c*r*.973f,z+s*r*1.027f)/km;
                if(i==bands)continue;
                int h=start+i*steps+(j+1)%steps;
                tri[t++]=k;tri[t++]=h;tri[t++]=k+steps;
                tri[t++]=h;tri[t++]=h+steps;tri[t++]=k+steps;
            }
        }

        // Cube topology, welded across all twelve seams. Positions are
        // calculated once per unique point in the normalized local frame.
        internal void Generate(int side,int seed,bool sphere)
        {
            int expected=6*side*side+2;
            var xyz=new V[expected];
            var triangles=new int[36*side*side];
            var lookup=new System.Collections.Generic.Dictionary<int,int>(expected);
            int next=0,tri=0;
            float phase=seed*.451f;
            int Vertex(int a,int b,int face)
            {
                int x=face<2?(face==0?0:side):a;
                int y=face<2?a:face<4?(face==2?0:side):b;
                int z=face<4?b:(face==4?0:side);
                int c=side+1;
                int k=x+c*(y+c*z);
                if(lookup.TryGetValue(k,out int value))return value;
                V n=(new V(x,y,z)-V.one*(.5f*side)).normalized;
                float h=1;
                if(!sphere){
                    h=.91f+.129f*Mathf.Sin(3.86f*n.x+phase)*Mathf.Cos(4.27f*n.z-phase)
                       +.089f*Mathf.Cos(6.32f*n.y-phase+2.18f*n.x)
                       +.036f*Mathf.Sin(16*n.z+9*n.y)*Mathf.Cos(13*n.x-phase);
                    h+=.017f*Mathf.Sin(28.7f*n.y+phase)*Mathf.Sin(31*n.z+11*n.x);
                    h=Mathf.Min(h,.827f/Mathf.Max(.412f,Mathf.Abs(n.y)));
                    h=Mathf.Min(h,.765f/Mathf.Max(.33f,Mathf.Abs(.83f*n.z-.41f*n.x)));
                    if(side<=24){
                        // Intersect the rubble envelope with nonparallel
                        // fracture planes. Frisbee and slab fragments share
                        // a parent topology without a smooth sphere profile.
                        h=Mathf.Min(h,.504f/Mathf.Max(.3f,.846f*n.z+.368f*n.x+.384f*n.y));
                        h=Mathf.Min(h,.478f/Mathf.Max(.3f,-.892f*n.y-.369f*n.x+.25f*n.z));
                        h=Mathf.Min(h,.743f/Mathf.Max(.3f,.86f*n.x+.47f*n.y));
                        h=Mathf.Min(h,.647f/Mathf.Max(.3f,-.78f*n.z-.50f*n.x-.275f*n.y));
                    }
                }
                xyz[next]=n*h;
                lookup.Add(k,next);return next++;
            }
            for(int face=0;face<6;face++)for(int j=0;j<side;j++)for(int i=0;i<side;i++){
                int a=Vertex(i,j,face),b=Vertex(i+1,j,face);
                int d=Vertex(i,j+1,face),c=Vertex(i+1,j+1,face);
                if(V.Dot(xyz[a],V.Cross(xyz[b]-xyz[a],xyz[d]-xyz[a]))<0){int z=d;d=b;b=z;}
                triangles[tri++]=a;triangles[tri++]=b;triangles[tri++]=c;
                triangles[tri++]=a;triangles[tri++]=c;triangles[tri++]=d;
            }
            if(next!=expected)throw new InvalidOperationException("Sphere seam");
            Set(xyz,triangles);
        }

        internal void Fill(Vector4[] records,bool corridor)
        {
            Count=records.Length/4;
            First=records[0];
            if(corridor){
                for(int i=0;i<Count;i++){
                    V pos=records[4*i];
                    float bound=records[4*i].w;
                    V axes=records[4*i+2];
                    float radius=1.24f*bound*Mathf.Max(axes.x,Mathf.Max(axes.y,axes.z));
                    Margin=Mathf.Min(Margin,Mathf.Sqrt(pos.x*pos.x+pos.y*pos.y)-radius);
                }
                if(Margin<68)throw new InvalidOperationException("Ice intrusion in camera corridor");
            }
            Instances=new ComputeBuffer(records.Length,16){name="SOL  /  Debris poses"};
            Instances.SetData(records);
        }
        static void Record(Vector4[] set,int index,V pos,float radius,Q rotation,V stretch,
            float material,float speed,float seed,float light)
        {
            set[4*index]=new Vector4(pos.x,pos.y,pos.z,radius);
            set[4*index+1]=new Vector4(rotation.x,rotation.y,rotation.z,rotation.w);
            set[4*index+2]=new Vector4(stretch.x,stretch.y,stretch.z,material);
            set[4*index+3]=new Vector4(speed,seed,light,0);
        }
        internal void One(V pos,float radius,Q rotation,V axes,int material,float speed=0)
        {
            var wire=new Vector4[4];
            Record(wire,0,pos,radius,rotation,axes,material,speed,1,1);
            Fill(wire,false);
        }

        // Conservative spherical supports enclose every orientation of a
        // rotating shard. Test only overlapping axial intervals while filling
        // the four size classes, then drop the broad phase completely.
        internal sealed class Corridor
        {
            readonly System.Collections.Generic.List<Vector4>[] cells=new System.Collections.Generic.List<Vector4>[132];
            internal int Retries {get;private set;}
            static int Bin(float z)=>Mathf.Clamp(10+Mathf.FloorToInt(z/270),0,131);
            internal V Place(V pos,float bound,System.Random random)
            {
                float distance=new Vector2(pos.x,pos.y).magnitude;
                float original=pos.z;
                for(int tries=0;tries<96;tries++){
                    int a=Bin(pos.z-bound),b=Bin(pos.z+bound);
                    bool open=true;
                    for(int j=a;j<=b && open;j++){
                        var row=cells[j];
                        if(row==null)continue;
                        for(int i=0;i<row.Count;i++){
                            Vector4 v=row[i];float safety=bound+v.w+1;
                            if((pos-(V)v).sqrMagnitude<safety*safety){open=false;break;}
                        }
                    }
                    if(open){
                        var v=new Vector4(pos.x,pos.y,pos.z,bound);
                        for(int j=a;j<=b;j++){
                            var row=cells[j]??(cells[j]=new System.Collections.Generic.List<Vector4>());
                            row.Add(v);
                        }
                        return pos;
                    }
                    Retries++;
                    float bearing=6.2831853f*(float)random.NextDouble();
                    float d=distance*(1+.047f*tries);
                    pos=new V(d*Mathf.Cos(bearing),d*Mathf.Sin(bearing),
                        Mathf.Clamp(original+(float)(random.NextDouble()-.5)*(260+bound*2),-410,29990));
                }
                throw new InvalidOperationException("Unable to place separated ice fragments");
            }
        }

        internal void Cluster(int tier,Corridor tube)
        {
            var random=new System.Random(83131+tier*143);
            var alternate=new System.Random(22731+tier*59);
            float Rand()=> (float)random.NextDouble();
            int count=tier==0?19:tier==1?93:tier==2?823:3398;
            var records=new Vector4[count*4];
            for(int i=0;i<count;i++){
                float radius=tier==0?Mathf.Lerp(227,1175,Rand()):tier==1?44+183*Rand():
                    tier==2?6+31*Rand():1.2f+5.2f*Rand();
                float z=tier==0?1207+i*1404+472*Rand():Rand()*30400-410;
                float theta=i*2.39996323f+tier*2.53f+.48f*Rand();
                float ring=145+radius*1.37f;
                float offset=tier==0?Mathf.Lerp(25,640,Rand()):
                    Mathf.Pow(Rand(),2.51f)*(tier==1?3496:1761);
                float spacing=(ring+offset);
                var pos=new V(Mathf.Cos(theta)*spacing,Mathf.Sin(theta)*spacing,z);
                var stretch=new V(.64f+.45f*Rand(),.17f+.68f*Rand(),.29f+.64f*Rand());
                float support=1.24f*radius*Mathf.Max(stretch.x,Mathf.Max(stretch.y,stretch.z));
                if(spacing-support<69){
                    pos.x=Mathf.Cos(theta)*(support+69);
                    pos.y=Mathf.Sin(theta)*(support+69);
                }
                pos=tube.Place(pos,support,alternate);
                var q=Q.Euler(154*Rand(),360*Rand(),180*Rand());
                float spin=(Rand()-.5f)*1.9f/Mathf.Sqrt(radius);
                Record(records,i,pos,radius,q,stretch,Rand()>.32f?4:3,spin,136*Rand()+i,.19f+Rand()*.67f);
            }
            Fill(records,true);
        }

        public void Dispose()
        {
            Vertices?.Release();Vertices=null;
            Faces?.Dispose();Faces=null;
            Instances?.Release();Instances=null;
            if(Map)UnityEngine.Rendering.CoreUtils.Destroy(Map);
            Map=null;
        }
    }
}
