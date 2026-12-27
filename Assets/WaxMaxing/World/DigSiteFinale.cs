using System;
using System.Collections.Generic;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public sealed class FinaleSurvey
    {
        public bool Revealed {get; internal set;}
        public bool Ready {get; internal set;}
        public readonly int[] ZonePercent=new int[3];
        public readonly WaxPoint[] ZoneTargets;
        public readonly string[] ZoneNames={"Einstieg freilegen","Tanks freilegen","Startschacht räumen"};

        public FinaleSurvey() : this(MotorPlot.Landing(0)) { }
        internal FinaleSurvey(MotorPlot landing)
        {
            float x=landing.Left*WaxField.Cell,z=landing.Near*WaxField.Cell;
            ZoneTargets=new[]{new WaxPoint(x+2,-10,z+9),new WaxPoint(x+10,-10,z+9),new WaxPoint(x+10,-5,z+3)};
        }
    }

    public sealed partial class DigSite
    {
        // The access gallery and energy bay both meet the shaft that contains the ship.
        // Heights are rows from the bottom, with half-open ranges in all three directions.
        sealed class Region
        {
            public readonly int X0,Y0,Z0,X1,Y1,Z1,Threshold;
            readonly Dictionary<int,int> removed=new Dictionary<int,int>();
            readonly Dictionary<int,int[]> previousLayers=new Dictionary<int,int[]>();
            readonly int[] removedByLayer;
            int[] originalByLayer;
            int originalMass;
            public int WorstLayer;
            public int TotalRemoved;
            public Region(int x0,int y0,int z0,int x1,int y1,int z1,int threshold,bool shaft=false)
            {
                X0=x0;Y0=y0;Z0=z0;X1=x1;Y1=y1;Z1=z1;Threshold=threshold;
                if(shaft) removedByLayer=new int[y1-y0];
            }
            public int Measure(WaxField w,int since)
            {
                int dim=WaxField.Chunk;
                if(originalMass==0)
                {
                    if(removedByLayer!=null) originalByLayer=new int[Y1-Y0];
                    for(int y=Y0;y<Y1;y++)
                    {
                        int rowMass=(Z1-Z0)*(X1-X0)*255;
                        if(w.Dunes)
                        {
                            rowMass=0;
                            for(int z=Z0;z<Z1;z++) for(int x=X0;x<X1;x++) rowMass+=w.InitialDensity(x,y,z);
                        }
                        originalMass+=rowMass;
                        if(originalByLayer!=null) originalByLayer[y-Y0]=rowMass;
                    }
                    if(originalMass==0) return 100;
                }
                for(int cz=Z0/dim;cz<=(Z1-1)/dim;cz++)
                for(int cy=Y0/dim;cy<=(Y1-1)/dim;cy++)
                for(int cx=X0/dim;cx<=(X1-1)/dim;cx++)
                {
                    int key=w.ChunkId(cx,cy,cz),rev=w.ChunkRevision(key);
                    if(rev==0 || (since>=0 && rev<=since)) continue;
                    int mass=0,previous;
                    int[] layers=null;
                    if(removedByLayer!=null)
                    {
                        if(!previousLayers.TryGetValue(key,out layers)) previousLayers.Add(key,layers=new int[dim]);
                        for(int y=Math.Max(Y0,cy*dim);y<Math.Min(Y1,(cy+1)*dim);y++)
                        { removedByLayer[y-Y0]-=layers[y%dim]; layers[y%dim]=0; }
                    }
                    for(int z=Math.Max(Z0,cz*dim);z<Math.Min(Z1,(cz+1)*dim);z++)
                    for(int y=Math.Max(Y0,cy*dim);y<Math.Min(Y1,(cy+1)*dim);y++)
                    {
                        int row=0;
                        for(int x=Math.Max(X0,cx*dim);x<Math.Min(X1,(cx+1)*dim);x++)
                            row+=(w.Dunes?w.InitialDensity(x,y,z):255)-w.GetDensity(x,y,z);
                        mass+=row;
                        if(layers!=null) { layers[y%dim]+=row; removedByLayer[y-Y0]+=row; }
                    }
                    removed.TryGetValue(key,out previous);
                    TotalRemoved+=mass-previous; removed[key]=mass;
                }
                int progress=(int)Math.Min(100,TotalRemoved*10000L/((long)originalMass*Threshold));
                WorstLayer=-1;
                if(removedByLayer!=null)
                {
                    for(int i=0;i<removedByLayer.Length;i++)
                    {
                        if(originalByLayer[i]==0) continue;
                        int clearance=(int)(removedByLayer[i]*10000L/(originalByLayer[i]*55L));
                        if(clearance<progress) { progress=clearance; WorstLayer=Y0+i; }
                    }
                }
                return progress;
            }
            public WaxPoint WorkPoint(WaxField f,WaxPoint previous)
            {
                int px=(int)(previous.X/WaxField.Cell),py=f.ZeroRow+(int)Math.Floor(previous.Y/WaxField.Cell),pz=(int)(previous.Z/WaxField.Cell);
                if((WorstLayer<0 || WorstLayer==py) && SurfaceCell(f,px,py,pz)) return previous;
                int best=int.MaxValue,bx=(X0+X1)/2,by=WorstLayer<0?(Y0+Y1)/2:WorstLayer,bz=(Z0+Z1)/2;
                int y0=WorstLayer<0?Y0:WorstLayer, y1=WorstLayer<0?Y1:WorstLayer+1;
                for(int z=Z0;z<Z1;z++) for(int y=y0;y<y1;y++) for(int x=X0;x<X1;x++)
                {
                    int dx=x-px,dy=y-py,dz=z-pz,distance=dx*dx+dy*dy+dz*dz;
                    if(distance<best && SurfaceCell(f,x,y,z)) { best=distance; bx=x;by=y;bz=z; }
                }
                return new WaxPoint((bx+.5f)*WaxField.Cell,(by+.5f-f.ZeroRow)*WaxField.Cell,(bz+.5f)*WaxField.Cell);
            }
            static bool SurfaceCell(WaxField f,int x,int y,int z)
            {
                return f.GetDensity(x,y,z)>0 && (f.GetDensity(x+1,y,z)==0 || f.GetDensity(x-1,y,z)==0 ||
                    f.GetDensity(x,y+1,z)==0 || y>0 && f.GetDensity(x,y-1,z)==0 ||
                    f.GetDensity(x,y,z+1)==0 || f.GetDensity(x,y,z-1)==0);
            }
        }
        Region[] finalZones;
        public readonly MotorPlot Landing;
        readonly FinaleSurvey survey,concealed;
        int surveyedRevision=-1;
        public WaxPoint RevealTarget { get { return field.LayoutSeed==0?new WaxPoint(7.125f,-10.625f,24.125f):
            new WaxPoint(Landing.Left*WaxField.Cell+10.125f,-10.625f,Landing.Near*WaxField.Cell+3.125f); } }

        Region[] LaunchZones()
        {
            int y=field.ZeroRow-48,x=Landing.Left,z=Landing.Near;
            return new[]{new Region(x,y,z+24,x+24,y+16,z+48,75),
                new Region(x+24,y,z+24,x+56,y+16,z+48,80),new Region(x+24,y,z,x+56,field.Height,z+24,85,true)};
        }

        // Always start on a fresh field. A developer preview never excavates the caller's world.
        internal static WaxField FinaleRehearsal() { return FinaleRehearsal(WaxField.DuneSeed(261214)); }
        internal static WaxField FinaleRehearsal(int seed)
        {
            if(!WaxField.IsDuneSeed(seed)) seed=WaxField.DuneSeed(261214);
            var world=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,seed);
            var site=new DigSite(world,6);
            site.finalZones=site.LaunchZones();
            foreach(var zone in site.finalZones)
                world.ClearPreviewZone(zone.X0,zone.Y0,zone.Z0,zone.X1,zone.Y1,zone.Z1);
            if(!site.Survey(true).Ready) throw new InvalidOperationException("Der Startplatz ist noch nicht frei.");
            return world;
        }

        // A cut just outside the half-open box can expose a face inside it.
        static bool ChangedSince(WaxField w,int since,int x0,int y0,int z0,int x1,int y1,int z1)
        {
            if(since<0) return true;
            const int dim=WaxField.Chunk;
            int cx0=Math.Max(0,x0-1)/dim, cx1=Math.Min(w.Width-1,x1)/dim;
            int cy0=Math.Max(0,y0-1)/dim, cy1=Math.Min(w.Height-1,y1)/dim;
            int cz0=Math.Max(0,z0-1)/dim, cz1=Math.Min(w.Depth-1,z1)/dim;
            for(int cz=cz0;cz<=cz1;cz++)
            for(int cy=cy0;cy<=cy1;cy++)
            for(int cx=cx0;cx<=cx1;cx++)
                if(w.ChunkRevision(w.ChunkId(cx,cy,cz))>since) return true;
            return false;
        }

        public FinaleSurvey Survey(bool enabled)
        {
            if(!enabled) return concealed;
            if(surveyedRevision==field.Revision) return survey;
            return UpdateSurvey();
        }

        FinaleSurvey UpdateSurvey()
        {
            if(field.Width<Landing.Right || (!field.Dunes && field.Height!=48) || field.Depth<Landing.Far) return concealed;
            int since=surveyedRevision;
            surveyedRevision=field.Revision;
            if(surveyedRevision<since) since=-1; // Refresh all touched chunks if the counter wraps.
            // Scan the enclosed hull, never a cleared cell over the entrance or tanks.
            if(!survey.Revealed)
            {
                int x0=Landing.Left+28, y0=field.ZeroRow-48+3, z0=Landing.Near+3;
                int x1=x0+24, y1=y0+4, z1=z0+19;
                if(!ChangedSince(field,since,x0,y0,z0,x1,y1,z1)) return survey;
                for(int z=z0;z<z1 && !survey.Revealed;z++)
                for(int y=y0;y<y1 && !survey.Revealed;y++)
                for(int x=x0;x<x1;x++)
                {
                    if(field.GetDensity(x,y,z)!=0) continue;
                    // The nose, tail and side samples include tunnel approaches from every normal direction.
                    if(field.GetDensity(x+1,y,z)==0 || field.GetDensity(x-1,y,z)==0 ||
                       field.GetDensity(x,y+1,z)==0 || field.GetDensity(x,y-1,z)==0 ||
                       field.GetDensity(x,y,z+1)==0 || field.GetDensity(x,y,z-1)==0) { survey.Revealed=true; break; }
                }
                if(!survey.Revealed) return survey;
                since=-1; // Include work done before the hull was discovered.
            }
            if(finalZones==null) finalZones=LaunchZones();
            bool ready=true;
            for(int i=0;i<finalZones.Length;i++)
            {
                if(survey.ZonePercent[i]==100) continue; // Mining can only remove wax.
                var zone=finalZones[i];
                if(ChangedSince(field,since,zone.X0,zone.Y0,zone.Z0,zone.X1,zone.Y1,zone.Z1))
                {
                    survey.ZonePercent[i]=zone.Measure(field,since);
                    if(survey.ZonePercent[i]==100) continue;
                    survey.ZoneTargets[i]=zone.WorkPoint(field,survey.ZoneTargets[i]);
                }
                ready=false;
            }
            survey.Ready=ready; return survey;
        }
    }
}
