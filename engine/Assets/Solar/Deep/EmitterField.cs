using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        static readonly int BeamConstants=Shader.PropertyToID("_Beam");
        static readonly int SpillEye=Shader.PropertyToID("_SpillEye");
        static readonly int BeamImage=Shader.PropertyToID("_DiscAtHull");
        readonly Vector4[] emitterFrame=new Vector4[6];
        Vector4[] raysAtHull;
        RenderTexture hullLight;
        int beamFrame=-1;
        Matrix4x4 opticalMap;

        void ReadBeams()
        {
            if(raysAtHull!=null)return;
            var file=Resources.Load<TextAsset>("SolBeam");
            if(!file)throw new InvalidOperationException("Missing screen transport");
            try{
                var data=file.GetData<Vector4>();
                if(data.Length!=6*161)throw new InvalidOperationException("Optical grid length");
                raysAtHull=new Vector4[data.Length];
                data.CopyTo(raysAtHull);
            }finally{Resources.UnloadAsset(file);}
        }

        void BeamPass(CommandBuffer cmd,Voyage path,VoyageCamera p)
        {
            bool passage=p.View==FarView.Passage && path.Shot>=7 && path.Shot<=9;
            bool lens=p.View==FarView.Lens && path.Shot==11 && p.EmissionRadius>=2.07f;
            bool giantSky=p.View==FarView.Giant && p.Ship && !path.Manual && !path.Study;
            cmd.SetGlobalVector(SpillEye,Dir(p.Observer,giantSky?1:0));
            if((!passage && !lens && !giantSky) || !p.Ship || path.Manual || path.Study){
                cmd.SetGlobalTexture(BeamImage,Texture2D.blackTexture);
                return;
            }
            if(lens){
                ReadBeams();
                TransitTiming.Plate(path.Seconds,out _,out var arrival);
                float frameIndex=160*Mathf.Clamp01(arrival);
                int k=Mathf.Min(159,Mathf.FloorToInt(frameIndex));
                for(int i=0;i<6;i++){
                    int j=6*k+i;
                    emitterFrame[i]=Vector4.LerpUnclamped(raysAtHull[j],raysAtHull[j+6],frameIndex-k);
                }
                if(Mathf.Abs(emitterFrame[0].w-p.EmissionRadius)>.003f)
                    throw new InvalidOperationException("Emitter and receiver epochs differ");
                beamFrame=Time.frameCount;
                opticalMap=Matrix4x4.identity;
                for(int j=0;j<3;j++)for(int k0=0;k0<3;k0++)opticalMap[j,k0]+=emitterFrame[3+j][k0];
                cmd.SetGlobalVectorArray(BeamConstants,emitterFrame);
            }else{
                emitterFrame[0]=new Vector4(1,0,0,0);
                emitterFrame[1]=new Vector4(0,1,0,0);
                emitterFrame[2]=new Vector4(0,0,1,0);
                for(int i=3;i<6;i++)emitterFrame[i]=Vector4.zero;
                cmd.SetGlobalVectorArray(BeamConstants,emitterFrame);
            }
            if(!hullLight || !hullLight.IsCreated()){
                Release(ref hullLight);
                var desc=new RenderTextureDescriptor(768,384,GraphicsFormat.R16G16B16A16_SFloat,0){
                    msaaSamples=1,useMipMap=true,autoGenerateMips=false,useDynamicScale=false};
                hullLight=new RenderTexture(desc){
                    name="SOL / Local celestial sphere",hideFlags=HideFlags.HideAndDontSave,
                    wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Trilinear};
                if(!hullLight.Create())throw new InvalidOperationException("Emitter sphere");
                Debug.Log("SOL_COMOVING emitter rays=294912, epochs=161");
            }
            cmd.SetGlobalTexture(BeamImage,Texture2D.blackTexture);
            Bind(cmd,hullLight);
            if(giantSky)Quad(cmd,voyage,2);
            else Quad(cmd,bend,passage?4:3);
            cmd.GenerateMips(hullLight);
            cmd.SetGlobalTexture(BeamImage,hullLight);
            Bind(cmd,scene);
        }
    }
}
