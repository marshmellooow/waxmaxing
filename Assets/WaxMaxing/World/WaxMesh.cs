using System;
using System.Collections.Generic;

namespace WaxMaxing.World
{
    // One dual vertex per grid corner. Adjacent chunks solve it from exactly the same eight samples.
    public sealed class WaxMesh
    {
        public readonly List<WaxPoint> Vertices=new List<WaxPoint>(), Normals=new List<WaxPoint>();
        public readonly List<byte> Warmth=new List<byte>();
        public readonly List<int> Triangles=new List<int>();
        const int CornerSide=WaxField.Chunk+1, HaloSide=WaxField.Chunk+2, HaloSlice=HaloSide*HaloSide;
        readonly int[] corners=new int[CornerSide*CornerSide*CornerSide];
        readonly byte[] density=new byte[HaloSlice*HaloSide], heat=new byte[HaloSlice*HaloSide];
        static readonly int[] ToSample={0,1,HaloSide,HaloSide+1,HaloSlice,HaloSlice+1,HaloSlice+HaloSide,HaloSlice+HaloSide+1};
        static readonly Shape[] binary=BinaryShapes();
        readonly int[] samples=new int[8];
        bool heated,pristine;
        int x0,y0,z0;

        public void Build(WaxField field,int chunk)
        {
            Vertices.Clear(); Normals.Clear(); Warmth.Clear(); Triangles.Clear();
            int cx=chunk%field.ChunksX, cy=chunk/field.ChunksX%field.ChunksY, cz=chunk/(field.ChunksX*field.ChunksY);
            x0=cx*WaxField.Chunk; y0=cy*WaxField.Chunk; z0=cz*WaxField.Chunk;
            int x1=Math.Min(x0+WaxField.Chunk,field.Width), y1=Math.Min(y0+WaxField.Chunk,field.Height), z1=Math.Min(z0+WaxField.Chunk,field.Depth);

            bool virginNeighbourhood=true;
            for(int k=Math.Max(0,cz-1);k<=Math.Min(field.ChunksZ-1,cz+1) && virginNeighbourhood;k++)
            for(int j=Math.Max(0,cy-1);j<=Math.Min(field.ChunksY-1,cy+1) && virginNeighbourhood;j++)
            for(int i=Math.Max(0,cx-1);i<=Math.Min(field.ChunksX-1,cx+1);i++)
                if (field.ChunkRevision(field.ChunkId(i,j,k))!=0) { virginNeighbourhood=false; break; }
            int initial=virginNeighbourhood?field.InitialSector(cx,cz,y0,y1):0;
            pristine=virginNeighbourhood;
            if(initial<0) return;
            if (initial>0 && x0>0 && y0>0 && z0>0 && x1<field.Width && y1<field.Height && z1<field.Depth) return;
            Array.Clear(corners,0,corners.Length);
            heated=field.CopyMeshSamples(x0,y0,z0,density,heat);
            if(initial>0 && field.Width>=96)
            {
                int faces=(x0==0?1:0)+(x1==field.Width?1:0)+(y0==0?1:0)+(y1==field.Height?1:0)+(z0==0?1:0)+(z1==field.Depth?1:0);
                if(faces==1)
                {
                    int axis=x0==0||x1==field.Width?0:y0==0||y1==field.Height?1:2;
                    bool positive=axis==0?x1==field.Width:axis==1?y1==field.Height:z1==field.Depth;
                    int u=axis==0?y1-y0:axis==1?z1-z0:x1-x0, v=axis==0?z1-z0:axis==1?x1-x0:y1-y0;
                    if(u>1 && v>1)
                    {
                        Plane(field,axis,positive?axis==0?x1-x0:axis==1?y1-y0:z1-z0:0,u,v,positive);
                        return;
                    }
                }
            }

            for(int z=z0;z<z1;z++) for(int y=y0;y<y1;y++)
            {
                int sample=((z-z0+1)*HaloSide+y-y0+1)*HaloSide+1;
                for(int x=x0;x<x1;x++,sample++)
                {
                    if(density[sample]==0) continue;
                    if(density[sample-1]==0) Face(field,x,y,z,0,false);
                    if(density[sample+1]==0) Face(field,x+1,y,z,0,true);
                    if(density[sample-HaloSide]==0) Face(field,x,y,z,1,false);
                    if(density[sample+HaloSide]==0) Face(field,x,y+1,z,1,true);
                    if(density[sample-HaloSlice]==0) Face(field,x,y,z,2,false);
                    if(density[sample+HaloSlice]==0) Face(field,x,y,z+1,2,true);
                }
            }
        }

        // Preserve every edge vertex of the dense tessellation. This remains watertight when an
        // adjacent sector is carved and remeshed or when a restored world mixes flat and cut sectors.
        void Plane(WaxField field,int axis,int offset,int width,int height,bool positive)
        {
            int middle=PlaneCorner(field,axis,offset,width/2,height/2);
            int last=PlaneCorner(field,axis,offset,0,0);
            int circumference=2*(width+height);
            for(int i=1;i<=circumference;i++)
            {
                int u,v;
                if(i<=width) { u=i; v=0; }
                else if(i<=width+height) { u=width; v=i-width; }
                else if(i<=2*width+height) { u=2*width+height-i; v=height; }
                else { u=0; v=circumference-i; }
                int next=PlaneCorner(field,axis,offset,u,v);
                Triangles.Add(middle); Triangles.Add(positive?last:next); Triangles.Add(positive?next:last);
                last=next;
            }
        }
        int PlaneCorner(WaxField field,int axis,int offset,int u,int v)
        {
            return AddCorner(field,x0+(axis==0?offset:axis==1?v:u),y0+(axis==0?u:axis==1?offset:v),z0+(axis==0?v:axis==1?u:offset));
        }

        void Face(WaxField field,int x,int y,int z,int axis,bool positive)
        {
            // Cyclic tangents: y×z = x, z×x = y, x×y = z.
            int a=AddCorner(field,x,y,z);
            int b=AddCorner(field,x+(axis==2?1:0),y+(axis==0?1:0),z+(axis==1?1:0));
            int c=AddCorner(field,x+(axis!=0?1:0),y+(axis!=1?1:0),z+(axis!=2?1:0));
            int d=AddCorner(field,x+(axis==1?1:0),y+(axis==2?1:0),z+(axis==0?1:0));
            if (!positive) { int swap=b;b=d;d=swap; }
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
            Triangles.Add(a); Triangles.Add(c); Triangles.Add(d);
        }

        int AddCorner(WaxField f,int gx,int gy,int gz)
        {
            int x=gx-x0,y=gy-y0,z=gz-z0;
            int key=(z*CornerSide+y)*CornerSide+x;
            int stored=corners[key];
            if(stored!=0) return stored-1;
            int start=(z*HaloSide+y)*HaloSide+x, mask=0;
            bool partial=false,warm=false;
            bool natural=f.Dunes && gx>0 && gz>0 && gx<f.Width && gz<f.Depth;
            for(int i=0;i<8;i++)
            {
                int cell=start+ToSample[i];
                int value=density[cell];
                if(natural && !pristine && value!=f.InitialDensity(gx-1+(i&1),gy-1+((i>>1)&1),gz-1+(i>>2))) natural=false;
                samples[i]=value==0 ? (f.Dunes?f.EmptySample(gx-1+(i&1),gy-1+((i>>1)&1),gz-1+(i>>2)):-255) : value;
                if(samples[i]<0 && samples[i]>-255) partial=true;
                if(value==0) continue;
                mask|=1<<i;
                if(value<255) partial=true;
                if(heated && heat[cell]!=0) warm=true;
            }
            Shape shape=partial ? Solve(samples) : binary[mask];
            var p=shape.Offset;
            var vertex=new WaxPoint((gx+p.X)*WaxField.Cell,(gy-f.ZeroRow+p.Y)*WaxField.Cell,(gz+p.Z)*WaxField.Cell);
            if(natural && shape.Normal.Y>.35f)
            {
                // On a pristine crest use the slope of the cast surface. A clamped voxel gradient
                // otherwise makes a repeating square highlight each time the skin crosses a row.
                float skin=f.InitialSurfaceY(vertex.X,vertex.Z);
                if(Math.Abs(vertex.Y-skin)<WaxField.Cell)
                { vertex.Y=skin; shape.Normal=f.SurfaceNormal(gx,gz); }
            }
            Vertices.Add(vertex);
            Normals.Add(shape.Normal);
            Warmth.Add(warm?(byte)255:(byte)0);
            corners[key]=Vertices.Count;
            return Vertices.Count-1;
        }

        struct Shape { public WaxPoint Offset,Normal; }
        // When all occupied samples have full density, the original solution depends on eight sign bits alone.
        static Shape[] BinaryShapes()
        {
            var table=new Shape[256]; var values=new int[8];
            for(int mask=1;mask<255;mask++)
            {
                for(int i=0;i<8;i++) values[i]=(mask&(1<<i))!=0 ? 255 : -255;
                table[mask]=Solve(values);
            }
            return table;
        }
        static Shape Solve(int[] samples)
        {
            int intersections=0;
            WaxPoint sum=new WaxPoint(), gradient=new WaxPoint();
            for(int i=0;i<8;i++) for(int axis=0;axis<3;axis++)
            {
                int bit=1<<axis;
                if ((i&bit)!=0) continue;
                int a=samples[i], b=samples[i|bit], difference=a-b;
                if (axis==0) gradient.X+=difference;
                else if (axis==1) gradient.Y+=difference;
                else gradient.Z+=difference;
                if ((a<0)==(b<0)) continue;
                float t=(float)a/difference;
                sum.X+=(i&1)-0.5f+(axis==0?t:0);
                sum.Y+=((i>>1)&1)-0.5f+(axis==1?t:0);
                sum.Z+=((i>>2)&1)-0.5f+(axis==2?t:0);
                intersections++;
            }
            float length=gradient.Length;
            return new Shape { Offset=sum*(1f/intersections), Normal=length>0.0001f?gradient*(1/length):new WaxPoint(0,1,0) };
        }
    }
}
