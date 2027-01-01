using System;
using System.IO;
using System.Runtime.InteropServices;
using Wspace;

namespace AresW
{
    public static class BakeGeometry
    {
        public static void Dump(string directory)
        {
            int vertices=0, triangles=0;
            for(int i=0;i<(int)LaunchPart.Count;i++){
                var m=LaunchMesh.Build((LaunchPart)i);
                string path=Path.Combine(directory,$"{i:D2}-{(LaunchPart)i}.mesh");
                var v=m.Vertices;
                var ix=m.Indices;
                if(v.Length==0 || ix.Length%3!=0)throw new InvalidDataException(path);
                foreach(var vertex in v){
                    if(!float.IsFinite(vertex.x+vertex.y+vertex.z+vertex.nx+vertex.ny+vertex.nz+vertex.u+vertex.v))
                        throw new InvalidDataException("Nonfinite vertex "+i);
                }
                foreach(int t in ix)if(t<0 || t>=v.Length)throw new InvalidDataException("Bad index "+i);
                using(var f=new FileStream(path,FileMode.CreateNew)){
                    f.Write(BitConverter.GetBytes(v.Length));
                    f.Write(BitConverter.GetBytes(ix.Length));
                    f.Write(MemoryMarshal.AsBytes(v.AsSpan()));
                    f.Write(MemoryMarshal.AsBytes(ix.AsSpan()));
                }
                vertices+=v.Length;triangles+=ix.Length/3;
                Console.WriteLine($"{i:D2} {(LaunchPart)i,-18} {v.Length,9} vertices {ix.Length/3,9} triangles");
            }
            Console.WriteLine($"All templates {vertices} vertices {triangles} triangles");
        }
    }
}
