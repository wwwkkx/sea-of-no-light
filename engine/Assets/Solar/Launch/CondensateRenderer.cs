using System;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        // Fixed metre grid in trench axes. Only two neighboring density
        // fields are resident. They are streamed by physical time, never
        // by image number, shutter sample count or Unity frame delta.
        [Serializable]
        sealed class Lattice
        {
            public int nx=400,ny=80,nz=192;
            public float spacing=2;
            public int Size=>checked(nx*ny*nz*4);
            public static Lattice Open(string folder)
            {
                string path=Path.Combine(folder,"lattice.json");
                var grid=File.Exists(path)?JsonUtility.FromJson<Lattice>(File.ReadAllText(path)):new Lattice();
                if(grid==null || grid.nx<8 || grid.ny<4 || grid.nz<8 ||
                   grid.nx>768 || grid.ny>156 || grid.nz>352 || grid.Size>132000000 ||
                   !(grid.spacing>=1 && grid.spacing<=3))
                    throw new InvalidDataException("Plume lattice");
                return grid;
            }
        }
        sealed class WaterGrid
        {
            internal Texture3D Map;
            internal int Tick=-1;
            internal Vector3 Bounds;

            public void Load(string folder,int i,byte[] cells,Lattice lattice)
            {
                if(Tick==i && Map)return;
                int X=lattice.nx,Y=lattice.ny,Z=lattice.nz;
                string path=Path.Combine(folder,i.ToString("D4")+".vol");
                using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072))
                using(var header=new BinaryReader(f)){
                    int a=header.ReadInt32(),b=header.ReadInt32(),c=header.ReadInt32(),d=header.ReadInt32();
                    int e=header.ReadInt32(),g=header.ReadInt32();
                    int stride=4*(b-a);
                    if(a<0 || b>X || c<0 || d>Y || e<0 || g>Z || stride<=0 || c>=d || e>=g ||
                        f.Length!=24L+(long)stride*(d-c)*(g-e))
                        throw new InvalidDataException("Invalid plume domain "+i);
                    Bounds=lattice.spacing*new Vector3(Math.Max(X/2-a,b-X/2),d,Math.Max(Z/2-e,g-Z/2));
                    Array.Clear(cells,0,cells.Length);
                    for(int z=e;z<g;z++)for(int y=c;y<d;y++){
                        int j=4*(X*(Y*z+y)+a);
                        int n=stride;
                        while(n>0){
                            int r=f.Read(cells,j,n);
                            if(r<=0)throw new EndOfStreamException("Incomplete plume");
                            j+=r;n-=r;
                        }
                    }
                }
                if(!Map)Map=new Texture3D(X,Y,Z,GraphicsFormat.R8G8B8A8_UNorm,TextureCreationFlags.None){
                    name="SOL / water optical coefficients",hideFlags=HideFlags.HideAndDontSave,
                    filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                };
                Map.SetPixelData(cells,0);
                Map.Apply(false,false);
                Tick=i;
            }
            public void Clear(){if(Map)CoreUtils.Destroy(Map);Map=null;Tick=-1;}
        }
        readonly WaterGrid[] waterSlice={new WaterGrid(),new WaterGrid()};
        static readonly int WaterA=Shader.PropertyToID("_WaterA"),WaterB=Shader.PropertyToID("_WaterB"),
            WaterArea=Shader.PropertyToID("_WaterArea"),WaterRange=Shader.PropertyToID("_WaterRange");
        readonly string waterDirectory=Environment.GetEnvironmentVariable("SOL_FEATURE_VOXELS");
        byte[] waterMemory;
        Lattice waterShape;
        Vector4 waterArea;
        void FreeCondensate(){
            foreach(var w in waterSlice)w.Clear();
            waterMemory=null;
            waterShape=null;
            waterArea=Vector4.zero;
        }
        void PrepareWater(CommandBuffer cmd,double flightTime,bool onSite)
        {
            if(!onSite || string.IsNullOrEmpty(waterDirectory) || flightTime< -3.5 || flightTime>=16.5){
                cmd.SetGlobalVector(WaterArea,Vector4.zero);
                waterArea=Vector4.zero;
                return;
            }
            if(waterMemory==null){
                var shape=waterShape=Lattice.Open(waterDirectory);
                waterMemory=new byte[shape.Size];
                Debug.Log($"SOL_WATER_GRID {shape.nx}x{shape.ny}x{shape.nz} h={shape.spacing} hz=24 retained=2");
            }
            double t=(flightTime+3.5)*24;
            int i=(int)t;
            WaterGrid first=waterSlice[i&1],second=waterSlice[1-(i&1)];
            first.Load(waterDirectory,i,waterMemory,waterShape);
            second.Load(waterDirectory,i+1,waterMemory,waterShape);
            float dx=waterShape.spacing;
            cmd.SetGlobalVector(WaterRange,new Vector4(1/(dx*waterShape.nx),
                1/(dx*waterShape.ny),1/(dx*waterShape.nz),dx));
            var box=Vector3.Max(first.Bounds,second.Bounds)+new Vector3(4,4,4);
            box=Vector3.Max(box,new Vector3(19,18,12));
            waterArea=new Vector4(box.x,box.y,box.z,1+(float)(t-i));
            cmd.SetGlobalVector(WaterArea,waterArea);
            cmd.SetGlobalTexture(WaterA,first.Map);
            cmd.SetGlobalTexture(WaterB,second.Map);
        }
    }
}
