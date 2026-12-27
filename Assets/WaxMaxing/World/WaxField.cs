using System;
using System.Collections.Generic;
using System.IO;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public enum WaxCutStatus { Miss, Full, TooHard, Warmed, Cut }

    public sealed class WaxCutResult
    {
        public WaxCutStatus Status;
        public int MilliWu, Material;
        public bool Sunburst;
        public float X, Y, Z;
        public byte[] Delta;
        // A detached plate is already included in MilliWu and Delta. Each entry
        // records a linear cell index and its old eight-bit density for the effect.
        public int[] Fracture;
    }

    public struct WaxPoint
    {
        public float X, Y, Z;
        public WaxPoint(float x, float y, float z) { X = x; Y = y; Z = z; }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public static WaxPoint operator +(WaxPoint a, WaxPoint b) { return new WaxPoint(a.X+b.X, a.Y+b.Y, a.Z+b.Z); }
        public static WaxPoint operator -(WaxPoint a, WaxPoint b) { return new WaxPoint(a.X-b.X, a.Y-b.Y, a.Z-b.Z); }
        public static WaxPoint operator *(WaxPoint a, float t) { return new WaxPoint(a.X*t, a.Y*t, a.Z*t); }
        public static WaxPoint Cross(WaxPoint a, WaxPoint b) { return new WaxPoint(a.Y*b.Z-a.Z*b.Y, a.Z*b.X-a.X*b.Z, a.X*b.Y-a.Y*b.X); }
    }

    public sealed partial class WaxField
    {
        public const float Cell = 0.25f;
        public const int Chunk = 16;
        public const int DuneWidth=400, DuneHeight=80, DuneDepth=240;
        public const int ClassicDepth=200,ClassicHeight=48;
        const int SnapshotMagic = 0x31534d57, DeltaMagic = 0x31444d57;
        const int DuneSnapshotMagic=0x32534d57, DuneDeltaMagic=0x32444d57;
        const int RegradedMagic=0x33534d57;
        const int SectorCount=(DuneWidth/Chunk)*(DuneDepth/Chunk);
        readonly byte[] oldWorkings;
        public bool KeepsClassicFinds { get {return oldWorkings!=null;} }
        public readonly int Width, Height, Depth, Seed, ZeroRow;
        readonly DuneStrata geology;
        public bool Dunes { get { return geology!=null; } }
        public static int DuneSeed(int entropy) { return unchecked((int)0xd6000000)|(entropy&0xffffff); }
        public static int ExpeditionSeed(int entropy) { return unchecked((int)0xd7000000)|(entropy&0xffffff); }
        public static bool IsDuneSeed(int seed) { return (unchecked((uint)seed)>>24)==0xd6 || MotorPlot.IsExpedition(seed); }
        public int LayoutSeed { get { return Dunes && !KeepsClassicFinds && MotorPlot.IsExpedition(Seed)?Seed:0; } }
        public int Revision { get; private set; }
        public int ChunksX { get { return (Width+Chunk-1)/Chunk; } }
        public int ChunksY { get { return (Height+Chunk-1)/Chunk; } }
        public int ChunksZ { get { return (Depth+Chunk-1)/Chunk; } }
        // Mesh dependencies include the one-cell halo used by shared surface vertices.
        public event Action<int> ChunkDirty;
        public event Action<byte[]> DeltaCommitted;
        partial void InvalidateProspect(int x,int z);
        readonly byte[] density;
        readonly Dictionary<int,int> revisions = new Dictionary<int,int>();
        readonly Dictionary<int,float> hotUntil = new Dictionary<int,float>();
        // Only density is cached. Heat also changes between cuts, and the snapshot
        // header, revision numbers and timer table always reflect the current tick.
        byte[][] packedChunks;
        byte[] runBuffer;
        int packedBytes;
        List<int> sortedChunks;
        float heatClock;

        public WaxField(int cellsX=48, int cellsY=16, int cellsZ=32, int seed=1)
            :this(cellsX,cellsY,cellsZ,seed,cellsX==DuneWidth && cellsY==DuneHeight && cellsZ==DuneDepth && IsDuneSeed(seed)) {}
        WaxField(int cellsX,int cellsY,int cellsZ,int seed,bool dunes,byte[] oldWorkings=null)
        {
            if (cellsX<1 || cellsY<1 || cellsZ<1 || cellsX>512 || cellsY>128 || cellsZ>512 ||
                (long)cellsX*cellsY*cellsZ>8388608) throw new ArgumentOutOfRangeException("cellsX", "Invalid wax dimensions");
            Width=cellsX; Height=cellsY; Depth=cellsZ; Seed=seed; ZeroRow=dunes?64:Height;
            this.oldWorkings=oldWorkings;
            density=new byte[cellsX*cellsY*cellsZ];
            int solidRows=Height;
            if(dunes)
            {
                if(cellsX!=DuneWidth || cellsY!=DuneHeight || cellsZ!=DuneDepth || (!KeepsClassicFinds && !IsDuneSeed(seed)))
                    throw new InvalidDataException("Invalid dune layout");
                geology=new DuneStrata(Width,Depth,Seed,oldWorkings);
                solidRows=Math.Max(0,Math.Min(Height,ZeroRow+geology.LowestTopRow()));
            }
            // Every slice starts with the same solid rows below the lowest surface.
            int solidBytes=solidRows*Width;
            for(int i=0;i<solidBytes;i++) density[i]=255;
            for(int z=0;z<Depth;z++)
            {
                int start=Index(0,0,z);
                if(z>0) Buffer.BlockCopy(density,0,density,start,solidBytes);
                if(!dunes) continue;
                // Signed fill drops by 256 per row. Only the top cell can be partial.
                for(int x=0;x<Width;x++)
                {
                    int top=ZeroRow+geology.TopRow(x,z);
                    int end=Index(x,Math.Min(top,Height),z);
                    for(int i=start+solidBytes+x;i<end;i+=Width) density[i]=255;
                    if((uint)top<(uint)Height) density[end]=InitialDensity(x,top,z);
                }
            }
        }

        public WaxField UpgradeClassicBasin(IEnumerable<PadState> pads)
        {
            if(Dunes || Width!=DuneWidth || Height!=ClassicHeight || Depth!=ClassicDepth) return this;
            var protectedGround=new byte[SectorCount];
            foreach(int chunk in revisions.Keys)
                protectedGround[chunk/(ChunksX*ChunksY)*ChunksX+chunk%ChunksX]=1;
            foreach(var pad in pads)
            {
                if(!pad.Placed) continue;
                int x=Math.Max(0,Math.Min(Width-1,(int)Math.Floor(pad.Xcm/(100f*Cell))));
                int z=Math.Max(0,Math.Min(Depth-1,(int)Math.Floor(pad.Zcm/(100f*Cell))));
                protectedGround[z/Chunk*ChunksX+x/Chunk]=1;
            }
            // Survey percentages use the original mass of the three launch zones.
            for(int z=76/Chunk;z<=(124-1)/Chunk;z++)
            for(int x=0;x<=(56-1)/Chunk;x++) protectedGround[z*ChunksX+x]=1;
            var upgraded=new WaxField(DuneWidth,DuneHeight,DuneDepth,Seed,true,protectedGround);
            int rowOffset=upgraded.ZeroRow-ZeroRow;
            foreach(var pair in revisions)
            {
                int x,y,z,nx,ny,nz;
                BoundsOfChunk(pair.Key,out x,out y,out z,out nx,out ny,out nz);
                for(int dz=0;dz<nz;dz++) for(int dy=0;dy<ny;dy++)
                    Buffer.BlockCopy(density,Index(x,y+dy,z+dz),upgraded.density,upgraded.Index(x,y+dy+rowOffset,z+dz),nx);
                upgraded.revisions[upgraded.ChunkId(x/Chunk,(y+rowOffset)/Chunk,z/Chunk)]=pair.Value;
            }
            foreach(var hot in hotUntil)
            {
                int x,y,z; Coordinates(hot.Key,out x,out y,out z);
                upgraded.hotUntil.Add(upgraded.Index(x,y+rowOffset,z),hot.Value-heatClock);
            }
            upgraded.Revision=Revision;
            return upgraded;
        }

        // Row ZeroRow begins at the height of the workshop deck.
        int Index(int x,int y,int z) { return (z*Height+y)*Width+x; }
        void Coordinates(int id,out int x,out int y,out int z)
        {
            x=id%Width; y=id/Width%Height; z=id/(Width*Height);
        }
        public byte GetDensity(int x,int y,int z)
        {
            return (uint)x<(uint)Width && (uint)y<(uint)Height && (uint)z<(uint)Depth ? density[Index(x,y,z)] : (byte)0;
        }
        public float InitialSurfaceY(float x,float z) { return Dunes?geology.SurfaceY(x,z):0; }
        public byte InitialDensity(int x,int y,int z)
        {
            if((uint)x>=(uint)Width || (uint)y>=(uint)Height || (uint)z>=(uint)Depth) return 0;
            return Dunes?(byte)Math.Max(0,Math.Min(255,geology.SignedFill(x,y-ZeroRow,z))):(byte)255;
        }
        internal int EmptySample(int x,int y,int z)
        {
            if((uint)x>=(uint)Width || (uint)y>=(uint)Height || (uint)z>=(uint)Depth) return -255;
            int distance=geology.SignedFill(x,y-ZeroRow,z);
            return distance>0?-255:Math.Max(-255,Math.Min(-1,distance));
        }
        internal int InitialSector(int cx,int cz,int y0,int y1)
        { return Dunes?geology.SectorShape(cx,cz,y0-ZeroRow,y1-ZeroRow):1; }
        internal WaxPoint LayersAt(float x,float z) { return geology.LayersAt(x,z); }
        internal WaxPoint SurfaceNormal(int gx,int gz) { return geology.SurfaceNormal(gx,gz); }
        internal WaxPoint Wind { get { return Dunes?new WaxPoint(geology.WindX,0,geology.WindZ):new WaxPoint(); } }
        // A mesh samples the chunk and its one-cell border, including zero density outside the field.
        internal bool CopyMeshSamples(int x0,int y0,int z0,byte[] values,byte[] warmth)
        {
            const int side=Chunk+2;
            int startX=Math.Max(0,x0-1),endX=Math.Min(Width,x0+Chunk+1);
            int endY=Math.Min(Height,y0+Chunk+1),endZ=Math.Min(Depth,z0+Chunk+1);
            Array.Clear(values,0,values.Length);
            for(int z=Math.Max(0,z0-1);z<endZ;z++)
            for(int y=Math.Max(0,y0-1);y<endY;y++)
            {
                int target=((z-z0+1)*side+y-y0+1)*side+startX-x0+1;
                Buffer.BlockCopy(density,Index(startX,y,z),values,target,endX-startX);
            }
            if(hotUntil.Count==0) return false;
            Array.Clear(warmth,0,warmth.Length);
            bool active=false;
            foreach(var cell in hotUntil.Keys)
            {
                int x,y,z; Coordinates(cell,out x,out y,out z);
                x+=1-x0; y+=1-y0; z+=1-z0;
                if((uint)x>=side || (uint)y>=side || (uint)z>=side) continue;
                warmth[(z*side+y)*side+x]=255; active=true;
            }
            return active;
        }
        public int MaterialAt(int cellY)
        {
            int below=ZeroRow-1-cellY;
            return below>=32 ? 3 : below>=20 ? 2 : below>=10 ? 1 : 0;
        }
        public int MaterialAt(int x,int y,int z)
        { return Dunes?geology.MaterialAt(x,y-ZeroRow,z):MaterialAt(y); }
        public int ChunkId(int cx,int cy,int cz) { return (cz*ChunksY+cy)*ChunksX+cx; }
        public int ChunkRevision(int chunk)
        {
            int revision;
            return revisions.TryGetValue(chunk,out revision) ? revision : 0;
        }
        static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }

        struct Tool
        {
            public readonly float HalfWidth, HalfHeight, Reach;
            public readonly int Class;
            public Tool(float width,float height,float reach,int hardness)
            { HalfWidth=width; HalfHeight=height; Reach=reach; Class=hardness; }
        }
        static readonly Tool[] Tools={
            new Tool(0.10f,0,3,0), new Tool(0.23f,0,3.15f,0),
            new Tool(0.48f,0.10f,3.35f,0), new Tool(0.18f,0.12f,3.25f,0),
            new Tool(0.54f,0.16f,3.5f,2), new Tool(0.68f,0.25f,4.25f,2)
        };

        struct Hit { public int Id; public WaxPoint Point; }
        // Exact traversal to the first occupied voxel, including rays which enter from outside.
        bool Ray(WaxPoint origin, WaxPoint direction, float reach, Func<WaxPoint,WaxPoint,float,float> clearDistance, out Hit hit)
        {
            hit=new Hit();
            if(clearDistance!=null) reach=Math.Min(reach,clearDistance(origin,direction,reach));
            if(!(reach>0)) return false;
            float near=0, far=reach;
            if (!Clip(origin.X,direction.X,0,Width*Cell,ref near,ref far) ||
                !Clip(origin.Y,direction.Y,-ZeroRow*Cell,(Height-ZeroRow)*Cell,ref near,ref far) ||
                !Clip(origin.Z,direction.Z,0,Depth*Cell,ref near,ref far)) return false;
            var start=origin+direction*(near+0.00001f);
            int x=(int)Math.Floor(start.X/Cell), y=(int)Math.Floor(start.Y/Cell)+ZeroRow, z=(int)Math.Floor(start.Z/Cell);
            int sx=Math.Sign(direction.X), sy=Math.Sign(direction.Y), sz=Math.Sign(direction.Z);
            float tx=Boundary(origin.X,direction.X,x,sx), ty=Boundary(origin.Y,direction.Y,y-ZeroRow,sy), tz=Boundary(origin.Z,direction.Z,z,sz);
            float ax=sx==0 ? float.PositiveInfinity : Cell/Math.Abs(direction.X);
            float ay=sy==0 ? float.PositiveInfinity : Cell/Math.Abs(direction.Y);
            float az=sz==0 ? float.PositiveInfinity : Cell/Math.Abs(direction.Z);
            while (near<=far && (uint)x<(uint)Width && (uint)y<(uint)Height && (uint)z<(uint)Depth)
            {
                int id=Index(x,y,z);
                float next=Math.Min(tx,Math.Min(ty,tz));
                int top=Dunes?ZeroRow+geology.TopRow(x,z):-2;
                if((y==top || y==top+1) && density[Index(x,top,z)]==InitialDensity(x,top,z))
                {
                    // The pristine smooth surface can cross a voxel edge by half a cell.
                    // Intersect it inside this ray interval and charge the column's actual top sample.
                    var enter=origin+direction*near;
                    float t1=Math.Min(far,next);
                    var leave=origin+direction*t1;
                    float a=enter.Y-geology.SurfaceY(enter.X,enter.Z),b=leave.Y-geology.SurfaceY(leave.X,leave.Z);
                    if(a<=0 || b<=0)
                    {
                        hit.Id=Index(x,top,z);
                        hit.Point=a<=0?enter:origin+direction*(near+(t1-near)*a/(a-b));
                        return true;
                    }
                }
                else if (density[id]!=0)
                {
                    hit.Id=id; hit.Point=origin+direction*near;
                    return true;
                }
                near=next;
                if (tx<=near) { x+=sx; tx+=ax; }
                if (ty<=near) { y+=sy; ty+=ay; }
                if (tz<=near) { z+=sz; tz+=az; }
            }
            return false;
        }
        static bool Clip(float o,float d,float lo,float hi,ref float near,ref float far)
        {
            if (Math.Abs(d)<1e-8f) return o>=lo && o<hi;
            float a=(lo-o)/d, b=(hi-o)/d;
            near=Math.Max(near,Math.Min(a,b)); far=Math.Min(far,Math.Max(a,b));
            return near<=far;
        }
        static float Boundary(float o,float d,int cell,int step)
        { return step==0 ? float.PositiveInfinity : ((cell+(step>0?1:0))*Cell-o)/d; }

        // The sight uses the same voxel traversal and machine occlusion as the host.
        // No physics-mesh lag, allocations, heat mutations or speculative credits.
        public bool Probe(WaxPoint eye,WaxPoint dir,int toolId,int hardness,float reachBonus,
            Func<WaxPoint,WaxPoint,float,float> clearDistance,out WaxPoint contact,out int material,out bool workable,out float heat)
        {
            contact=new WaxPoint(); material=-1; workable=false; heat=0;
            float length=dir.Length;
            if((uint)toolId>=Tools.Length || !Finite(length) || length<.0001f || !Finite(eye.X) ||
                !Finite(eye.Y) || !Finite(eye.Z) || !Finite(reachBonus)) return false;
            var tool=Tools[toolId]; Hit hit;
            if(!Ray(eye,dir*(1/length),tool.Reach+Math.Max(0,Math.Min(.6f,reachBonus)),clearDistance,out hit)) return false;
            int x,y,z;
            Coordinates(hit.Id,out x,out y,out z);
            material=MaterialAt(x,y,z);
            contact=hit.Point;
            workable=toolId==3?material==1:CanCut(hit.Id,material,Math.Max(tool.Class,Math.Min(3,hardness)));
            float until;
            if(hotUntil.TryGetValue(hit.Id,out until)) heat=Math.Max(0,until-heatClock);
            return true;
        }

        public WaxCutResult Cut(float ox,float oy,float oz,float dx,float dy,float dz,int toolId,int budgetMilliWu,
            int hardnessClass=0,float maxReach=float.PositiveInfinity,Func<WaxPoint,WaxPoint,float,float> clearDistance=null,float widthScale=1f,
            BladeProfile blade=default(BladeProfile),float reachBonus=0,bool sweep=false,bool roll=false,int cargoSpace=0,bool sunburst=false)
        {
            var result=new WaxCutResult();
            if ((uint)toolId>=Tools.Length || !(maxReach>0) || !Finite(ox)||!Finite(oy)||!Finite(oz)||!Finite(dx)||!Finite(dy)||!Finite(dz)) return result;
            var origin=new WaxPoint(ox,oy,oz);
            var dir=new WaxPoint(dx,dy,dz);
            float length=dir.Length;
            if (!Finite(length) || length<0.0001f) return result;
            dir=dir*(1/length);
            Tool tool=Tools[toolId];
            float reach=Math.Min(tool.Reach+(Finite(reachBonus)?Math.Max(0,Math.Min(.6f,reachBonus)):0),maxReach);
            int allowed=Math.Max(tool.Class,Math.Max(0,Math.Min(3,hardnessClass)));
            if(!sweep && toolId<=1 && !blade.IsEmpty)
                return CutBlade(origin,dir,blade,reach,allowed,budgetMilliWu,clearDistance,cargoSpace,sunburst);
            Hit centre;
            if (!Ray(origin,dir,reach,clearDistance,out centre)) return result;
            int cx,cy,cz;
            Coordinates(centre.Id,out cx,out cy,out cz);
            result.Material=MaterialAt(cx,cy,cz);
            result.X=centre.Point.X; result.Y=centre.Point.Y; result.Z=centre.Point.Z;
            if (budgetMilliWu<=0 && toolId!=3) { result.Status=WaxCutStatus.Full; return result; }
            if (toolId!=3 && !CanCut(centre.Id,result.Material,allowed)) { result.Status=WaxCutStatus.TooHard; return result; }
            var hits=new List<int>(24) { centre.Id };
            WaxPoint side=WaxPoint.Cross(new WaxPoint(0,1,0),dir);
            side=side.Length<0.001f ? new WaxPoint(1,0,0) : side*(1/side.Length);
            WaxPoint up=WaxPoint.Cross(dir,side);
            float halfWidth=tool.HalfWidth*(Finite(widthScale)?Math.Max(1f,Math.Min(2f,widthScale)):1f);
            int steps=(int)Math.Ceiling(halfWidth/Cell);
            // At full drive a narrow three-row contact cannot supply the tool.
            // Sample a second pair of rows, still through the original work ray.
            int bands=tool.HalfHeight==0?0:budgetMilliWu>=20*byte.MaxValue?2:1;
            if(sunburst && !sweep && toolId!=3)
                SunRays(result,hits,origin,dir,side,up,reach,allowed,budgetMilliWu,clearDistance);
            else if(sweep)
            {
                // Rake a curved ribbon, sampling from the centre out. The far edge curls
                // toward the player. Each tooth must see real wax from the original eye.
                float radius=(.76f+tool.HalfWidth*.97f)*Math.Min(1.7f,Math.Max(1f,Finite(widthScale)?widthScale:1f));
                if(roll) radius*=1.22f;
                int teeth=(int)Math.Ceiling(radius/(Cell*.62f));
                int rows=toolId==3?5:Math.Max(2,Math.Min(7,(int)Math.Ceiling(budgetMilliWu/(radius*1880f))));
                if(roll) rows=Math.Min(9,rows+2);
                float last=(rows-1)*.5f;
                for(int j=0;j<=2*teeth;j++)
                {
                    float u=((j+1)/2)*(j%2==0?1f:-1f)/teeth;
                    for(int row=0;row<rows;row++)
                    {
                        float lift=(row-last)*.21f*(1-.38f*u*u)-.28f*u*u;
                        var offset=side*(u*radius)+up*lift;
                        var to=centre.Point+offset+dir*.035f-origin;
                        float distance=to.Length;
                        Hit h;
                        if(distance<.001f || !Ray(origin,to*(1/distance),reach,clearDistance,out h) ||
                            hits.Contains(h.Id) || (h.Point-centre.Point-offset).Length>.62f) continue;
                        int x,y,z;
                        Coordinates(h.Id,out x,out y,out z);
                        if(MaterialAt(x,y,z)==result.Material && (toolId==3 || CanCut(h.Id,result.Material,allowed)))
                            hits.Add(h.Id);
                    }
                }
            }
            else for (int r=-bands; r<=bands; r++)
            for (int c=-steps;c<=steps;c++)
            {
                if (r==0 && c==0) continue;
                WaxPoint offset=side*(c*halfWidth/steps)+up*(r*tool.HalfHeight);
                WaxPoint to=centre.Point+dir*(Cell*0.10f)+offset-origin;
                float rayLength=to.Length;
                Hit h;
                if (rayLength<0.0001f || !Ray(origin,to*(1/rayLength),reach,clearDistance,out h) || hits.Contains(h.Id)) continue;
                // Recast each blade sample from the actual eye to prevent reaching through a wall.
                if ((h.Point-centre.Point-offset).Length>Cell*1.75f) continue;
                int x,y,z;
                Coordinates(h.Id,out x,out y,out z);
                if (MaterialAt(x,y,z)==result.Material && (toolId==3 || CanCut(h.Id,result.Material,allowed))) hits.Add(h.Id);
            }
            if (toolId==3)
            {
                List<int> heated=new List<int>(hits.Count);
                foreach (int id in hits)
                {
                    if (!hotUntil.ContainsKey(id) && hotUntil.Count>=512) continue;
                    hotUntil[id]=heatClock+18;
                    heated.Add(id);
                }
                if (heated.Count==0) return result;
                result.Status=WaxCutStatus.Warmed;
                result.Delta=Commit(heated);
                return result;
            }
            return RemoveWax(result,hits,budgetMilliWu,allowed,cargoSpace);
        }

        // The last golden contact opens six petals outwards from a real hit.
        // Every tooth must be visible to the eye and share its material.
        void SunRays(WaxCutResult result,List<int> hits,WaxPoint eye,WaxPoint aim,WaxPoint right,WaxPoint up,
            float reach,int hardness,int budget,Func<WaxPoint,WaxPoint,float,float> clearDistance)
        {
            result.Sunburst=true;
            int limit=Math.Min(110,Math.Max(7,(int)Math.Ceiling(budget/218.0)));
            int rings=Math.Min(8,Math.Max(3,(int)Math.Ceiling(Math.Sqrt(limit*.55))));
            var pivot=new WaxPoint(result.X,result.Y,result.Z);
            // First trace each spoke. Fill flanks on larger tools only, so the
            // starter leaves a recognizable star instead of a circular dent.
            for(int flank=0;flank<3 && hits.Count<limit;flank++)
            for(int step=1;step<=rings && hits.Count<limit;step++)
            {
                if(flank>0 && step==rings) continue;
                for(int i=0;i<6 && hits.Count<limit;i++)
                {
                    double angle=(i*60+step*3.1)*Math.PI/180;
                    float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
                    float offset=flank==0?0:flank==1?Cell*.91f:-Cell*.91f;
                    var target=pivot+(right*c+up*s)*(step*Cell*.92f)+(up*c-right*s)*offset;
                    var to=target+aim*.023f-eye;
                    float length=to.Length;
                    Hit h;
                    if(length<.001f || !Ray(eye,to*(1/length),reach,clearDistance,out h) ||
                        (h.Point-target).Length>.65f || hits.Contains(h.Id)) continue;
                    int x,y,z;
                    Coordinates(h.Id,out x,out y,out z);
                    if(MaterialAt(x,y,z)==result.Material && CanCut(h.Id,result.Material,hardness)) hits.Add(h.Id);
                }
            }
        }

        WaxCutResult CutBlade(WaxPoint eye,WaxPoint aim,BladeProfile blade,float reach,int hardness,int budget,
            Func<WaxPoint,WaxPoint,float,float> clearDistance,int cargoSpace,bool sunburst)
        {
            var result=new WaxCutResult();
            var right=WaxPoint.Cross(new WaxPoint(0,1,0),aim);
            right=right.Length<.001f?new WaxPoint(1,0,0):right*(1/right.Length);
            var up=WaxPoint.Cross(aim,right);
            Hit touch;
            WaxPoint pivot;
            if(Ray(eye,aim,reach,clearDistance,out touch)) pivot=touch.Point;
            else
            {
                // A fork can straddle open air. Find an anchor under an actual tooth.
                float nearest=reach+1;
                pivot=new WaxPoint();
                for(int row=0;row<BladeProfile.Rows;row++)
                for(int x=0;x<BladeProfile.Columns;x++)
                {
                    if(!blade.Has(x,row)) continue;
                    var offset=right*((x-3)*Cell)+up*((row-1)*Cell);
                    Hit edge;
                    if(!Ray(eye+offset,aim,reach,null,out edge)) continue;
                    float distance=(edge.Point-offset-eye).Length;
                    if(distance>=nearest) continue;
                    nearest=distance; touch=edge; pivot=edge.Point-offset;
                }
                if(nearest>reach) return result;
            }

            // Lay the blade flat against the material so looking across a slope keeps its imprint readable.
            int cx,cy,cz;
            Coordinates(touch.Id,out cx,out cy,out cz);
            var normal=new WaxPoint(GetDensity(cx-1,cy,cz)-GetDensity(cx+1,cy,cz),
                GetDensity(cx,cy-1,cz)-GetDensity(cx,cy+1,cz),GetDensity(cx,cy,cz-1)-GetDensity(cx,cy,cz+1));
            if(Dunes && cy==ZeroRow+geology.TopRow(cx,cz) && density[touch.Id]==InitialDensity(cx,cy,cz) &&
                cx>0 && cx<Width-1 && cz>0 && cz<Depth-1)
                normal=geology.SurfaceNormal(cx,cz);
            if(normal.Length>.001f)
            {
                normal=normal*(1/normal.Length);
                var tangent=WaxPoint.Cross(normal,WaxPoint.Cross(right,normal));
                if(tangent.Length>.1f)
                {
                    right=tangent*(1/tangent.Length);
                    up=WaxPoint.Cross(right,normal);
                }
            }
            var hits=new List<int>(blade.CellCount);
            var contact=new WaxPoint();
            for(int row=0;row<BladeProfile.Rows;row++)
            for(int x=0;x<BladeProfile.Columns;x++)
            {
                if(!blade.Has(x,row)) continue;
                var target=pivot+right*((x-3)*Cell)+up*((row-1)*Cell);
                var to=target+aim*(Cell*.03f)-eye;
                float length=to.Length;
                Hit hit;
                if(length<.001f || !Ray(eye,to*(1/length),reach,clearDistance,out hit) ||
                    (hit.Point-target).Length>Cell*2.5f || hits.Contains(hit.Id)) continue;
                int gx,gy,gz;
                Coordinates(hit.Id,out gx,out gy,out gz);
                int material=MaterialAt(gx,gy,gz);
                if(hits.Count==0)
                {
                    result.X=hit.Point.X; result.Y=hit.Point.Y; result.Z=hit.Point.Z; result.Material=material;
                    if(budget<=0) { result.Status=WaxCutStatus.Full; return result; }
                    if(!CanCut(hit.Id,material,hardness)) { result.Status=WaxCutStatus.TooHard; continue; }
                }
                if(material==result.Material && CanCut(hit.Id,material,hardness))
                {
                    hits.Add(hit.Id);
                    contact+=hit.Point;
                }
            }
            if(hits.Count==0) return result;
            contact=contact*(1f/hits.Count);
            result.X=contact.X; result.Y=contact.Y; result.Z=contact.Z;
            if(sunburst) SunRays(result,hits,eye,aim,right,up,reach,hardness,budget,clearDistance);
            return RemoveWax(result,hits,budget,hardness,cargoSpace);
        }

        WaxCutResult RemoveWax(WaxCutResult result,List<int> hits,int budgetMilliWu,int hardness,int cargoSpace)
        {
            int remaining=budgetMilliWu;
            var changed=new List<int>(hits.Count);
            while (remaining>0 && hits.Count>0)
            {
                int share=Math.Max(1,remaining/hits.Count);
                for (int i=hits.Count-1;i>=0 && remaining>0;i--)
                {
                    int id=hits[i], take=Math.Min(remaining,Math.Min(share,density[id]));
                    density[id]-=(byte)take;
                    remaining-=take;
                    if (!changed.Contains(id)) changed.Add(id);
                    if (density[id]==0) { hotUntil.Remove(id); hits.RemoveAt(i); }
                }
            }
            result.MilliWu=budgetMilliWu-remaining;
            if(cargoSpace>result.MilliWu && changed.Count<512)
                BreakLip(result,changed,hardness,cargoSpace-result.MilliWu);
            result.Status=WaxCutStatus.Cut;
            result.Delta=Commit(changed);
            return result;
        }

        public const int PlateLimit=CutLimits.PlateCells;
        readonly int[] lip=new int[PlateLimit];
        // Only look next to newly emptied samples. A whole overhang must be
        // unsupported, of one cuttable wax, and fit in the remaining bag.
        // The small search bound is independent of the size of the quarry.
        void BreakLip(WaxCutResult result,List<int> changed,int hardness,int free)
        {
            int tried=0;
            for(int i=0;i<changed.Count && tried<10;i++)
            {
                if(density[changed[i]]!=0) continue;
                int x,y,z;
                Coordinates(changed[i],out x,out y,out z);
                for(int face=0;face<6 && tried<10;face++)
                {
                    int xx=x+(face==1?-1:face==2?1:0),zz=z+(face==3?-1:face==4?1:0);
                    int yy=y+(face==0?1:face==5?-1:0);
                    if(yy<=0 || GetDensity(xx,yy,zz)==0 || GetDensity(xx,yy-1,zz)!=0) continue;
                    tried++;
                    int mass=0;
                    int count=CollectLip(xx,yy,zz,result.Material,hardness,free,out mass);
                    if(count==0 || count+changed.Count>512) continue;
                    result.Fracture=new int[count];
                    for(int j=0;j<count;j++)
                    {
                        int id=lip[j];
                        result.Fracture[j]=(id<<8)|density[id];
                        if(!changed.Contains(id)) changed.Add(id);
                        density[id]=0;
                        hotUntil.Remove(id);
                    }
                    result.MilliWu+=mass;
                    return;
                }
            }
        }

        int CollectLip(int x,int y,int z,int material,int hardness,int free,out int mass)
        {
            mass=0;
            int n=1;
            lip[0]=Index(x,y,z);
            for(int i=0;i<n;i++)
            {
                int a,b,c,id=lip[i];
                Coordinates(id,out a,out b,out c);
                if(b==0 || Math.Abs(a-x)>5 || Math.Abs(b-y)>5 || Math.Abs(c-z)>5 ||
                    MaterialAt(a,b,c)!=material || !CanCut(id,material,hardness)) return 0;
                mass+=density[id];
                if(mass>free) return 0;
                if(!AddLip(a,b-1,c,ref n) || !AddLip(a-1,b,c,ref n) || !AddLip(a+1,b,c,ref n) ||
                    !AddLip(a,b,c-1,ref n) || !AddLip(a,b,c+1,ref n) || !AddLip(a,b+1,c,ref n)) return 0;
            }
            return n;
        }
        bool AddLip(int x,int y,int z,ref int count)
        {
            if(GetDensity(x,y,z)==0) return true;
            int id=Index(x,y,z);
            for(int i=0;i<count;i++) if(lip[i]==id) return true;
            if(count==PlateLimit) return false;
            lip[count++]=id;
            return true;
        }
        bool CanCut(int id,int material,int toolClass)
        {
            return material<=toolClass || (material<3 && material==toolClass+1 && hotUntil.ContainsKey(id));
        }
        public bool IsWarm(int x,int y,int z)
        { return GetDensity(x,y,z)>0 && hotUntil.ContainsKey(Index(x,y,z)); }
        internal int WarmCount { get { return hotUntil.Count; } }
        public void AdvanceHeat(float seconds)
        {
            if (hotUntil.Count==0) { heatClock=0; return; }
            if (!Finite(seconds) || seconds<=0) return;
            heatClock+=seconds;
            List<int> expired=null;
            foreach (var pair in hotUntil) if (pair.Value<=heatClock)
            { if (expired==null) expired=new List<int>(); expired.Add(pair.Key); }
            if (expired==null) return;
            foreach (int id in expired) hotUntil.Remove(id);
            Commit(expired);
        }

        byte[] Commit(List<int> cells)
        {
            Revision++;
            byte[] packet;
            using (var stream=new MemoryStream())
            using (var w=new BinaryWriter(stream))
            {
                w.Write(Dunes?DuneDeltaMagic:DeltaMagic); w.Write(Seed); w.Write(Revision); w.Write(cells.Count);
                foreach (int cell in cells)
                {
                    w.Write(cell); w.Write(density[cell]);
                    float until;
                    w.Write(hotUntil.TryGetValue(cell,out until) ? Math.Max(0,until-heatClock) : 0);
                }
                packet=stream.ToArray();
            }
            Notify(cells);
            if (DeltaCommitted!=null) DeltaCommitted(packet);
            return packet;
        }
        // Only used while constructing a new, unbound rehearsal field. Use the same
        // chunk revisions as a real cut, so the excavation survives a save and reload.
        internal void ClearPreviewZone(int x0,int y0,int z0,int x1,int y1,int z1)
        {
            if(ChunkDirty!=null || DeltaCommitted!=null || hotUntil.Count!=0 || packedChunks!=null)
                throw new InvalidOperationException("Das Revier wird bereits verwendet.");
            var removed=new List<int>();
            for(int z=z0;z<z1;z++)
            for(int y=y0;y<y1;y++)
            for(int x=x0;x<x1;x++)
            {
                int cell=Index(x,y,z);
                if(density[cell]==0) continue;
                density[cell]=0;
                removed.Add(cell);
            }
            if(removed.Count==0) return;
            Revision++;
            Notify(removed);
        }

        void Notify(List<int> cells)
        {
            var dirty=new HashSet<int>();
            foreach (int cell in cells)
            {
                int x,y,z;
                Coordinates(cell,out x,out y,out z);
                InvalidateProspect(x,z);
                int key=ChunkId(x/Chunk,y/Chunk,z/Chunk);
                revisions[key]=Revision;
                if(packedChunks!=null && packedChunks[key]!=null)
                {
                    packedBytes-=packedChunks[key].Length;
                    packedChunks[key]=null;
                }
                for (int cz=Math.Max(0,z-1)/Chunk;cz<=Math.Min(Depth-1,z+1)/Chunk;cz++)
                for (int cy=Math.Max(0,y-1)/Chunk;cy<=Math.Min(Height-1,y+1)/Chunk;cy++)
                for (int cx=Math.Max(0,x-1)/Chunk;cx<=Math.Min(Width-1,x+1)/Chunk;cx++)
                    dirty.Add(ChunkId(cx,cy,cz));
            }
            if (ChunkDirty!=null) foreach(int chunk in dirty) ChunkDirty(chunk);
        }
        public bool ApplyDelta(byte[] packet)
        {
            if (packet==null || packet.Length<16 || packet.Length>16+512*9) return false;
            using (var r=new BinaryReader(new MemoryStream(packet,false)))
            {
                if (r.ReadInt32()!=(Dunes?DuneDeltaMagic:DeltaMagic) || r.ReadInt32()!=Seed) return false;
                int rev=r.ReadInt32(), n=r.ReadInt32();
                if (rev<1 || n<1 || n>512 || packet.Length!=16+9*n) return false;
                if (rev<=Revision) return true;
                if ((long)rev!=1L+Revision) return false;
                var cells=new List<int>(n);
                var values=new byte[n]; var heat=new float[n];
                for (int i=0;i<n;i++)
                {
                    int id=r.ReadInt32();
                    values[i]=r.ReadByte(); heat[i]=r.ReadSingle();
                    if ((uint)id>=density.Length || values[i]>density[id] || cells.Contains(id) || !Finite(heat[i]) || heat[i]<0 || heat[i]>18.001f || (values[i]==0 && heat[i]>0)) return false;
                    cells.Add(id);
                }
                for (int i=0;i<n;i++)
                {
                    int id=cells[i]; density[id]=values[i];
                    if (heat[i]>0) hotUntil[id]=heatClock+heat[i]; else hotUntil.Remove(id);
                }
                Revision=rev;
                Notify(cells);
                return true;
            }
        }
        void BoundsOfChunk(int chunk,out int x,out int y,out int z,out int nx,out int ny,out int nz)
        {
            x=(chunk%ChunksX)*Chunk; y=(chunk/ChunksX%ChunksY)*Chunk; z=(chunk/(ChunksX*ChunksY))*Chunk;
            nx=Math.Min(Chunk,Width-x); ny=Math.Min(Chunk,Height-y); nz=Math.Min(Chunk,Depth-z);
        }
        void PackChunk(int chunk)
        {
            int x,y,z,nx,ny,nz;
            BoundsOfChunk(chunk,out x,out y,out z,out nx,out ny,out nz);
            if(runBuffer==null) runBuffer=new byte[Chunk*Chunk*Chunk*3];
            int pos=0, count=0;
            byte previous=0;
            for(int dz=0;dz<nz;dz++) for(int dy=0;dy<ny;dy++)
            {
                int row=Index(x,y+dy,z+dz);
                for(int dx=0;dx<nx;dx++)
                {
                    byte value=density[row+dx];
                    if(count!=0 && value!=previous)
                    {
                        AppendRun(ref pos,count,previous);
                        count=0;
                    }
                    previous=value; count++;
                }
            }
            AppendRun(ref pos,count,previous);
            var packed=new byte[pos];
            Buffer.BlockCopy(runBuffer,0,packed,0,pos);
            packedChunks[chunk]=packed;
            packedBytes+=pos;
        }
        void AppendRun(ref int pos,int count,byte value)
        {
            runBuffer[pos++]=(byte)(count&255);
            runBuffer[pos++]=(byte)(count>>8);
            runBuffer[pos++]=value;
        }
        public byte[] Capture()
        {
            if(packedChunks==null) packedChunks=new byte[ChunksX*ChunksY*ChunksZ][];
            // A touched sector never leaves revisions, even after its last cell is gone.
            if(sortedChunks==null || sortedChunks.Count!=revisions.Count)
            {
                sortedChunks=new List<int>(revisions.Keys);
                sortedChunks.Sort();
            }
            foreach(int chunk in sortedChunks) if(packedChunks[chunk]==null) PackChunk(chunk);
            var result=new byte[32+(KeepsClassicFinds?oldWorkings.Length:0)+8*(revisions.Count+hotUntil.Count)+packedBytes];
            using (var stream=new MemoryStream(result))
            using (var w=new BinaryWriter(stream))
            {
                w.Write(KeepsClassicFinds?RegradedMagic:Dunes?DuneSnapshotMagic:SnapshotMagic);
                w.Write(Width); w.Write(Height); w.Write(Depth); w.Write(Seed); w.Write(Revision);
                if(KeepsClassicFinds) w.Write(oldWorkings);
                w.Write(revisions.Count);
                foreach (int chunk in sortedChunks)
                {
                    w.Write(chunk); w.Write(revisions[chunk]);
                    w.Write(packedChunks[chunk]);
                }
                w.Write(hotUntil.Count);
                var sites=new List<int>(hotUntil.Keys); sites.Sort();
                foreach(int id in sites) { w.Write(id); w.Write(Math.Max(0,hotUntil[id]-heatClock)); }
                if(stream.Position!=result.Length) throw new InvalidDataException("Wax snapshot length mismatch");
                return result;
            }
        }
        void RestoreChunk(BinaryReader r,int chunk)
        {
            int x,y,z,nx,ny,nz;
            BoundsOfChunk(chunk,out x,out y,out z,out nx,out ny,out nz);
            // A run can span rows and slices, including in a clipped edge chunk.
            int remaining=nx*ny*nz,run=0;
            byte value=0;
            for(int dz=0;dz<nz;dz++) for(int dy=0;dy<ny;dy++)
            {
                int row=Index(x,y+dy,z+dz);
                for(int id=row;id<row+nx;id++)
                {
                    if(run==0)
                    {
                        run=r.ReadUInt16(); value=r.ReadByte();
                        if(run==0 || run>remaining) throw new InvalidDataException("Wax density run");
                        remaining-=run;
                    }
                    if(value>density[id]) throw new InvalidDataException("Wax exceeds cast baseline");
                    density[id]=value;
                    run--;
                }
            }
        }
        public static WaxField Restore(byte[] packet)
        {
            if (packet==null || packet.Length<32 || packet.Length>26*1024*1024) throw new InvalidDataException("Invalid wax snapshot length");
            using(var r=new BinaryReader(new MemoryStream(packet,false)))
            {
                int version=r.ReadInt32();
                if (version!=SnapshotMagic && version!=DuneSnapshotMagic && version!=RegradedMagic) throw new InvalidDataException("Wax snapshot version");
                int width=r.ReadInt32(),height=r.ReadInt32(),depth=r.ReadInt32(),seed=r.ReadInt32(),revision=r.ReadInt32();
                byte[] mask=null;
                if(version==RegradedMagic)
                {
                    mask=r.ReadBytes(SectorCount);
                    if(mask.Length!=SectorCount || Array.Exists(mask,value=>value>1)) throw new InvalidDataException("Invalid old workings");
                }
                var f=new WaxField(width,height,depth,seed,version!=SnapshotMagic,mask);
                f.Revision=revision;
                int chunks=r.ReadInt32(), max=f.ChunksX*f.ChunksY*f.ChunksZ;
                if (f.Revision<0 || chunks<0 || chunks>max || (chunks==0)!=(f.Revision==0)) throw new InvalidDataException("Wax chunk count");
                for(int i=0;i<chunks;i++)
                {
                    int chunk=r.ReadInt32(), rev=r.ReadInt32();
                    if ((uint)chunk>=max || rev<1 || rev>f.Revision || f.revisions.ContainsKey(chunk)) throw new InvalidDataException("Wax chunk revision");
                    f.revisions[chunk]=rev;
                    f.RestoreChunk(r,chunk);
                }
                int warm=r.ReadInt32();
                if (warm<0 || warm>512) throw new InvalidDataException("Wax heat count");
                for(int i=0;i<warm;i++)
                {
                    int id=r.ReadInt32(); float left=r.ReadSingle();
                    if ((uint)id>=f.density.Length || f.density[id]==0 || f.hotUntil.ContainsKey(id) || !Finite(left) || left<=0 || left>18.001f)
                        throw new InvalidDataException("Wax heat site");
                    f.hotUntil.Add(id,left);
                }
                if (r.BaseStream.Position!=r.BaseStream.Length) throw new InvalidDataException("Trailing wax snapshot data");
                return f;
            }
        }
    }
}
