using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using WaxMaxing.World;

// Compile against either revision of WaxField and WaxMesh. The signature covers the actual ordered raw output.
internal static class WaxMeshProbe
{
    static readonly List<double> times=new List<double>();
    static long builds,vertices,heated,indices;
    static void Snapshot(WaxField field,WaxMesh mesh,BinaryWriter writer,SortedSet<int> ids)
    {
        foreach(int chunk in ids)
        {
            mesh.Build(field,chunk);
            writer.Write(chunk);writer.Write(mesh.Vertices.Count);
            for(int i=0;i<mesh.Vertices.Count;i++)
            {
                var p=mesh.Vertices[i];var n=mesh.Normals[i];
                writer.Write(p.X);writer.Write(p.Y);writer.Write(p.Z);writer.Write(n.X);writer.Write(n.Y);writer.Write(n.Z);
                writer.Write(mesh.Warmth[i]); if(mesh.Warmth[i]!=0) heated++;
            }
            writer.Write(mesh.Triangles.Count);foreach(int index in mesh.Triangles) writer.Write(index);
            builds++;vertices+=mesh.Vertices.Count;indices+=mesh.Triangles.Count;
        }
    }
    static void Check(int width,int height,int depth,int seed,BinaryWriter writer)
    {
        var field=new WaxField(width,height,depth,seed);
        var ids=new SortedSet<int>();
        int count=field.ChunksX*field.ChunksY*field.ChunksZ;
        for(int i=0;i<count;i+=count>100?11:1) ids.Add(i);
        ids.Add(count-1);
        var mesh=new WaxMesh();
        Snapshot(field,mesh,writer,ids);
        var changed=new SortedSet<int>();
        field.ChunkDirty+=chunk=>changed.Add(chunk);
        var random=new Random(seed);
        for(int pass=0;pass<3;pass++)
        {
            changed.Clear();
            var cells=new SortedDictionary<int,int>();
            int maxX=Math.Min(width,36),maxY=Math.Min(height,24),maxZ=Math.Min(depth,36);
            for(int i=0;i<360;i++)
            {
                int x=random.Next(maxX),y=height-1-random.Next(maxY),z=random.Next(maxZ);
                cells[(z*height+y)*width+x]=Math.Min((int)field.GetDensity(x,y,z),random.Next(3)==0?0:random.Next(1,255));
            }
            using(var bytes=new MemoryStream())
            using(var data=new BinaryWriter(bytes))
            {
                data.Write(0x31444d57);data.Write(field.Seed);data.Write(field.Revision+1);data.Write(cells.Count);
                foreach(var cell in cells)
                {
                    data.Write(cell.Key);data.Write((byte)cell.Value);
                    data.Write(cell.Value>0 && cell.Key%9==0?12f:0f);
                }
                if(!field.ApplyDelta(bytes.ToArray())) throw new Exception("Failed to construct density/heat fixture.");
            }
            ids.UnionWith(changed); Snapshot(field,mesh,writer,ids);
            if(pass==2 && width>32)
            {
                for(int sample=0;sample<36;sample++)
                {
                    var clock=Stopwatch.StartNew();
                    foreach(int chunk in changed) mesh.Build(field,chunk);
                    clock.Stop(); if(sample>=4) times.Add(clock.Elapsed.TotalMilliseconds/changed.Count);
                }
            }
            field.AdvanceHeat(13f);
        }
    }
    // At 2^24, adding one survives only if the runtime keeps wider intermediates.
    // Mono can use either precision on the same architecture.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool UsesWideIntermediates(float value) { return value+1f-value==1f; }

    static void Main()
    {
        using(var hash=SHA256.Create())
        using(var stream=new CryptoStream(Stream.Null,hash,CryptoStreamMode.Write))
        using(var writer=new BinaryWriter(stream))
        {
            Check(1,1,1,32,writer);
            Check(17,3,35,47,writer);
            Check(48,16,32,589,writer);
            Check(111,39,35,8203,writer);
            Check(400,48,200,479,writer);
            writer.Flush();stream.FlushFinalBlock();
            string signature=BitConverter.ToString(hash.Hash).Replace("-","");
            Console.WriteLine("sha256="+signature+" builds="+builds+" vertices="+vertices+" warmth="+heated+" indices="+indices);
            string reference=UsesWideIntermediates(16777216f) ?
                "75EF51558CE516448916CE31AB8EED3452EBD8163EF64146CF22BE8793265BA2" :
                "8386D2E2F3A7A88E0FB21F767326073EAB05DA200C5696C28AE801BFDE15A7EF";
            if(signature!=reference)
                throw new InvalidDataException("Mesh output differs from the pre-optimization reference.");
        }
        times.Sort();
        Console.WriteLine("Per changed chunk, "+times.Count+" samples: median_ms="+times[times.Count/2].ToString("F5")+
            " p95_ms="+times[(int)Math.Ceiling(.95*times.Count)-1].ToString("F5"));
    }
}
