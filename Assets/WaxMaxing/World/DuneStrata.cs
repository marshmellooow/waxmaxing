using System;

namespace WaxMaxing.World
{
    // Immutable geology, shared by harvesting, rendering and the sparse save baseline.
    internal sealed class DuneStrata
    {
        struct Column { public short Surface, Honey, Jade, Resin; public bool OldFloor; }
        readonly Column[] columns;
        readonly short[] lowest, highest;
        readonly int width, depth, sectors, seed;
        public readonly float WindX, WindZ;
        const float Units=256f/WaxField.Cell;
        const float NoiseScale=1f/16777215f;

        public DuneStrata(int width,int depth,int seed,byte[] oldWorkings=null)
        {
            this.width=width; this.depth=depth; this.seed=seed;
            sectors=(width+WaxField.Chunk-1)/WaxField.Chunk;
            columns=new Column[width*depth];
            lowest=new short[sectors*((depth+WaxField.Chunk-1)/WaxField.Chunk)];
            highest=new short[lowest.Length];
            float angle=(Noise(4,3,71)-.5f)*1.45f;
            WindX=(float)Math.Sin(angle); WindZ=(float)Math.Cos(angle);
            float spacing=16f+7f*Noise(5,7,87), phase=Noise(3,7,62);
            float cutAX=24+21*Noise(13,5,31),cutAZ=15+13*Noise(12,5,32);
            float cutBX=63+19*Noise(14,3,33),cutBZ=32+12*Noise(11,4,34);
            var broadGrid=new NoiseGrid(this,.035f,.035f,1);
            var warpGrid=new NoiseGrid(this,.044f,.035f,2);
            var foldGrid=new NoiseGrid(this,.051f,.039f,3);
            var lensGrid=new NoiseGrid(this,.067f,.049f,4);
            var deepGrid=new NoiseGrid(this,.028f,.038f,5);
            for(int z=0;z<depth;z++)
            {
                float pz=(z+.5f)*WaxField.Cell;
                float arrival=Smooth((pz-1.5f)/8.5f);
                float[] broadRow=broadGrid.Row(pz),warpRow=warpGrid.Row(pz);
                float[] fold=foldGrid.Row(pz),lens=lensGrid.Row(pz),deep=deepGrid.Row(pz);
                for(int x=0;x<width;x++)
                {
                    float px=(x+.5f)*WaxField.Cell;
                    float broad=broadRow[x], warp=warpRow[x];
                    float along=px*WindX+pz*WindZ;
                    float ridge=Wave(along/spacing+phase+warp*.69f+broad*.36f,.64f);
                    float shoulder=Wave(along/(spacing*.53f)+phase-broad*.68f,.59f);
                    float surface=arrival*(-1.42f+broad*1.9f+ridge*(1.7f+1.25f*warp)+shoulder*.33f);
                    float honey=surface-(2.05f+1.55f*fold[x]);
                    float jade=honey-(2.25f+2.05f*lens[x]);
                    float resin=jade-(3.15f+2.1f*deep[x]);
                    // Two wind-scoured hollows cut across the bedding and uncover its darker amber lip.
                    float scour=Math.Max(Hollow(px-cutAX,pz-cutAZ,14,8.4f),Hollow(px-cutBX,pz-cutBZ,18,9.6f));
                    surface-=scour*(surface-honey+.52f);
                    float relief=oldWorkings==null?1:ReliefAroundWorkings(x,z,oldWorkings);
                    if(relief<1)
                    {
                        surface*=relief;
                        honey=Lerp(-2.5f,honey,relief); jade=Lerp(-5f,jade,relief); resin=Lerp(-8f,resin,relief);
                    }
                    columns[z*width+x]=new Column { OldFloor=relief==0, Surface=Quantize(surface),Honey=Quantize(honey),
                        Jade=Quantize(jade),Resin=Quantize(resin) };
                }
            }
            SettleSlopes(1); SettleSlopes(-1);
            // Include one sample of neighbouring geology in every tile classification.
            for(int cz=0;cz*WaxField.Chunk<depth;cz++) for(int cx=0;cx<sectors;cx++)
            {
                int i=cz*sectors+cx; lowest[i]=short.MaxValue; highest[i]=short.MinValue;
                for(int z=Math.Max(0,cz*WaxField.Chunk-1);z<Math.Min(depth,(cz+1)*WaxField.Chunk+1);z++)
                for(int x=Math.Max(0,cx*WaxField.Chunk-1);x<Math.Min(width,(cx+1)*WaxField.Chunk+1);x++)
                {
                    short h=columns[z*width+x].Surface;
                    if(h<lowest[i]) lowest[i]=h;
                    if(h>highest[i]) highest[i]=h;
                }
            }
        }
        // Cuttings and their supporting ground stay at their original world coordinates.
        // Feather the new land down to those sectors over four metres.
        float ReliefAroundWorkings(int x,int z,byte[] mask)
        {
            const int size=WaxField.Chunk;
            int cx=x/size,cz=z/size,rows=(depth+size-1)/size;
            float nearest=size;
            for(int j=Math.Max(0,cz-1);j<=Math.Min(rows-1,cz+1);j++)
            for(int i=Math.Max(0,cx-1);i<=Math.Min(sectors-1,cx+1);i++)
            {
                if(mask[j*sectors+i]==0) continue;
                float dx=Math.Max(0,Math.Max(i*size-x-.5f,x+.5f-(i+1)*size));
                float dz=Math.Max(0,Math.Max(j*size-z-.5f,z+.5f-(j+1)*size));
                nearest=Math.Min(nearest,(float)Math.Sqrt(dx*dx+dz*dz));
            }
            return Smooth(nearest/size);
        }
        // A loose crest slumps down toward the nearest lower bed. Opposing sweeps bound
        // both axial and diagonal grades without displacing the buried solid strata.
        void SettleSlopes(int step)
        {
            const int sideRise=191,diagonalRise=270;
            int first=step>0?0:columns.Length-1;
            for(int i=first;(uint)i<(uint)columns.Length;i+=step)
            {
                int x=i%width,prevRow=i-step*width;
                bool back=(uint)(x-step)<(uint)width,front=(uint)(x+step)<(uint)width;
                int h=columns[i].Surface;
                if(back) h=Math.Min(h,columns[i-step].Surface+sideRise);
                if((uint)prevRow<(uint)columns.Length)
                {
                    h=Math.Min(h,columns[prevRow].Surface+sideRise);
                    if(back) h=Math.Min(h,columns[prevRow-step].Surface+diagonalRise);
                    if(front) h=Math.Min(h,columns[prevRow+step].Surface+diagonalRise);
                }
                if(!columns[i].OldFloor) columns[i].Surface=(short)h;
            }
        }
        static short Quantize(float height) { return (short)Math.Round(height*Units); }
        float Hollow(float x,float z,float length,float breadth)
        {
            float along=(x*WindX+z*WindZ)/length;
            float across=(x*WindZ-z*WindX)/breadth+along*along*.30f;
            return Smooth(1-along*along-across*across);
        }
        static float Lerp(float a,float b,float t) { return a+(b-a)*t; }
        static float Smooth(float t)
        {
            if(t<=0) return 0;
            if(t>=1) return 1;
            return t*t*(3-2*t);
        }
        static float Wave(float t,float crest)
        {
            t-=(float)Math.Floor(t);
            return Smooth(t<crest?t/crest:(1-t)/(1-crest));
        }
        uint Hash(int x,int z,int channel)
        {
            unchecked
            {
                uint n=(uint)seed^((uint)x*0x9e3779b1u)^((uint)z*0x85ebca77u)^((uint)channel*0xc2b2ae3du);
                n^=n>>16; n*=0x7feb352du; n^=n>>15; n*=0x846ca68bu;
                return n^(n>>16);
            }
        }
        float Noise(int x,int z,int channel) { return (Hash(x,z,channel)>>8)*NoiseScale; }

        // All columns at the same x share the horizontal interpolation on each coarse row.
        // Keep the unscaled values until after the second interpolation to preserve rounding.
        sealed class NoiseGrid
        {
            readonly float[] lines,row;
            readonly float stepZ;

            public NoiseGrid(DuneStrata source,float stepX,float stepZ,int channel)
            {
                this.stepZ=stepZ;
                int width=source.width, count=(int)((source.depth-.5f)*WaxField.Cell*stepZ)+2;
                lines=new float[width*count];
                row=new float[width];
                for(int x=0;x<width;x++)
                {
                    float gx=(x+.5f)*WaxField.Cell*stepX;
                    int ix=(int)gx;
                    float tx=Smooth(gx-ix);
                    for(int z=0;z<count;z++)
                        lines[z*width+x]=Lerp(source.Hash(ix,z,channel)>>8,source.Hash(ix+1,z,channel)>>8,tx);
                }
            }

            public float[] Row(float pz)
            {
                float gz=pz*stepZ;
                int iz=(int)gz;
                float tz=Smooth(gz-iz);
                for(int x=0,i=iz*row.Length;x<row.Length;x++,i++)
                    row[x]=Lerp(lines[i],lines[i+row.Length],tz)*NoiseScale;
                return row;
            }
        }
        // Coordinates are relative to the workshop deck. Each sample lives at its voxel centre.
        public int SignedFill(int x,int relativeY,int z)
        {
            Column column=columns[z*width+x];
            if(column.OldFloor && relativeY==-1) return 255;
            return column.Surface-(relativeY*256+128);
        }
        // A sample exactly on the surface has zero fill.
        static int TopRow(short surface) { return (surface-129)>>8; }
        public int TopRow(int x,int z) { return TopRow(columns[z*width+x].Surface); }
        public int LowestTopRow()
        {
            short min=short.MaxValue;
            foreach(short surface in lowest) if(surface<min) min=surface;
            return TopRow(min);
        }
        public WaxPoint SurfaceNormal(int gx,int gz)
        {
            int a=(gz-1)*width+gx-1,b=a+width;
            float dx=(columns[a+1].Surface-columns[a].Surface+columns[b+1].Surface-columns[b].Surface)/512f;
            float dz=(columns[b].Surface-columns[a].Surface+columns[b+1].Surface-columns[a+1].Surface)/512f;
            WaxPoint normal=new WaxPoint(-dx,1,-dz);
            return normal*(1/normal.Length);
        }
        public int MaterialAt(int x,int relativeY,int z)
        {
            Column c=columns[z*width+x]; int h=relativeY*256+128;
            return h<c.Resin?3:h<c.Jade?2:h<c.Honey?1:0;
        }
        public float SurfaceY(float x,float z)
        {
            float gx=Math.Max(0,Math.Min(width-1,x/WaxField.Cell-.5f));
            float gz=Math.Max(0,Math.Min(depth-1,z/WaxField.Cell-.5f));
            int ix=(int)gx, iz=(int)gz, nx=Math.Min(width-1,ix+1), nz=Math.Min(depth-1,iz+1);
            return Lerp(Lerp(columns[iz*width+ix].Surface,columns[iz*width+nx].Surface,gx-ix),
                Lerp(columns[nz*width+ix].Surface,columns[nz*width+nx].Surface,gx-ix),gz-iz)/Units;
        }
        public WaxPoint LayersAt(float x,float z)
        {
            int ix=Math.Max(0,Math.Min(width-1,(int)(x/WaxField.Cell)));
            int iz=Math.Max(0,Math.Min(depth-1,(int)(z/WaxField.Cell)));
            Column c=columns[iz*width+ix];
            return new WaxPoint(c.Honey/Units,c.Jade/Units,c.Resin/Units);
        }
        public int SectorShape(int cx,int cz,int relativeBottom,int relativeTop)
        {
            int i=cz*sectors+cx;
            if(lowest[i]>=relativeTop*256+384) return 1;
            if(highest[i]<relativeBottom*256-128) return -1;
            return 0;
        }
    }
}
