using System;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public struct MotorProspect
    {
        public int Total,Honey,Sage,Core;
        public int Seconds(WaxMotor m,MotorJob job,int power)
        {
            int passes=m.PassesFor(job);
            int width=job==MotorJob.Salvage?56:72;
            int depth=job==MotorJob.Salvage?48:40;
            int runs=(depth+m.Swath-1)/m.Swath*passes*(job==MotorJob.Series?3:1);
            // A rough planning aid for one machine, excluding waits for other
            // vehicles at a shared, full hopper. Bare lanes still take travel time.
            return 2+runs*7/10+Math.Max(runs*width/30,Total*5/Math.Max(1,4*power));
        }
    }

    public sealed partial class WaxField
    {
        const int PlotStep=36,SampleStride=4;

        // The garage and the automatic dispatcher use identical geology and
        // reservation rules. Never allocate the launch site or an occupied pad.
        public int Recommend(Economy book,WaxMotor motor,MotorJob job,bool needSage)
        {
            long best=0;
            int pick=-1;
            int heat=motor.HardnessFor(job);
            var landing=book.Landing;
            int width=job==MotorJob.Series?216:72;
            if(!Dunes || job==MotorJob.Salvage || job==MotorJob.None) return -1;
            int passes=motor.PassesFor(job);
            for(int z=20;z<=220;z+=20)
            for(int x=width/2;x<400-width/2+PlotStep;x+=PlotStep)
            {
                var p=MotorPlot.At(job,x,z);
                if(book.Overlap(motor.Slot,p)>=0 || p.Overlaps(landing)) continue;
                bool padHere=false;
                foreach(var pad in book.Pads)
                    if(pad.Placed && p.Overlaps(new MotorPlot(pad.Xcm/25-3,pad.Zcm/25-3,7,7)))
                    { padHere=true; break; }
                if(padHere) continue;
                var sample=Prospect(p,job,heat,SampleStride,passes);
                long score=sample.Total*100L+sample.Honey*40L+sample.Sage*(needSage?300L:85L)+sample.Core*160L;
                if(score>best) { best=score; pick=MotorCommand.Point(p.Left+p.Width/2,p.Near+p.Depth/2); }
            }
            return pick;
        }

        // Read exactly the reach and hardness of the real front tool. This is a
        // read-only probe, including over old workings and partially shaved cells.
        public MotorProspect Prospect(MotorPlot rect,MotorJob job,WaxMotor motor)
        {
            return Prospect(rect,job,motor.HardnessFor(job),1,motor.PassesFor(job));
        }

        // Adjacent candidates share spans of 36 columns. Keep one depth per
        // span for the full map and one for the dispatcher's coarser grid.
        const int SpansPerRow=(DuneWidth+PlotStep-1)/PlotStep;
        struct ProspectSpan
        {
            public int Rows,Wax,Honey,Sage,Core;
        }
        ProspectSpan[] fullSpans,sampleSpans;
        bool[] workedSpans;

        void PrepareProspect()
        {
            workedSpans=new bool[Depth*SpansPerRow];
            // Cuts, restored chunks and imported workings can predate the first survey.
            foreach(var entry in revisions)
            {
                int x,y,z,nx,ny,nz;
                BoundsOfChunk(entry.Key,out x,out y,out z,out nx,out ny,out nz);
                for(int dz=0;dz<nz;dz++)
                for(int i=x/PlotStep;i<=(x+nx-1)/PlotStep;i++)
                    workedSpans[(z+dz)*SpansPerRow+i]=true;
            }
        }

        partial void InvalidateProspect(int x,int z)
        {
            if(workedSpans==null) return;
            int span=z*SpansPerRow+x/PlotStep;
            workedSpans[span]=true;
            if(fullSpans!=null) fullSpans[span].Rows=0;
            if(sampleSpans!=null && z%SampleStride==SampleStride/2 && x%SampleStride==SampleStride/2)
                sampleSpans[(z/SampleStride)*SpansPerRow+x/PlotStep].Rows=0;
        }

        int BandMass(int column,int high,int low,int surface,bool intact)
        {
            if(high<=low) return 0;
            int id=column+(high-1)*Width;
            // Only the original surface cell may be partial in an intact column.
            // In old pits count actual densities, including holes under a solid roof.
            if(intact) return (high-low)*255-(high==surface?255-density[id]:0);
            int sum=0;
            for(int y=high;y>low;y--,id-=Width) sum+=density[id];
            return sum;
        }

        void AddColumn(int x,int z,int rows,bool salvage,bool intact,ref ProspectSpan mass)
        {
            int top=OriginalTop(x,z)+1;
            int floor=salvage?ZeroRow-48:Math.Max(0,top-rows);
            if(top<=floor) return;
            int honey,sage,core;
            geology.LayerCeilings(x,z,ZeroRow,out honey,out sage,out core);
            honey=Math.Max(floor,Math.Min(honey,top));
            sage=Math.Max(floor,Math.Min(sage,honey));
            core=Math.Max(floor,Math.Min(core,sage));
            int column=Index(x,0,z);
            mass.Wax+=BandMass(column,top,honey,top,intact);
            mass.Honey+=BandMass(column,honey,sage,top,intact);
            mass.Sage+=BandMass(column,sage,core,top,intact);
            mass.Core+=BandMass(column,core,floor,top,intact);
        }

        public MotorProspect Prospect(MotorPlot rect,MotorJob job,int hardness,int stride=1,int passes=10)
        {
            if(!Dunes || stride<1 || stride>8 || job==MotorJob.None || rect.Left<0 || rect.Near<0 ||
                rect.Right>Width || rect.Far>Depth || rect.Width<=0 || rect.Depth<=0 || hardness<0) return new MotorProspect();
            bool salvage=job==MotorJob.Salvage;
            int rows=job==MotorJob.Skim?8:passes*4;
            if(!salvage && rows==0) return new MotorProspect();
            if(workedSpans==null) PrepareProspect();
            // A strip in progress has written densities but has yet to notify the field.
            bool pending=motorCells.Count!=0;
            ProspectSpan[] cache=null;
            if(!pending && !salvage && stride==1)
                cache=fullSpans??(fullSpans=new ProspectSpan[Depth*SpansPerRow]);
            if(!pending && !salvage && stride==SampleStride && rect.Left%stride==0 && rect.Near%stride==0)
                cache=sampleSpans??(sampleSpans=new ProspectSpan[(Depth/SampleStride)*SpansPerRow]);
            var mass=new ProspectSpan();
            int offset=stride/2;
            for(int z=rect.Near+offset;z<rect.Far;z+=stride)
            for(int x=rect.Left+offset;x<rect.Right;)
            {
                bool intact=!pending && !workedSpans[z*SpansPerRow+x/PlotStep];
                // Read partial spans, other sampling grids and the L-shaped cut directly.
                if(cache==null || x%PlotStep!=offset || x+PlotStep-stride>=rect.Right)
                {
                    if(!salvage || rect.InSalvageCut(x,z)) AddColumn(x,z,rows,salvage,intact,ref mass);
                    x+=stride;
                    continue;
                }
                int i=(z/stride)*SpansPerRow+x/PlotStep;
                if(cache[i].Rows!=rows)
                {
                    var span=new ProspectSpan { Rows=rows };
                    for(int xx=x;xx<x+PlotStep;xx+=stride) AddColumn(xx,z,rows,false,intact,ref span);
                    cache[i]=span;
                }
                mass.Wax+=cache[i].Wax;
                mass.Honey+=cache[i].Honey;
                mass.Sage+=cache[i].Sage;
                mass.Core+=cache[i].Core;
                x+=PlotStep;
            }
            // Hardness only excludes deeper layers, even where an upper layer is empty.
            int honey=hardness>=1?mass.Honey:0,sage=hardness>=2?mass.Sage:0,core=hardness>=3?mass.Core:0;
            return new MotorProspect { Total=mass.Wax+honey+sage+core,Honey=honey,Sage=sage,Core=core };
        }
    }
}
