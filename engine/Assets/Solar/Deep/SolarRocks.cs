using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        static readonly int RockVB=Shader.PropertyToID("_RockVB");
        static readonly int RockInstances=Shader.PropertyToID("_RockInstances");
        static readonly int RockLight=Shader.PropertyToID("_RockLight");
        static readonly int RockDepth=Shader.PropertyToID("_RockDepth");
        static readonly int RockImage=Shader.PropertyToID("_RockImage");
        readonly Vector4[] rockLight=new Vector4[4];
        readonly RockGroup[] rockSet=new RockGroup[4];
        int rocksAt=int.MinValue;
        RenderTexture rockShadow,rockProbe;
        static readonly int SpillOrigin=Shader.PropertyToID("_SpillOrigin");

        void ClearMineralProbe(CommandBuffer cmd,VoyageCamera p)
        {
            if(!rockProbe || !rockProbe.IsCreated()){
                Release(ref rockProbe);
                var desc=new RenderTextureDescriptor(768,384,GraphicsFormat.R16G16B16A16_SFloat,24){
                    msaaSamples=1,useMipMap=true,autoGenerateMips=false,useDynamicScale=false};
                rockProbe=new RenderTexture(desc){
                    hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Trilinear,
                    wrapMode=TextureWrapMode.Clamp,name="SOL / Mineral sky"};
                if(!rockProbe.Create())throw new InvalidOperationException("Mineral sky");
                Debug.Log("SOL_MINERAL_SKY basis=paraboloid directions=2");
            }
            cmd.SetGlobalVector(SpillOrigin,Dir(p.Craft));
            cmd.SetGlobalTexture(BeamImage,Texture2D.blackTexture);
            Bind(cmd,rockProbe);
            cmd.ClearRenderTarget(true,true,Color.clear);
            Bind(cmd,scene);
        }
        void ReadMineralProbe(CommandBuffer cmd,VoyageCamera p)
        {
            cmd.GenerateMips(rockProbe);
            cmd.SetGlobalTexture(BeamImage,rockProbe);
            cmd.SetGlobalVector(SpillEye,Dir(p.Observer,p.Body==-4?3:2));
            Bind(cmd,scene);
        }

        void ReleaseRocks()
        {
            for(int k=0;k<rockSet.Length;k++){rockSet[k]?.Dispose();rockSet[k]=null;}
            rocksAt=int.MinValue;
            Release(ref rockShadow);
            Release(ref rockProbe);
        }

        void LoadRocks(int site)
        {
            ReleaseRocks();
            var main=rockSet[0]=new RockGroup();
            if(site>=0){
                var entry=SmallBodies.Data[site];
                if(entry.Shape>=0)main.Read(entry.Shape,-1);
                else {
                    if(entry.Map>=0)main.Read(-1,entry.Map);
                    main.Generate(entry.Map>=0?58:68,338,entry.Map>=0);
                }
                Q rot=entry.Map>=0?Q.Euler(0,180,0):Q.Euler(-21,13,9);
                main.One(V.zero,1,rot,entry.Shape==-2?new V(1,.68f,.88f):V.one,(int)entry.Material);
            }else if(site==-2){
                // A fictional triple system. No claim of a close approach
                // to a specific catalogued asteroid along the Lambert arc.
                if(!main.Relief(4))main.Read(4,-1);
                main.One(new V(-765,123,3380),762,Q.Euler(38,-11,-32),new V(1,1.14f,1.08f),1,.046f);
                var satellite=rockSet[1]=new RockGroup();
                satellite.Generate(42,29,false);
                satellite.One(new V(472,-294,4540),213,Q.Euler(16,61,13),new V(.89f,.81f,1),2,.11f);
                var parent=rockSet[2]=new RockGroup();
                // The far flank comes over the port shoulder only after
                // clearing the smaller two fragments. Keep the escape lane.
                if(!parent.Relief(2))parent.Read(2,-1);
                parent.One(new V(-2760,980,9140),2214,Q.Euler(24,69,-20),
                    new V(1,.941f,1.057f),1,.012f);
            }else if(site==-3){
                // The distant body shares the measured bilobate silhouette of
                // Arrokoth. The encounter itself belongs to the scenario.
                if(!main.Relief(0))main.Read(0,-1);
                // Sidelight the measured depression and the bright saddle. The
                // observer, not a spin of the body, drives the parallax.
                var phase=Q.LookRotation(new V(-13.9f,24,29.2f),V.up);
                main.One(new V(-13900,24000,15070),19486.36f,
                    phase*Q.Euler(46,9,16),V.one,3,.000109663f);
            }else if(site==-4){
                var tube=new RockGroup.Corridor();
                if(!main.Relief(6))main.Generate(24,83,false);
                main.Cluster(0,tube);
                for(int j=1;j<4;j++){
                    var group=rockSet[j]=new RockGroup();
                    if(j!=1 || !group.Relief(5))group.Generate(j==1?12:j==2?5:3,16*j,false);
                    group.Cluster(j,tube);
                }
                Debug.Log($"SOL_CORRIDOR separated=true relocations={tube.Retries}");
            }else throw new InvalidOperationException("Small body selection");
            int count=0;long polys=0;float margin=float.MaxValue;
            for(int j=0;j<rockSet.Length;j++){
                var group=rockSet[j];if(group==null)continue;
                count+=group.Count;polys+=(long)group.Count*group.PolygonCount;
                margin=Mathf.Min(margin,group.Margin);
            }
            rocksAt=site;
            Debug.Log($"SOL_ROCKS id={site} objects={count} inputTriangles={polys} clearanceLowerBoundM={(site==-4?margin:0):F2}");
        }

        void RockPass(CommandBuffer cmd,RockGroup group,int pass)
        {
            cmd.SetGlobalBuffer(RockVB,group.Vertices);
            cmd.SetGlobalBuffer(RockInstances,group.Instances);
            cmd.DrawProcedural(group.Faces,Matrix4x4.identity,stones,pass,MeshTopology.Triangles,
                group.Faces.count,group.Count*(pass==2?2:1));
        }
        void DrawRocks(CommandBuffer cmd,Voyage trip,VoyageCamera p)
        {
            int site=trip.Study?trip.ObjectId:p.Body;
            if(rocksAt!=site)LoadRocks(site);
            bool probe=site<=-2 && p.Ship && !trip.Manual && !trip.Study && frame.Quality>=3;
            if(probe)ClearMineralProbe(cmd,p);
            var main=rockSet[0];
            cmd.SetGlobalTexture(RockImage,main.Map?main.Map:Texture2D.whiteTexture);
            bool cast=site!=-4 || frame.Quality>=1;
            V a=V.Cross(Mathf.Abs(p.Sun.y)<.95f?V.up:V.forward,p.Sun).normalized;
            V b=V.Cross(p.Sun,a);
            rockLight[0]=main.First;
            int side=frame.Quality==0?512:frame.Quality==1?768:frame.Quality==2?1024:
                site==-3?4096:site==-2?3072:site==-4?2048:1536;
            if(site==-4){
                float texel=2720f/(.37f*side);
                var at=new V(0,0,p.Observer.z+1275);
                float u=V.Dot(at,a),v=V.Dot(at,b);
                at+=a*(Mathf.Round(u/texel)*texel-u)+b*(Mathf.Round(v/texel)*texel-v);
                rockLight[0]=Dir(at,2720);
            }
            rockLight[1]=Dir(a,cast?1f/side:0);
            rockLight[2]=Dir(b,0);
            rockLight[3]=Dir(p.Sun,0);
            cmd.SetGlobalVectorArray(RockLight,rockLight);
            if(cast){
                Target(ref rockShadow,"Minor body relief",side,side,false,
                    site<0 && frame.Quality>=3?GraphicsFormat.R32_SFloat:GraphicsFormat.R16_SFloat);
                if(site==-2){
                    // Separated frusta recover metre-scale shadows on
                    // all three members of the sparse main-belt encounter.
                    foreach(var group in rockSet)if(group!=null){
                        rockLight[0]=group.First;
                        cmd.SetGlobalVectorArray(RockLight,rockLight);
                        cmd.SetGlobalTexture(RockDepth,Texture2D.blackTexture);
                        Bind(cmd,rockShadow);
                        cmd.ClearRenderTarget(false,true,Color.clear);
                        RockPass(cmd,group,1);
                        Bind(cmd,scene);
                        cmd.SetGlobalTexture(RockDepth,rockShadow);
                        RockPass(cmd,group,0);
                        if(probe){Bind(cmd,rockProbe);RockPass(cmd,group,2);}
                    }
                    if(probe)ReadMineralProbe(cmd,p);
                    return;
                }
                Bind(cmd,rockShadow);
                cmd.ClearRenderTarget(false,true,Color.clear);
                if(site==-4){foreach(var group in rockSet)if(group!=null)RockPass(cmd,group,1);}
                else RockPass(cmd,main,1);
                Bind(cmd,scene);
            }
            cmd.SetGlobalTexture(RockDepth,cast?(Texture)rockShadow:Texture2D.blackTexture);
            foreach(var group in rockSet)if(group!=null)RockPass(cmd,group,0);
            if(probe){
                Bind(cmd,rockProbe);
                // Keep the coarse and medium pieces. The other fragments
                // remain in the primary shot and sunlight visibility pass.
                for(int j=0;j<2;j++)if(rockSet[j]!=null)RockPass(cmd,rockSet[j],2);
                ReadMineralProbe(cmd,p);
            }
        }
    }
}
