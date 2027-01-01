using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Wspace.Planets;

namespace Wspace
{
    // The sky on one world can show another without opening a second terrain
    // archive. Load only the three small optical profiles, then release CPU data.
    internal sealed partial class SolarRenderer
    {
        static readonly int Satellites=Shader.PropertyToID("_SolSatellites");
        static readonly int RingProfile=Shader.PropertyToID("_SolRings");
        static readonly int VenusUvi=Shader.PropertyToID("_SolUvi");
        static readonly int HasProfiles=Shader.PropertyToID("_SolMeasured");
        static readonly int LimbProfile=Shader.PropertyToID("_SolEclipseLimb");
        static readonly int HasLimb=Shader.PropertyToID("_SolEclipseData");
        Texture2D pair,opacity,ultraviolet,limb;
        bool limbTried;

        static Texture2D Plane(BinaryReader reader,string name,int w,int h,int channels,TextureFormat format,bool linear,bool clamp)
        {
            int count=reader.ReadInt32();
            uint crc=reader.ReadUInt32();
            if(count!=checked(w*h*channels))throw new InvalidDataException("Invalid optical plane extent");
            byte[] pixels=reader.ReadBytes(count);
            if(pixels.Length!=count || PlanetArchive.Checksum(pixels,count)!=crc)
                throw new InvalidDataException("Optical plane checksum failed");
            var map=new Texture2D(w,h,format,true,linear){
                name="SOL  /  "+name,hideFlags=HideFlags.HideAndDontSave,
                wrapModeU=clamp?TextureWrapMode.Clamp:TextureWrapMode.Repeat,
                wrapModeV=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            try{
                map.SetPixelData(pixels,0);
                map.Apply(true,true);
                return map;
            }catch{
                CoreUtils.Destroy(map);
                throw;
            }
        }
        void OpenProfiles()
        {
            string file=Path.Combine(geography.DataRoot,"Sunlight.solx");
            if(!File.Exists(file))return;
            try{
                using(var r=new BinaryReader(File.OpenRead(file))){
                    if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="SOLLIT01")
                        throw new InvalidDataException("Optical data version");
                    pair=Plane(r,"Earth and Moon",1024,512,4,TextureFormat.RGBA32,false,false);
                    opacity=Plane(r,"Cassini UVIS",8192,1,2,TextureFormat.R16,true,true);
                    ultraviolet=Plane(r,"Akatsuki 365 nm",2048,1024,2,TextureFormat.RG16,true,false);
                    if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Optical data length");
                }
                Debug.Log("SOL_PHOTOMETRY Earth Moon Cassini Akatsuki");
            }catch(Exception e)when(PlanetArchive.OptionalFailure(e) || e is UnityException || e is ArgumentException){
                CloseProfiles();
                Debug.LogWarning("SOL_PHOTOMETRY_FALLBACK "+e.Message);
            }
        }
        void ReadLimb()
        {
            limbTried=true;
            TextAsset source=null;
            try {
                source=Resources.Load<TextAsset>("EclipseLimb");
                if(!source)throw new InvalidDataException("Missing eclipse profile");
                using(var r=new BinaryReader(new MemoryStream(source.bytes,false))){
                    limb=Plane(r,"GONG and SUVI",1024,96,2,TextureFormat.RG16,true,false);
                }
                Debug.Log("SOL_ECLIPSE_LIMB GONG_CT GONG_TD GOES16_SUVI");
            }catch(Exception e)when(PlanetArchive.OptionalFailure(e) || e is UnityException || e is ArgumentException){
                Debug.LogWarning("SOL_ECLIPSE_LIMB_FALLBACK "+e.Message);
            }finally{
                if(source)Resources.UnloadAsset(source);
            }
        }
        void BindProfiles(CommandBuffer cmd)
        {
            // Load just once, after the first event request. Both the live
            // sky and a recalled telescope shot use the same tangent axes.
            if(!limbTried && frame.Data[22].y>.5f)ReadLimb();
            cmd.SetGlobalInt(HasLimb,limb?1:0);
            cmd.SetGlobalTexture(LimbProfile,limb?limb:Texture2D.blackTexture);
            cmd.SetGlobalInt(HasProfiles,pair?1:0);
            cmd.SetGlobalTexture(Satellites,pair?pair:Texture2D.blackTexture);
            cmd.SetGlobalTexture(RingProfile,opacity?opacity:Texture2D.blackTexture);
            cmd.SetGlobalTexture(VenusUvi,ultraviolet?ultraviolet:Texture2D.blackTexture);
        }
        void CloseProfiles()
        {
            CoreUtils.Destroy(limb);limb=null;limbTried=false;
            CoreUtils.Destroy(pair);pair=null;
            CoreUtils.Destroy(opacity);opacity=null;
            CoreUtils.Destroy(ultraviolet);ultraviolet=null;
        }
    }
}
