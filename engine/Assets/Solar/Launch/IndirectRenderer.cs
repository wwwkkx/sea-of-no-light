using System;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        // Two-sided hemispherical response per rigid element, plus a
        // depth-rejected outdoor visibility map over the launch complex.
        readonly string irradianceDirectory=Environment.GetEnvironmentVariable("SOL_FEATURE_LIGHT");
        Texture2D rangeHorizon,rangeFan;
        readonly string fanFile=Environment.GetEnvironmentVariable("SOL_FEATURE_FAN");
        static readonly int RangeFan=Shader.PropertyToID("_RangeFan");
        static readonly int UseFan=Shader.PropertyToID("_UseRangeFan");
        void BindRangeSurface(CommandBuffer cmd)
        {
            bool active=frame.Geo && flight.Body==0 && flight.Launch.Active && !string.IsNullOrEmpty(fanFile);
            cmd.SetGlobalFloat(UseFan,active?1:0);
            if(!active)return;
            if(!rangeFan){
                var data=File.ReadAllBytes(fanFile);
                if(data.Length!=4096*4096*4)throw new InvalidDataException("Invalid terrace atlas");
                var t=new Texture2D(4096,4096,GraphicsFormat.R8G8B8A8_UNorm,TextureCreationFlags.MipChain){
                    name="SOL / alluvial runoff",hideFlags=HideFlags.HideAndDontSave,
                    filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
                };
                t.SetPixelData(data,0);
                t.Apply(true,true);
                rangeFan=t;
                Debug.Log("SOL_FAN atlas metres 2304");
            }
            cmd.SetGlobalTexture(RangeFan,rangeFan);
        }
        static readonly int RangeLighting=Shader.PropertyToID("_RangeLighting");
        static readonly int RangeSurface=Shader.PropertyToID("_RangeSurface");
        Color32[] Indirect(int part,int count){
            var outColour=new Color32[count];
            if(string.IsNullOrEmpty(irradianceDirectory)){
                for(int i=0;i<count;i++)outColour[i]=new Color32(255,255,0,128);
                return outColour;
            }
            var name=part.ToString("D2")+"-"+((LaunchPart)part).ToString()+".lit";
            byte[] data=File.ReadAllBytes(Path.Combine(irradianceDirectory,name));
            if(data.Length!=count*4)throw new InvalidDataException("Invalid visibility for "+name);
            for(int i=0;i<count;i++)outColour[i]=new Color32(data[4*i],data[4*i+1],data[4*i+2],data[4*i+3]);
            if(part==0)Debug.Log("SOL_DIFFUSE_TRANSFER deterministic two-sided");
            return outColour;
        }
        void BindHorizon(CommandBuffer cmd,bool terrace){
            if(!terrace || string.IsNullOrEmpty(irradianceDirectory)){
                cmd.SetGlobalFloat(RangeLighting,0);
                return;
            }
            if(!rangeHorizon){
                var data=File.ReadAllBytes(Path.Combine(irradianceDirectory,"horizon.bin"));
                int w=(int)Math.Round(Math.Sqrt(data.Length/6.0));
                if(data.Length!=6*w*w || w%4!=0)throw new InvalidDataException("Invalid ground horizon");
                var map=new Texture2D(w,3*w/4,GraphicsFormat.R16G16B16A16_SFloat,TextureCreationFlags.None){
                    name="SOL / range visibility",hideFlags=HideFlags.HideAndDontSave,
                    filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                };
                map.SetPixelData(data,0);
                map.Apply(false,true);
                rangeHorizon=map;
                Debug.Log("SOL_RANGE_SKY "+w+"x"+(w*3/4));
            }
            cmd.SetGlobalFloat(RangeLighting,1);
            cmd.SetGlobalTexture(RangeSurface,rangeHorizon);
        }
    }
}
