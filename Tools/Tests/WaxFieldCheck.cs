using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using WaxMaxing.Domain;
using WaxMaxing.World;

internal static class WaxFieldCheck
{
    static int assertions;
    static void Check(bool ok,string description)
    { assertions++; if (!ok) throw new Exception(description); }
    static WaxCutResult Down(WaxField f,float x,float z,int tool,int amount)
    { return f.Cut(x,1.2f,z,0,-1,0,tool,amount); }
    static long Mass(WaxField f)
    {
        long result=0;
        for(int z=0;z<f.Depth;z++) for(int y=0;y<f.Height;y++) for(int x=0;x<f.Width;x++)
            result+=f.GetDensity(x,y,z);
        return result;
    }
    static int Main(string[] args)
    {
        if(args.Length>0 && args[0]=="--dune-signature")
        {
            string signature=DuneSignature();
            Console.WriteLine(signature);
            if(args.Length>1) Check(signature==args[1],"dune surface or buried layers changed");
            return 0;
        }
        var field=new WaxField(33,18,17,87);
        var client=WaxField.Restore(field.Capture());
        var dirty=new HashSet<int>();
        field.ChunkDirty+=delegate(int chunk) { dirty.Add(chunk); };
        long start=Mass(field), mined=0;
        Check(Down(field,4,2,0,0).Status==WaxCutStatus.Full && field.Revision==0,"full inventory has no side effects");
        CheckPlayerBlades();
        for(int tool=0;tool<6;tool++)
        {
            var sample=new WaxField();
            float distance=new float[]{3,3.15f,3.35f,3.25f,3.5f,4.25f}[tool]+.15f;
            Check(sample.Cut(2.125f,distance,2.125f,0,-1,0,tool,80).Status==WaxCutStatus.Miss,"Ausgangsreichweite Werkzeug "+tool);
            Check(sample.Cut(2.125f,distance,2.125f,0,-1,0,tool,80,reachBonus:.2f).Delta!=null,"Langgriff I reicht mit Werkzeug "+tool);
            Check(sample.Cut(2.125f,distance,2.125f,0,-1,0,tool,80,maxReach:1,reachBonus:.6f).Delta==null,"Keine Reichweite durch Hindernisse");
        }
        Check(field.Cut(2,7,2,0,-1,0,0,40).Status==WaxCutStatus.Miss,"range");
        Check(field.Cut(2,1,2,0,-1,0,0,40,0,.9f).Status==WaxCutStatus.Miss,"fixed world obstruction clips tool reach");
        var corner=new WaxField();
        var cornerCut=corner.Cut(2.125f,1f,2.125f,0,-1,0,2,3000,clearDistance:
            (origin,direction,range)=>direction.X>.001f?.1f:range);
        Check(cornerCut.MilliWu>0 && corner.GetDensity(7,15,8)<255,"open side of blade passes a fixed corner");
        Check(corner.GetDensity(9,15,8)==255 && corner.GetDensity(10,15,8)==255,"fixed corner protects material under the outer blade");
        Check(field.Cut(2,0.5f,2,float.NaN,0,0,0,50).Status==WaxCutStatus.Miss,"malformed direction");
        var first=Down(field,3.98f,2.1f,1,17);
        Check(first.Status==WaxCutStatus.Cut && first.MilliWu==17 && Mass(field)==start-17,"partial bag exact");
        mined+=first.MilliWu;
        Check(dirty.Contains(field.ChunkId(0,1,0)) && dirty.Contains(field.ChunkId(1,1,0)),"seam neighbour dirtied");
        var second=Down(field,3.98f,2.1f,2,137);
        mined+=second.MilliWu;
        Check(!client.ApplyDelta(second.Delta) && client.Revision==0,"gap requests repair");
        Check(client.ApplyDelta(first.Delta) && client.ApplyDelta(first.Delta),"duplicate idempotent");
        var corrupt=(byte[])second.Delta.Clone();
        Array.Copy(BitConverter.GetBytes(int.MaxValue),0,corrupt,16,4);
        Check(!client.ApplyDelta(corrupt) && client.Revision==1,"invalid delta is atomic");
        Check(client.ApplyDelta(second.Delta) && client.Capture().SequenceEqual(field.Capture()),"delta matches host snapshot");
        for(int i=0;i<350;i++)
        {
            var cut=Down(field,3.8f+(i%7)*0.03f,1.65f+(i%5)*0.12f,i%3,120);
            mined+=cut.MilliWu;
            if(cut.Delta!=null) Check(client.ApplyDelta(cut.Delta),"overlapping actions converge");
        }
        Check(start-Mass(field)==mined && client.Capture().SequenceEqual(field.Capture()),"overlapping cuts conserve density and state");
        var late=WaxField.Restore(field.Capture());
        Check(Mass(late)==Mass(field) && late.Capture().SequenceEqual(field.Capture()),"late join / save restore");
        var clipped=field.Capture().Take(field.Capture().Length-1).ToArray();
        bool rejected=false;
        try { WaxField.Restore(clipped); } catch(IOException) { rejected=true; }
        Check(rejected,"truncated snapshot");
        CheckEdgeChunkRuns();
        var tunnel=new WaxField(48,16,12);
        var hit=tunnel.Cut(0.1f,-0.60f,-0.30f,0,0,1,0,10000);
        Check(hit.MilliWu>0 && tunnel.GetDensity(0,13,1)==255,"single blade action cannot cut behind first hit");
        for(int i=0;i<10;i++) tunnel.Cut(0.1f,-0.60f,-0.30f,0,0,1,0,10000);
        Check(tunnel.GetDensity(0,13,4)==0 && tunnel.GetDensity(0,15,4)==255,"tunnel preserves ceiling");
        var heat=new WaxField(5,48,5);
        var remote=WaxField.Restore(heat.Capture());
        heat.DeltaCommitted+=delegate(byte[] d) { Check(remote.ApplyDelta(d),"heat delta"); };
        for(int i=0;i<10;i++) heat.Cut(.625f,.1f,.625f,0,-1,0,0,10000);
        var hard=heat.Cut(.625f,.1f,.625f,0,-1,0,0,10000);
        Check(hard.Status==WaxCutStatus.TooHard && hard.Material==1,"global layer gate");
        var warmed=heat.Cut(.625f,.1f,.625f,0,-1,0,3,0);
        Check(warmed.Status==WaxCutStatus.Warmed && warmed.MilliWu==0,"heat creates no material");
        Check(WaxField.Restore(heat.Capture()).IsWarm(2,37,2),"warm site persisted");
        var soft=heat.Cut(.625f,.1f,.625f,0,-1,0,0,9);
        Check(soft.MilliWu==9,"warming enables the follow-up stroke");
        heat.AdvanceHeat(19);
        Check(!heat.IsWarm(2,37,2) && heat.Capture().SequenceEqual(remote.Capture()),"authoritative heat expiry");
        var finish=new WaxField(8,48,4);
        Check(finish.Cut(0.5f,-9,-1,0,0,1,3,0).Status==WaxCutStatus.Warmed,"bottom layer warmth");
        Check(finish.Cut(0.5f,-9,-1,0,0,1,5,100,2).Status==WaxCutStatus.TooHard,"bottom layer insulated");
        Check(finish.Cut(0.5f,-9,-1,0,0,1,5,100,3).MilliWu==100,"final tool passes at side");
        CheckMesh(field);
        var scaled=new WaxField(400,48,200);
        Check(scaled.Capture().Length==32 && scaled.ChunksX*scaled.ChunksY*scaled.ChunksZ==975,"full-size pristine snapshot");
        CheckFullSite(scaled);
        CheckFinale();
        CheckSurveyUpdates();
        CheckDunes();
        CheckUpgradeClassicBasin();
        CheckDuneGrades();
        Console.WriteLine("WaxFieldCheck passed. {0} assertions; {1} milliWU removed; revision {2}; late join snapshot {3} bytes.",assertions,mined,field.Revision,field.Capture().Length);
        if (Array.IndexOf(args, "--measure-mesh") >= 0) MeasureMesh();
        return 0;
    }
    static void CheckPlayerBlades()
    {
        var point=new BladeProfile().WithCell(3,1,true);
        var fork=point.WithCell(3,1,false).WithCell(1,1,true).WithCell(5,1,true);
        Check(fork.CellCount==2 && !fork.Has(3,1) && fork.Has(1,1),"custom fork keeps the carved gap");
        Check(fork.Bits==new BladeProfile(fork.Bits).WithCell(-1,1,true).Bits &&
            !BladeProfile.IsValid(1<<28) && !BladeProfile.IsValid(-1),"blade wire representation is bounded");

        var f=new WaxField();
        var peer=WaxField.Restore(f.Capture());
        var hit=f.Cut(3.125f,1.2f,3.125f,0,-1,0,0,100,blade:fork);
        Check(hit.Status==WaxCutStatus.Cut && hit.MilliWu==100 && f.GetDensity(10,15,12)==205 &&
            f.GetDensity(14,15,12)==205 && f.GetDensity(12,15,12)==255,"two tines carve distinct grooves without touching the middle");
        Check(peer.ApplyDelta(hit.Delta) && peer.Capture().SequenceEqual(f.Capture()),"cast imprint replicates through ordinary terrain delta");
        var small=new WaxField();
        small.Cut(3.125f,1.2f,3.125f,0,-1,0,0,100,blade:point);
        Check(small.GetDensity(12,15,12)==155 && small.GetDensity(10,15,12)==255,"narrow cast concentrates the same effort");
        var wall=new WaxField();
        var elbow=point.WithCell(4,1,true).WithCell(4,2,true);
        hit=wall.Cut(3.125f,-1.125f,-1,0,0,1,1,300,blade:elbow);
        Check(hit.MilliWu==300 && wall.GetDensity(12,11,0)==155 && wall.GetDensity(13,11,0)==155 &&
            wall.GetDensity(13,12,0)==155 && wall.GetDensity(12,12,0)==255,"turned blade leaves its asymmetric face on a vertical wall");
        var corner=new WaxField();
        hit=corner.Cut(3.125f,1.2f,3.125f,0,-1,0,0,50,clearDistance:(eye,dir,reach)=>dir.X>.01f?.2f:reach,blade:fork);
        Check(hit.MilliWu==50 && corner.GetDensity(10,15,12)==205 && corner.GetDensity(14,15,12)==255,"each custom tine respects fixed scenery");
        var blocked=new WaxField();
        hit=blocked.Cut(3.125f,1.2f,3.125f,0,-1,0,1,40,clearDistance:(eye,dir,reach)=>0,blade:fork);
        Check(hit.Status==WaxCutStatus.Miss && hit.Delta==null && blocked.Revision==0,"fully obscured custom blade is inert");
        var rim=new WaxField();
        hit=rim.Cut(-.375f,1.2f,3.125f,0,-1,0,0,50,blade:fork);
        Check(hit.MilliWu==50 && rim.GetDensity(0,15,12)==205,"outer tine still touches a lip when its centre points into empty space");
        var tough=new WaxField(32,48,32);
        hit=tough.Cut(3.125f,-6.125f,-1,0,0,1,1,100,blade:fork);
        Check(hit.Status==WaxCutStatus.TooHard && hit.Delta==null,"casting preserves the hardness gate at depth");
        hit=tough.Cut(3.125f,-.625f,-1,0,0,1,1,0,blade:fork);
        Check(hit.Status==WaxCutStatus.Full && hit.Delta==null,"full satchel cannot carve an imprint");
        var master=new WaxField();
        var other=new WaxField();
        var stock=master.Cut(3.125f,1.2f,3.125f,0,-1,0,2,100);
        var equipped=other.Cut(3.125f,1.2f,3.125f,0,-1,0,2,100,blade:fork);
        Check(stock.Delta.SequenceEqual(equipped.Delta),"unrelated equipment keeps its stock cut");
        var dune=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,WaxField.DuneSeed(7401));
        var remote=WaxField.Restore(dune.Capture());
        var left=new HashSet<int>();var right=new HashSet<int>();
        bool ridgeIntact=true;
        for(int i=0;i<20;i++)
        {
            float x=11.125f,z=12.125f+i*.18f,y=dune.InitialSurfaceY(x,z);
            hit=dune.Cut(x,y+1,z-.62f,0,-1,.62f,0,100,blade:fork);
            Check(hit.Status==WaxCutStatus.Cut && remote.ApplyDelta(hit.Delta),"oblique blade on dune at "+i+", "+hit.Status+", material "+hit.Material);
            using(var reader=new BinaryReader(new MemoryStream(hit.Delta)))
            {
                reader.ReadInt32();reader.ReadInt32();reader.ReadInt32();
                int changes=reader.ReadInt32();
                for(int j=0;j<changes;j++)
                {
                    int index=reader.ReadInt32(),gx=index%dune.Width,gz=index/(dune.Width*dune.Height);
                    if(gx==44) ridgeIntact=false;
                    (gx<44?left:right).Add(gz);
                    reader.ReadByte();reader.ReadSingle();
                }
            }
        }
        Check(ridgeIntact && left.Count>=10 && right.Count>=10 && remote.Capture().SequenceEqual(dune.Capture()),
            "drawn fork keeps two continuous tracks and a raised middle through a sloping generated field");
    }
    static void CheckDuneGrades()
    {
        double maxSlope=0,p95Slope=0; int over=0;
        var angles=new List<double>();
        var seeds=new[]{0,5,217,7401,289937,80512,113777,0xffffff}.Concat(Enumerable.Range(1,24).Select(i=>i*132737));
        foreach(int key in seeds)
        {
            var land=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,WaxField.DuneSeed(key));
            angles.Clear();
            for(int z=2;z<land.Depth-1;z+=2) for(int x=2;x<land.Width-1;x+=2)
            {
                float px=(x+.5f)*WaxField.Cell,pz=(z+.5f)*WaxField.Cell;
                float h=land.InitialSurfaceY(px,pz);
                double dx=(land.InitialSurfaceY(px+.25f,pz)-h)*4, dz=(land.InitialSurfaceY(px,pz+.25f)-h)*4;
                double slope=Math.Atan(Math.Sqrt(dx*dx+dz*dz))*180/Math.PI;
                angles.Add(slope); maxSlope=Math.Max(slope,maxSlope);
                if(slope>53) over++;
            }
            angles.Sort(); p95Slope=Math.Max(p95Slope,angles[(int)(angles.Count*.95)]);
        }
        Console.WriteLine("32 basins, half-metre sample grid. Worst P95 incline {0:F2} degrees, steepest {1:F2} degrees, {2} samples above the controller slope limit.",p95Slope,maxSlope,over);
        Check(p95Slope<38 && over==0 && maxSlope<47,"loose wax settles below the walking limit in every basin");
    }
    static void CheckUpgradeClassicBasin()
    {
        var old=new WaxField(400,48,200,1948);
        var oldSite=new DigSite(old,5);
        var pads=new[]{new PadState {Placed=true,Xcm=8620,Zcm=4310}};
        old.Cut(35.125f,1,14.125f,0,-1,0,0,113);
        old.Cut(35.125f,1,14.125f,0,-1,0,3,0);
        ClearBox(old,40,11,45,46,16,48); // a tunnel below an untouched ceiling
        var dune=old.UpgradeClassicBasin(pads);
        Check(dune.KeepsClassicFinds && dune.Revision==old.Revision && dune.Seed==old.Seed,"upgraded host keeps revision and original seed");
        int offset=dune.ZeroRow-old.ZeroRow;
        Check(dune.IsWarm(140,offset+47,56) && dune.GetDensity(140,offset+47,56)==142,"warm partial cut remains on the original floor");
        Check(dune.GetDensity(40,11+offset,45)==0 && dune.GetDensity(40,16+offset,45)==255,"old tunnel is still open with its ceiling");
        Check(dune.InitialSurfaceY(86.2f,43.1f)==0 && dune.InitialSurfaceY(35.125f,14.125f)==0,"mounts and active cuttings retain deck height");
        Check(dune.GetDensity(344,dune.ZeroRow-1,172)==255 && dune.GetDensity(344,dune.ZeroRow,172)==0,
            "an untouched classic floor under a mount keeps its full top cell");
        var upgradedSite=new DigSite(dune,6);
        Check(oldSite.Finds.All(f=>(f.Position-upgradedSite.Find(f.Id).Position).Length==0) &&
            upgradedSite.Finds.Count(f=>f.Kind==FindKind.Treasure)==16,"original find coordinates survive alongside new treasures");
        float low=10,high=-10;
        for(int x=1;x<99;x+=2) for(int z=2;z<60;z+=2)
        {
            float y=dune.InitialSurfaceY(x,z); low=Math.Min(low,y); high=Math.Max(high,y);
        }
        Check(high-low>3,"untouched parts of a restored shift form rolling dunes");
        byte[] snapshot=dune.Capture();
        var peer=WaxField.Restore(snapshot);
        Check(ReferenceEquals(peer,peer.UpgradeClassicBasin(pads)) && peer.Capture().SequenceEqual(snapshot),"migration runs once and preserves its protected sectors on save and join");
        var cut=dune.Cut(35.125f,1,14.125f,0,-1,0,0,90);
        Check(cut.MilliWu==90 && peer.ApplyDelta(cut.Delta) && peer.Capture().SequenceEqual(dune.Capture()),"migrated ground is still diggable and replicates");
    }
    // In a snapshot without old workings, the first run follows the header and chunk revision.
    const int FirstRun=36;
    static void CheckInvalidSnapshot(byte[] packet,string description)
    {
        bool rejected=false;
        try { WaxField.Restore(packet); } catch(InvalidDataException) { rejected=true; }
        Check(rejected,description);
    }
    static void CheckEdgeChunkRuns()
    {
        var field=new WaxField(19,17,18);
        ClearBox(field,16,0,16,19,16,18);
        byte[] packet=field.Capture();
        var restored=WaxField.Restore(packet);
        // One 3 x 16 x 2 run spans both slices of the clipped corner chunk.
        Check(BitConverter.ToUInt16(packet,FirstRun)==96 && restored.Capture().SequenceEqual(packet) &&
            restored.GetDensity(18,15,17)==0 && restored.GetDensity(15,15,17)==255 &&
            restored.GetDensity(18,16,17)==255 && restored.GetDensity(18,15,15)==255,
            "a run crossing rows and slices leaves neighbouring chunks intact");
        foreach(byte length in new byte[]{0,97})
        {
            packet[FirstRun]=length;
            CheckInvalidSnapshot(packet,"reject invalid run length in clipped chunk");
        }
    }
    // Compare --dune-signature with --dune-signature <reference> on the same compiler
    // and runtime. Storing intermediate noise in float arrays can round it early.
    static string DuneSignature()
    {
        var field=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,WaxField.ExpeditionSeed(7401));
        using(var hash=SHA256.Create())
        using(var stream=new CryptoStream(Stream.Null,hash,CryptoStreamMode.Write))
        using(var writer=new BinaryWriter(stream))
        {
            for(int z=0;z<field.Depth;z++) for(int x=0;x<field.Width;x++)
            {
                float px=(x+.5f)*WaxField.Cell,pz=(z+.5f)*WaxField.Cell;
                var layers=field.LayersAt(px,pz);
                writer.Write(field.InitialSurfaceY(px,pz));
                writer.Write(layers.X); writer.Write(layers.Y); writer.Write(layers.Z);
            }
            writer.Flush(); stream.FlushFinalBlock();
            return BitConverter.ToString(hash.Hash).Replace("-","");
        }
    }
    static void CheckDuneColumns()
    {
        var expedition=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,WaxField.ExpeditionSeed(0xffffff));
        bool onSurface=false,belowSurface=false,onHoney=false,onJade=false,onResin=false;
        for(int z=0;z<expedition.Depth;z++)
        {
            bool same=true;
            for(int x=0;x<expedition.Width;x++)
            {
                float px=(x+.5f)*WaxField.Cell,pz=(z+.5f)*WaxField.Cell;
                float surface=expedition.InitialSurfaceY(px,pz);
                var layers=expedition.LayersAt(px,pz);
                for(int y=0;y<expedition.Height;y++)
                {
                    float centre=(y-expedition.ZeroRow+.5f)*WaxField.Cell;
                    byte density=expedition.GetDensity(x,y,z);
                    int fill=(int)((surface-centre)*(256f/WaxField.Cell));
                    if(density!=Math.Max(0,Math.Min(255,fill)) || density!=expedition.InitialDensity(x,y,z)) same=false;
                    if(fill==0) onSurface=true;
                    if(fill==1) belowSurface=true;
                    int tier=centre<layers.Z?3:centre<layers.Y?2:centre<layers.X?1:0;
                    if(expedition.MaterialAt(x,y,z)!=tier) same=false;
                    if(centre==layers.X) onHoney=true;
                    if(centre==layers.Y) onJade=true;
                    if(centre==layers.Z) onResin=true;
                }
            }
            Check(same,"density and material match generated surfaces in slice "+z);
        }
        Check(onSurface && belowSurface,"sample the exact surface and the first occupied unit");
        Check(onHoney && onJade && onResin,"sample all three material boundaries exactly");
        // A single run starts in solid wax but reaches a partially filled top row.
        ClearBox(expedition,0,48,0,16,64,16);
        var packet=expedition.Capture();
        Check(BitConverter.ToUInt16(packet,FirstRun)==4096,"empty dune chunk uses one run");
        packet[FirstRun+2]=255;
        CheckInvalidSnapshot(packet,"validate every cell of a run against the original surface");
    }
    static void CheckDunes()
    {
        int seed=WaxField.DuneSeed(7401);
        var land=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,seed);
        var other=new WaxField(land.Width,land.Height,land.Depth,WaxField.DuneSeed(80512));
        var same=WaxField.Restore(land.Capture());
        Check(land.Dunes && same.Dunes && land.ZeroRow==64 && land.Capture().Length==32,"dunes regenerate from an empty chunk list");
        CheckDuneColumns();
        Check(!new WaxField(400,48,200,seed).Dunes,"historical size never generates dune geology");
        var oldFormat=land.Capture();
        Array.Copy(BitConverter.GetBytes(0x31534d57),oldFormat,4);
        var classic=WaxField.Restore(oldFormat);
        Check(!classic.Dunes && classic.GetDensity(18,land.Height-1,20)==255 && classic.ZeroRow==classic.Height,"even a tagged old seed uses its saved generator version");
        float low=10, high=-10, largestSlope=0;
        var minima=new[]{100,100,100}; var maxima=new[]{0,0,0};
        int different=0,amberWindows=0;
        for(int z=4;z<land.Depth-3;z+=4) for(int x=3;x<land.Width-3;x+=4)
        {
            float px=(x+.5f)*WaxField.Cell,pz=(z+.5f)*WaxField.Cell;
            float surface=land.InitialSurfaceY(px,pz);
            low=Math.Min(low,surface); high=Math.Max(high,surface);
            float dx=(land.InitialSurfaceY(px+.25f,pz)-surface)*4, dz=(land.InitialSurfaceY(px,pz+.25f)-surface)*4;
            largestSlope=Math.Max(largestSlope,(float)Math.Sqrt(dx*dx+dz*dz));
            if(Math.Abs(surface-other.InitialSurfaceY(px,pz))>.25f) different++;
            int top=land.Height-1;
            while(land.GetDensity(x,top,z)==0) top--;
            if(land.MaterialAt(x,top,z)==1) amberWindows++;
            for(int y=1;y<top;y++)
            {
                int tier=land.MaterialAt(x,y,z);
                if(land.MaterialAt(x,y-1,z)<=tier) continue;
                minima[tier]=Math.Min(minima[tier],y); maxima[tier]=Math.Max(maxima[tier],y);
            }
            Check(same.InitialSurfaceY(px,pz)==surface && same.GetDensity(x,top,z)==land.GetDensity(x,top,z),"seed reproduces physical relief");
        }
        Check(low<-1.3f && high>1.7f && largestSlope<1.5f && different>1000 && amberWindows>4,"distinct dunes, eroded amber hollows and traversable slopes");
        Check(maxima.Zip(minima,(max,min)=>max-min).All(spread=>spread>8),"all three buried interfaces undulate");
        Check(land.InitialSurfaceY(3.125f,1.125f)==0,"starting approach meets the workshop at deck level");
        float workX=17.125f,workZ=22.125f,cap=land.InitialSurfaceY(workX,workZ);
        long mass=Mass(land);
        var dig=land.Cut(workX,cap+1.3f,workZ,0,-1,0,2,125,3);
        Check(dig.MilliWu==125 && Math.Abs(dig.Y-cap)<.03f && mass-Mass(land)==125,"cut meets smooth dune skin and conserves mass");
        Check(same.ApplyDelta(dig.Delta) && same.Capture().SequenceEqual(land.Capture()) && !classic.ApplyDelta(dig.Delta),"valid dune delta converges and cannot cross generators");
        Check(WaxField.Restore(land.Capture()).Capture().SequenceEqual(land.Capture()),"cut dune persists");
        // Both sectors build their shared edge from the same signed natural air samples.
        var mesh=new WaxMesh(); var seamEdges=new Dictionary<string,int>();
        for(int cy=0;cy<land.ChunksY;cy++) for(int cx=9;cx<=10;cx++)
        {
            mesh.Build(land,land.ChunkId(cx,cy,4));
            for(int i=0;i<mesh.Triangles.Count;i+=3) for(int n=0;n<3;n++)
            {
                var a=mesh.Vertices[mesh.Triangles[i+n]]; var b=mesh.Vertices[mesh.Triangles[i+(n+1)%3]];
                if(Math.Abs(a.X-40)>.22f || Math.Abs(b.X-40)>.22f || Math.Min(a.Y,b.Y)<-8 ||
                    Math.Min(a.Z,b.Z)<16.25f || Math.Max(a.Z,b.Z)>19.75f) continue;
                string ka=a.X.ToString("R")+","+a.Y.ToString("R")+","+a.Z.ToString("R");
                string kb=b.X.ToString("R")+","+b.Y.ToString("R")+","+b.Z.ToString("R");
                string edge=string.CompareOrdinal(ka,kb)<0?ka+"/"+kb:kb+"/"+ka;
                int count; seamEdges.TryGetValue(edge,out count); seamEdges[edge]=count+1;
            }
        }
        Check(seamEdges.Count>=12 && seamEdges.Values.All(v=>v==2),"all interior triangle edges close across the dune sector seam");
        var site=new DigSite(land,6);
        var otherSites=new DigSite(other,6);
        var treasures=site.Finds.Where(f=>f.Kind==WaxMaxing.Domain.FindKind.Treasure).ToArray();
        Check(treasures.Length==16 && otherSites.Finds.Count(f=>f.Kind==WaxMaxing.Domain.FindKind.Treasure)==16,"each generated basin distributes sixteen draws");
        Check(treasures.All(f=>!site.FindExposed(f.Id) && site.StakeSupported(site.SurveyStake(f))),"every starting treasure is buried with a supported surface marker");
        Check(treasures.All(f=>{var alt=otherSites.Find(f.Id); return alt!=null && !otherSites.FindExposed(alt.Id) &&
            otherSites.StakeSupported(otherSites.SurveyStake(alt)) && (f.Position-alt.Position).Length>.25f;}),
            "treasure positions move between seeds and respect the new surface");
        Check(!site.Survey(true).Revealed,"natural void never discloses the ship");
        int offset=land.ZeroRow-48;
        ClearBox(land,0,offset,100,24,offset+16,124);
        ClearBox(land,24,offset,100,56,offset+16,124);
        ClearBox(land,24,offset,76,56,land.Height,100);
        Check(site.Survey(true).Ready && new DigSite(WaxField.Restore(land.Capture()),6).Survey(true).Ready,"dune launch shaft uses remaining original wax even above the deck");
        Console.WriteLine("Dune seed {0:X8}: {1:F2}..{2:F2} m; maximum sampled incline {3:F1} degrees, {4} exposed amber samples; layer spans {5}/{6}/{7} rows.",
            seed,low,high,Math.Atan(largestSlope)*180/Math.PI,amberWindows,maxima[0]-minima[0],maxima[1]-minima[1],maxima[2]-minima[2]);
    }
    static void CheckFullSite(WaxField full)
    {
        var site=new DigSite(full);
        Check(site.Finds.Length==14 && site.Finds.All(f=>!site.FindExposed(f.Id)),"fourteen hidden, legal find sites");
        var first=site.Find(1);
        for(int i=0;i<2;i++) full.Cut(first.Position.X,.25f,first.Position.Z,0,-1,0,0,900);
        Check(site.FindExposed(1) && !site.FindExposed(2) && !site.FindExposed(-1),"first find exposed by two shallow cuts");
        var restored=new DigSite(WaxField.Restore(full.Capture()));
        Check(restored.FindExposed(1) && restored.Finds.Select(f=>f.Position.X).SequenceEqual(site.Finds.Select(f=>f.Position.X)),"seed and exposure persist across join");
        var mesh=new WaxMesh();
        int planar=full.ChunkId(8,2,4), right=full.ChunkId(9,2,4);
        mesh.Build(full,planar);
        Check(mesh.Vertices.Count==65 && mesh.Triangles.Count==64*3,"pristine face costs 64 triangles");
        Check(mesh.Normals.All(n=>n.Y>.999f),"flat face normal");
        for(int i=0;i<mesh.Triangles.Count;i+=3)
        {
            var a=mesh.Vertices[mesh.Triangles[i]]; var b=mesh.Vertices[mesh.Triangles[i+1]]; var c=mesh.Vertices[mesh.Triangles[i+2]];
            Check(WaxPoint.Cross(b-a,c-a).Y>0,"flat top triangles point up");
        }
        var edge=mesh.Vertices.Where(p=>p.X==36).OrderBy(p=>p.Z).ToArray();
        full.Cut(37.125f,.5f,17.125f,0,-1,0,2,3000);
        mesh.Build(full,right);
        var adjacent=mesh.Vertices.Where(p=>p.X==36 && p.Y==0).OrderBy(p=>p.Z).ToArray();
        Check(edge.Length==17 && adjacent.Length==17 && edge.Select(p=>p.Z).SequenceEqual(adjacent.Select(p=>p.Z)),"simplified edge matches dense modified neighbour");
        var narrow=new WaxField(); var wide=new WaxField(); var cap=new WaxField();
        int normal=narrow.Cut(4.125f,.5f,3.125f,0,-1,0,2,10000).MilliWu;
        int broad=wide.Cut(4.125f,.5f,3.125f,0,-1,0,2,10000,widthScale:2).MilliWu;
        int limited=cap.Cut(4.125f,.5f,3.125f,0,-1,0,2,10000,widthScale:200).MilliWu;
        Check(broad>normal && broad==limited,"widened cutting face reaches more cells and caps at double");
        var clipped=new WaxField();
        Check(clipped.Cut(4.125f,.5f,3.125f,0,-1,0,2,17,widthScale:2).MilliWu==17,"wide tool preserves remaining bag capacity");
    }
    static void CheckFinale()
    {
        var field=new WaxField(400,48,200,527);
        var site=new DigSite(field,5);
        Check(site.Finds.Length==20 && site.Find(20)!=null,"six reliable deep campaign finds");
        var rp=site.RevealTarget;
        Check(!site.Survey(true).Revealed && !site.Survey(false).Ready,"no model on reaching final heat alone");
        for(int i=0;i<28;i++)
        {
            field.Cut(-.125f,rp.Y,rp.Z,1,0,0,4,4000,2);
            field.Cut(rp.X,1,rp.Z,0,-1,0,5,4000,2);
        }
        Check(!site.Survey(true).Revealed,"early side/top attempts cannot reveal the ship");
        for(int i=0;i<30;i++) field.Cut(-.125f+i*.25f,rp.Y,29.625f,1,0,0,5,4000,3);
        for(int i=0;i<25 && !site.Survey(true).Revealed;i++)
            field.Cut(rp.X,rp.Y,29.625f-i*.25f,0,0,-1,5,4000,3);
        Check(site.Survey(true).Revealed && !site.Survey(true).Ready && !site.Survey(false).Revealed,"physical side tunnel reveals the hull with final class");
        ClearBox(field,0,0,100,24,16,124);
        Check(site.Survey(true).ZonePercent[0]==100 && site.Survey(true).ZonePercent[1]<100,"entry can complete independently");
        ClearBox(field,24,0,100,56,16,124);
        ClearBox(field,24,0,76,56,47,100);
        Check(site.Survey(true).ZonePercent[1]==100 && !site.Survey(true).Ready && site.Survey(true).ZoneTargets[2].Y>-.3f,"solid ceiling blocks launch despite excavation in the shaft");
        ClearBox(field,24,47,76,50,48,100);
        Check(site.Survey(true).Ready && field.GetDensity(53,47,80)==255,"thresholds tolerate remaining material at the edges");
        var reload=new DigSite(WaxField.Restore(field.Capture()),5);
        Check(reload.Survey(true).Ready && reload.Survey(true).ZonePercent.All(v=>v==100),"saved finale percentages match live survey");
    }
    static void CheckSurveyUpdates()
    {
        var field=new WaxField(400,80,240,WaxField.ExpeditionSeed(261214));
        var site=new DigSite(field,6);
        int x=site.Landing.Left, y=field.ZeroRow-48, z=site.Landing.Near;
        ClearBox(field,x,y,z+24,x+12,y+16,z+48);
        ClearBox(field,x+40,y+3,z+12,x+41,y+4,z+13);
        Check(!site.Survey(true).Revealed,"one isolated hull cell stays hidden");
        ClearBox(field,x+40,y+2,z+12,x+41,y+3,z+13);
        var survey=site.Survey(true);
        Check(survey.Revealed && !survey.Ready && survey.ZonePercent[0]==66,"first survey includes work done before discovery");

        // The sealed tank bay ends exactly at a chunk boundary. Opening the next
        // chunk exposes a target without changing the amount of wax in the bay.
        int edge=site.Landing.Right;
        var face=new WaxPoint((edge-.5f)*WaxField.Cell,(y+8.5f-field.ZeroRow)*WaxField.Cell,(z+36.5f)*WaxField.Cell);
        ClearBox(field,edge,y+8,z+36,edge+1,y+9,z+37);
        Check(!site.Survey(false).Revealed,"disabled survey stays concealed");
        ClearBox(field,1,1,1,2,2,2);
        Check(site.Survey(true)==survey && survey.ZonePercent[1]==0 && (survey.ZoneTargets[1]-face).Length==0,
            "an outside cut survives a skipped survey and a later remote edit");
        var restored=new DigSite(WaxField.Restore(field.Capture()),6).Survey(true);
        Check(restored.ZonePercent.SequenceEqual(survey.ZonePercent) && (restored.ZoneTargets[1]-face).Length==0,
            "cold survey recovers the exposed face");
        ClearBox(field,edge-1,y+8,z+36,edge,y+9,z+37);
        Check(site.Survey(true).ZonePercent[1]==0 && (survey.ZoneTargets[1]-face).Length==WaxField.Cell,
            "removing a target moves it even at the same percentage");

        ClearBox(field,x+24,y+2,z,edge,field.Height,z+24);
        float bottom=site.Survey(true).ZoneTargets[2].Y;
        ClearBox(field,x+38,y-1,z+9,x+39,y,z+10);
        var floor=new WaxPoint((x+38.5f)*WaxField.Cell,bottom,(z+9.5f)*WaxField.Cell);
        Check((site.Survey(true).ZoneTargets[2]-floor).Length==0,"a cut below the shaft exposes its lowest layer");
        ClearBox(field,x+24,y,z,edge,y+1,z+24);
        Check(site.Survey(true).ZonePercent[2]==0 && survey.ZoneTargets[2].Y==bottom+WaxField.Cell,
            "the shaft target follows the next blocked layer while progress stays zero");
    }
    // Apply bounded authoritative density packets as a client or late join would receive them.
    static void ClearBox(WaxField f,int x0,int y0,int z0,int x1,int y1,int z1)
    {
        var cells=new List<int>(512);
        for(int z=z0;z<z1;z++) for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++)
        {
            if(f.GetDensity(x,y,z)==0) continue;
            cells.Add((z*f.Height+y)*f.Width+x);
            if(cells.Count==512) ClearBatch(f,cells);
        }
        if(cells.Count>0) ClearBatch(f,cells);
    }
    static void ClearBatch(WaxField f,List<int> cells)
    {
        using(var stream=new MemoryStream()) using(var w=new BinaryWriter(stream))
        {
            w.Write(f.Dunes?0x32444d57:0x31444d57); w.Write(f.Seed); w.Write(f.Revision+1); w.Write(cells.Count);
            foreach(int id in cells) { w.Write(id); w.Write((byte)0); w.Write(0f); }
            Check(f.ApplyDelta(stream.ToArray()),"valid survey fixture delta accepted");
        }
        cells.Clear();
    }
    static void MeasureMesh()
    {
        var field = new WaxField(48,16,32);
        var mesh = new WaxMesh();
        var dirty = new HashSet<int>();
        field.ChunkDirty += id => dirty.Add(id);
        var times = new List<double>();
        var clock = new Stopwatch();
        int minCount = int.MaxValue, maxCount = 0;
        // Four strokes, including a shared chunk seam, then one rebuild per dirty chunk.
        for (int step = 0; step < 128; step++)
        {
            dirty.Clear();
            float z = 1f + .25f * (step % 21);
            for (int worker = 0; worker < 4; worker++)
                Down(field, 2f + 2f * worker, z, 2, 120);
            clock.Restart();
            foreach (int chunk in dirty) mesh.Build(field, chunk);
            clock.Stop();
            if (step < 8) continue;
            minCount = Math.Min(minCount, dirty.Count);
            maxCount = Math.Max(maxCount, dirty.Count);
            times.Add(clock.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        Console.WriteLine("Pure C# mesh rebuild only: {0} samples, {1}-{2} chunks per sample; median {3:F3} ms, P95 {4:F3} ms, max {5:F3} ms.",
            times.Count,minCount,maxCount,times[times.Count / 2],times[(int)Math.Ceiling(times.Count * .95)-1],times[times.Count-1]);
    }
    static void CheckMesh(WaxField field)
    {
        var edges=new Dictionary<string,int>();
        var normals=new Dictionary<string,WaxPoint>();
        var mesh=new WaxMesh();
        int shared=0;
        for(int chunk=0;chunk<field.ChunksX*field.ChunksY*field.ChunksZ;chunk++)
        {
            mesh.Build(field,chunk);
            var positions=new List<string>();
            for(int i=0;i<mesh.Vertices.Count;i++)
            {
                var p=mesh.Vertices[i]; var n=mesh.Normals[i];
                var id=p.X.ToString("R")+"/"+p.Y.ToString("R")+"/"+p.Z.ToString("R");
                positions.Add(id);
                WaxPoint prev;
                if (normals.TryGetValue(id,out prev)) { Check((n-prev).Length==0,"identical normals at chunk seam"); shared++; }
                normals[id]=n;
                Check(Math.Abs(n.Length-1)<0.0001f,"finite unit normal");
            }
            for(int i=0;i<mesh.Triangles.Count;i+=3)
            {
                int a=mesh.Triangles[i],b=mesh.Triangles[i+1],c=mesh.Triangles[i+2];
                var cross=WaxPoint.Cross(mesh.Vertices[b]-mesh.Vertices[a],mesh.Vertices[c]-mesh.Vertices[a]);
                Check(cross.Length>0.000001f,"no degenerate collider triangle");
                int[] ids={a,b,c};
                for(int j=0;j<3;j++)
                {
                    string v=positions[ids[j]],w=positions[ids[(j+1)%3]];
                    string key=string.CompareOrdinal(v,w)<0?v+":"+w:w+":"+v;
                    int count; edges.TryGetValue(key,out count); edges[key]=count+1;
                }
            }
        }
        Check(shared>0 && edges.Count>0 && edges.Values.All(n=>n==2),"watertight surface across all chunk seams");
    }
}
