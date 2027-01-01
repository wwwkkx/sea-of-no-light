using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Wspace.Flight;
using Wspace.Planets;
using V=UnityEngine.Vector3;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        static readonly int WayID=Shader.PropertyToID("_SolWay");
        static readonly int GiantID=Shader.PropertyToID("_SolGiant");
        static readonly int BodiesID=Shader.PropertyToID("_SmallStates");
        static readonly int MapGateID=Shader.PropertyToID("_SolPortal");
        static readonly int SmallDayID=Shader.PropertyToID("_SmallDay");
        static readonly int DistanceID=Shader.PropertyToID("_MinorDistances");
        static readonly Vector4[] MinorDistances=Array.ConvertAll(SystemChart.Knots,
            a=>new Vector4((float)a.X,(float)a.Y,(float)a.Z,0));
        readonly Vector4[] way=new Vector4[15];
        readonly Vector4[] oldAxes=new Vector4[3];
        readonly Vector4[] previousWorld=new Vector4[4];
        readonly Vector4[] companions=new Vector4[5];
        static readonly int WayMoons=Shader.PropertyToID("_WayMoons");
        Material voyage, bend, stones, minorMap, milkyWay;
        RenderTexture spiralArms;
        Texture2D stellarPositions;
        static readonly int LocalStars=Shader.PropertyToID("_SolLocalStars");
        static readonly int ArmDensity=Shader.PropertyToID("_SolArms");
        static readonly int StarWeight=Shader.PropertyToID("_SolStarWeight");
        static readonly int RemoteEnv=Shader.PropertyToID("_WayCloud");
        static readonly int OutEnv=Shader.PropertyToID("_WayCloudOutput");
        RenderTexture boundarySky;
        ComputeShader remote;
        ComputeBuffer catalogue;
        static readonly int LocalEnv=Shader.PropertyToID("_NearField");
        static readonly int LightFormat=Shader.PropertyToID("_FarHasFlux");
        // BC7, linear byte values represent cube roots of radiance. Mips
        // are integrated in solid angle in navigation/boundary.py.
        sealed class Boundary
        {
            readonly string id;
            bool failed;
            internal Texture2D Map;
            internal Boundary(string source) { id=source; }
            internal bool Ready => Map || failed;
            internal void Create()
            {
                if(Ready)return;
                if(!SystemInfo.SupportsTextureFormat(TextureFormat.BC7)){failed=true;return;}
                var file=Resources.Load<TextAsset>(id);
                if(!file){failed=true;return;}
                try{
                    var bytes=file.GetData<byte>();
                    if(bytes.Length!=11184848)throw new InvalidOperationException("Boundary map size");
                    Map=new Texture2D(4096,2048,TextureFormat.BC7,true,true){
                        name="SOL / "+id,hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Trilinear,
                        anisoLevel=4,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                    Map.LoadRawTextureData(bytes);
                    Map.Apply(false,true);
                }catch(Exception e){
                    Free();
                    failed=true;
                    Debug.LogWarning("SOL_BOUNDARY_UNAVAILABLE "+id+" "+e.GetType().Name);
                }finally{Resources.UnloadAsset(file);}
            }
            internal void Free()
            {
                CoreUtils.Destroy(Map);
                Map=null;
            }
        }
        readonly Boundary sunward=new Boundary("SolCelestial"), outward=new Boundary("SolFarLight");
        void ReleaseBoundary()
        {
            Release(ref hullLight);
            Release(ref boundarySky);
            sunward.Free();
            outward.Free();
        }
        void PrepareBoundary(CommandBuffer cmd,bool both=false)
        {
            outward.Create();
            if(both)sunward.Create();
            cmd.SetGlobalTexture(LocalEnv,sunward.Map?sunward.Map:Texture2D.blackTexture);
            cmd.SetGlobalFloat(LightFormat,outward.Map?1:0);
            if(outward.Map){
                cmd.SetGlobalTexture(RemoteEnv,outward.Map);
                return;
            }
            if(!boundarySky || !boundarySky.IsCreated()){
                Release(ref boundarySky);
                if(!remote)remote=Resources.Load<ComputeShader>("SolVeil");
                int step=remote.FindKernel("SkyDensity");
                boundarySky=new RenderTexture(2048,1024,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
                    name="SOL / Distant light",enableRandomWrite=true,useMipMap=true,
                    autoGenerateMips=false,filterMode=FilterMode.Trilinear,
                    hideFlags=HideFlags.HideAndDontSave,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                if(!boundarySky.Create())throw new InvalidOperationException("Lens environment");
                cmd.SetComputeTextureParam(remote,step,OutEnv,boundarySky);
                cmd.DispatchCompute(remote,step,256,128,1);
                cmd.GenerateMips(boundarySky);
            }
            cmd.SetGlobalTexture(RemoteEnv,boundarySky);
        }
        int smallCount;
        int lastPassage=-1, lastCut=-1;
        V priorEye;
        readonly bool offline=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-frames" || s=="-shot" || s=="-bench");
        readonly CloudPlate giantJ=new CloudPlate(4),giantU=new CloudPlate(6);

        // Read the same validated OPAL pixels as the landable worlds. The
        // first approach to the gas giants overlaps I/O with preceding shots.
        // For stills and measurements wait for complete maps before warmup.
        sealed class CloudPlate
        {
            readonly int body;
            Texture texture;
            Task<byte[]> reader;
            PlanetUpload upload;
            bool missing;
            internal Texture Layer => texture?texture:Texture2D.grayTexture;
            internal bool Resident => texture && (!(texture is RenderTexture r) || r.IsCreated());

            internal CloudPlate(int id){body=id;}
            internal void Pump(PlanetRuntime geo,bool block)
            {
                if(Resident || missing)return;
                if(!geo.Available(body)){missing=true;return;}
                if(texture)PlanetUpload.Free(ref texture);
                if(reader==null){
                    string root=geo.DataRoot;
                    reader=Task.Run(()=>PlanetArchive.CloudImage(root,body));
                }
                if(!block && !reader.IsCompleted)return;
                try {
                    var pixels=reader.GetAwaiter().GetResult();
                    int w=Celestial.MapWidth(body);
                    if(upload!=null && upload.Lost){upload.Dispose();upload=null;}
                    if(upload==null)upload=new PlanetUpload("Flyby "+body,w,w/2,body==4?180:120,true,true,true);
                    do{
                        if(upload.Advance(pixels,out texture)){
                            reader=null;upload=null;return;
                        }
                    }while(block);
                }catch(Exception e){
                    missing=true;
                    Debug.LogWarning($"SOL_FLYBY_MAP_FAILED {body}: {e.GetType().Name}");
                    Clear();
                }
            }
            internal void Clear()
            {
                if(reader!=null)reader.ContinueWith(t=>{var ignored=t.Exception;},
                    TaskContinuationOptions.OnlyOnFaulted);
                reader=null;
                upload?.Dispose();upload=null;
                PlanetUpload.Free(ref texture);
            }
        }

        void PreparePassage()
        {
            voyage=LoadMaterial("SolVoyage");
            bend=LoadMaterial("SolDeflection");
            stones=LoadMaterial("SolRock");
            minorMap=LoadMaterial("SolMinor");
            milkyWay=LoadMaterial("SolMilkyWay");
        }
        void StreamPassage()
        {
            if(!chart.Active && !flight.Journey.Active && lastPassage<0 &&
                (boundarySky || outward.Map || sunward.Map))ReleaseBoundary();
            if(flight.Journey.Active && flight.Journey.Pose.View==FarView.Ice){
                // Split the uploads over two of the approach frames. In
                // direct-to-lens scenes prepare synchronously on first use.
                if(!outward.Ready)outward.Create();
                else if(!sunward.Ready)sunward.Create();
            }
            if(flight.Launch.Firing && flight.Launch.Seconds>=38){
                giantJ.Pump(geography,false);
                if(giantJ.Resident)giantU.Pump(geography,false);
            }else if(lastPassage>=0 && Time.frameCount-lastPassage>240){
                giantJ.Clear();giantU.Clear();lastPassage=-1;
                ReleaseBoundary();
                ReleaseRocks();
            }
        }

        void FreePassage()
        {
            giantJ.Clear();giantU.Clear();
            ReleaseRocks();
            catalogue?.Release();catalogue=null;
            ReleaseBoundary();
            CoreUtils.Destroy(voyage);CoreUtils.Destroy(bend);CoreUtils.Destroy(stones);
            CoreUtils.Destroy(minorMap);
            CoreUtils.Destroy(milkyWay);
            CoreUtils.Destroy(stellarPositions);stellarPositions=null;
            Release(ref spiralArms);
        }

        static Vector4 Dir(V v,float k=0)=>new Vector4(v.x,v.y,v.z,k);
        void DrawPassage(CustomPassContext ctx)
        {
            Voyage path=flight.Journey;
            VoyageCamera p=path.Pose;
            int w=frame.Width,h=frame.Height;
            var cmd=ctx.cmd;
            bool valid=lastPassage+1==Time.frameCount && lastCut==path.Stamp && frame.Data[11].w>0;
            lastPassage=Time.frameCount;lastCut=path.Stamp;
            Reused=false;Submitted=0;
            if(!path.Study && !path.Manual && path.Shot<=4){
                giantJ.Pump(geography,offline);
                if(offline || giantJ.Resident)giantU.Pump(geography,offline);
            }
            if(!path.Manual && path.Shot>4 && !path.Study){
                giantJ.Clear();giantU.Clear();
            }
            float tan=Mathf.Tan(p.Fov*.5f*Mathf.Deg2Rad);
            frame.Data[1]=Dir(p.Rotation*V.right,tan*camera.aspect);
            frame.Data[2]=Dir(p.Rotation*V.up,tan);
            frame.Data[3]=Dir(p.Rotation*V.forward,path.Particles?p.Clock:(float)path.Seconds);
            frame.Data[4]=Dir(V.zero,1);
            frame.Data[5]=new Vector4(Mathf.Max(0,p.Body),frame.Quality,1,0);
            if(path.Particles){
                EnsurePoints();
                Submitted=pointCount;
                drawArgsOffset=0;
                frame.Data[4]=Dir(p.Observer,1);
                frame.Data[7]=new Vector4(path.DustSource,path.ObjectId,path.DustProgress,flight.ReducedMotion?.12f:1);
            }else frame.Data[7]=new Vector4(0,0,0,flight.ReducedMotion?.12f:1);
            for(int i=0;i<3;i++){
                frame.Data[8+i]=valid?oldAxes[i]:frame.Data[1+i];
                oldAxes[i]=frame.Data[1+i];
            }
            frame.Data[11]=Dir(valid?p.Observer-priorEye:V.zero,valid?1:0);
            priorEye=p.Observer;
            frame.Data[12]=Dir(p.Sun);
            frame.Data[13]=Dir(p.Direct);
            frame.Data[14]=Dir(p.Ambient);
            frame.Data[22]=Vector4.zero;
            frame.Data[63]=Vector4.zero;
            way[0]=new Vector4((int)p.View,p.Body,p.Clock,(float)path.Seconds);
            way[1]=Dir(p.Centre,p.Body==4?.935125f:.97707f);
            way[2]=Dir(p.Prime);
            way[3]=Dir(p.East);
            way[4]=Dir(p.Pole);
            way[5]=new Vector4(p.L,p.Axis,p.Range,p.Tilt*Mathf.Deg2Rad);
            way[6]=Dir(p.Observer,path.Study?1:0);
            var celestial=path.CelestialFrame;
            way[7]=Dir(celestial*V.right);
            way[8]=Dir(celestial*V.up);
            way[9]=Dir(celestial*V.forward);
            way[10]=new Vector4(p.BodyTime,p.Boost.x,p.Boost.y,p.Boost.z);
            var giant=p.Body==4?giantJ:giantU;
            way[2].w=giant.Resident?1:0;
            way[3].w=(float)(p.Body==4?71492:25559);
            way[4].w=p.Body==4?.000916f:.000246f;
            // The projected Sun is unresolved at the edge of the system.
            way[7].w=p.View==FarView.Giant?way[4].w:p.View==FarView.Ice?.0001057f:
                p.View==FarView.Minor?.00179f:.0000809f;
            cmd.SetGlobalVectorArray(Constants,frame.Data);
            for(int j=0;j<4;j++){
                way[11+j]=valid ? previousWorld[j] : way[1+j];
                previousWorld[j]=way[1+j];
            }
            if(p.View==FarView.Giant){
                int n=p.Body==4?12:22;
                double radius=way[3].w*1000;
                for(int j=0;j<5;j++){
                    if(p.Body==4 && j==4){companions[j]=Vector4.zero;continue;}
                    var r=SkyEphemeris.Relative(n+j,p.Julian-69.184/86400.0);
                    V d=VoyageCamera.FromSky((1/radius)*r);
                    companions[j]=Dir(d,(float)(SkyEphemeris.Radius(n+j)/radius));
                }
                cmd.SetGlobalVectorArray(WayMoons,companions);
            }
            cmd.SetGlobalVectorArray(WayID,way);
            cmd.SetGlobalTexture(AstroStarsID,astroStars);
            cmd.SetGlobalTexture(GiantID,giant.Layer);
            Target(ref scene,"Deep radiance",w,h,true);
            Bind(cmd,scene);
            cmd.ClearRenderTarget(true,false,Color.clear);
            bool optics=p.View==FarView.Passage || p.View==FarView.Lens;
            // Overlap generation with the first part of the outer-belt shot.
            if(optics)PrepareBoundary(cmd,p.View==FarView.Passage);
            if(p.View==FarView.Galaxy)DrawGalaxy(cmd);
            else if(optics)Quad(cmd,bend,p.View==FarView.Passage?0:1);
            else Quad(cmd,voyage,0);
            if(path.Particles){
                cmd.SetComputeVectorArrayParam(emitter,Constants,frame.Data);
                cmd.SetComputeBufferParam(emitter,fieldKernel,OutPhotons,photons);
                cmd.DispatchCompute(emitter,fieldKernel,(Submitted+127)/128,1,1);
            }
            BeamPass(cmd,path,p);
            if(p.View==FarView.Minor || p.View==FarView.Ice)DrawRocks(cmd,path,p);
            if(p.Ship){
                var inverse=Quaternion.Inverse(p.Rotation);
                var primary=p.View==FarView.Giant?
                    Dir(inverse*p.Centre.normalized,Mathf.Clamp01(1/p.Centre.magnitude)):Vector4.zero;
                var albedo=p.Body==4?new Vector3(.59f,.43f,.29f):new Vector3(.241f,.489f,.591f);
                DrawOdyssey(cmd,inverse*p.Craft,inverse*p.Attitude,1,p.Drive,p.Scale,inverse*p.Sun,p.Direct,p.Ambient,
                    primary,albedo,p.Arrays);
            }
            cmd.SetGlobalTexture(Scene,scene);
            cmd.SetGlobalTexture(GroundDepth,new RenderTargetIdentifier(scene),RenderTextureSubElement.Depth);
            mrt[0]=ctx.cameraColorBuffer.nameID;
            bool motion=ctx.cameraMotionVectorsBuffer!=null && ctx.cameraMotionVectorsBuffer.rt;
            if(motion){
                mrt[1]=ctx.cameraMotionVectorsBuffer.nameID;
                cmd.SetRenderTarget(mrt,ctx.cameraDepthBuffer.nameID);
            }else cmd.SetRenderTarget(ctx.cameraColorBuffer.nameID,ctx.cameraDepthBuffer.nameID);
            cmd.SetViewport(new Rect(0,0,w,h));
            Quad(cmd,voyage,1);
            FinishLaunch(cmd,motion);
            if(drawnFrame<0)Debug.Log($"SOL_FIRST_DRAW {w}x{h} deep={p.View} motion={motion}");
        }

        void DrawGalaxy(CommandBuffer cmd)
        {
            // One 16 MiB arm field, re-used across all three survey cameras.
            if(!spiralArms || !spiralArms.IsCreated()){
                Target(ref spiralArms,"Spiral arm density",2048,2048,false,
                    UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm);
                Bind(cmd,spiralArms);
                Quad(cmd,milkyWay,0);
                Bind(cmd,scene);
            }
            cmd.SetGlobalTexture(ArmDensity,spiralArms);
            Submitted=131072<<frame.Quality;
            cmd.SetGlobalFloat(StarWeight,Mathf.Pow(1048576f/Submitted,.69f));
            Quad(cmd,milkyWay,1);
            cmd.DrawProcedural(Matrix4x4.identity,milkyWay,2,MeshTopology.Triangles,3,Submitted);
            if(((V)way[1]).sqrMagnitude>2.5f)return;
            const int sampleCount=4805;
            if(!stellarPositions){
                byte[] sources=AstroBytes("SolNearby");
                int rows=(sampleCount+255)/256;
                if(sources.Length!=rows*256*16)throw new InvalidOperationException("Invalid solar neighbourhood atlas");
                stellarPositions=new Texture2D(256,rows,TextureFormat.RGBAFloat,false,true){
                    name="SOL  /  Solar neighbourhood",hideFlags=HideFlags.HideAndDontSave,
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                stellarPositions.SetPixelData(sources,0);
                stellarPositions.Apply(false,true);
            }
            cmd.SetGlobalTexture(LocalStars,stellarPositions);
            cmd.DrawProcedural(Matrix4x4.identity,milkyWay,3,MeshTopology.Triangles,3,sampleCount);
            Submitted+=sampleCount;
        }

        void DrawMinorMap(CommandBuffer cmd)
        {
            if(catalogue==null || !catalogue.IsValid()){
                catalogue?.Release();
                var file=Resources.Load<TextAsset>("SolMinorBodies");
                if(!file)throw new InvalidOperationException("Missing small-body ephemeris");
                try{
                    using(var stream=new System.IO.MemoryStream(file.bytes,false))
                    using(var bin=new System.IO.BinaryReader(stream)){
                        if(System.Text.Encoding.ASCII.GetString(bin.ReadBytes(8))!="SBDBEL02")
                            throw new InvalidOperationException("Small-body header");
                        smallCount=0;
                        for(int k=0;k<4;k++)smallCount+=bin.ReadInt32();
                        if(smallCount<=0 || smallCount>40000 || smallCount*48L+24!=stream.Length)
                            throw new InvalidOperationException("Small-body range");
                        var data=new Vector4[3*smallCount];
                        for(int j=0;j<data.Length;j++)
                            data[j]=new Vector4(bin.ReadSingle(),bin.ReadSingle(),bin.ReadSingle(),bin.ReadSingle());
                        catalogue=new ComputeBuffer(data.Length,16){name="SOL  /  Small bodies"};
                        catalogue.SetData(data);
                    }
                }finally{Resources.UnloadAsset(file);}
            }
            cmd.SetGlobalBuffer(BodiesID,catalogue);
            cmd.SetGlobalVectorArray(DistanceID,MinorDistances);
            cmd.SetGlobalFloat(SmallDayID,(float)(SkyEphemeris.Clock+69.184/86400-(2461403.5-2451545.0)));
            cmd.DrawProcedural(Matrix4x4.identity,minorMap,0,MeshTopology.Triangles,6,smallCount);
            if(!chart.GateVisible)return;
            var centre=chart.Gate;
            cmd.SetGlobalVector(MapGateID,new Vector4((float)centre.X,(float)centre.Y,(float)centre.Z,
                (float)SystemChart.MouthDisplayRadius));
            way[0]=new Vector4((int)FarView.Passage,0,0,160+frame.Data[3].w);
            way[5]=new Vector4(0,0,136,78*Mathf.Deg2Rad);
            cmd.SetGlobalVectorArray(WayID,way);
            PrepareBoundary(cmd);
            Quad(cmd,bend,2);
        }
    }

    internal sealed partial class Voyage
    {
        internal Quaternion CelestialFrame => Pose.View==FarView.Ice?Belt:
            Pose.View==FarView.Passage?Gateway:Quaternion.identity;
    }
}
