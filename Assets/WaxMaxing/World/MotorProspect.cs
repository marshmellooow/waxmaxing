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
            for(int z=20;z<=220;z+=20)
            for(int x=width/2;x<400-width/2+36;x+=36)
            {
                var p=MotorPlot.At(job,x,z);
                if(book.Overlap(motor.Slot,p)>=0 || p.Overlaps(landing)) continue;
                bool padHere=false;
                foreach(var pad in book.Pads)
                    if(pad.Placed && p.Overlaps(new MotorPlot(pad.Xcm/25-3,pad.Zcm/25-3,7,7)))
                    { padHere=true; break; }
                if(padHere) continue;
                var sample=Prospect(p,job,heat,4,motor.PassesFor(job));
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

        public MotorProspect Prospect(MotorPlot rect,MotorJob job,int hardness,int stride=1,int passes=10)
        {
            var p=new MotorProspect();
            if(!Dunes || stride<1 || stride>8 || job==MotorJob.None || rect.Left<0 || rect.Near<0 ||
                rect.Right>Width || rect.Far>Depth || rect.Width<=0 || rect.Depth<=0) return p;
            for(int z=rect.Near+stride/2;z<rect.Far;z+=stride)
            for(int x=rect.Left+stride/2;x<rect.Right;x+=stride)
            {
                if(job==MotorJob.Salvage && !rect.InSalvageCut(x,z)) continue;
                int floor=job==MotorJob.Salvage?ZeroRow-48:OriginalTop(x,z)+1-(job==MotorJob.Skim?8:passes*4);
                for(int y=MotorTop(x,z);y>=Math.Max(0,floor);y--)
                {
                    int units=density[Index(x,y,z)];
                    if(units==0) continue;
                    int type=MaterialAt(x,y,z);
                    if(type>hardness) break;
                    p.Total+=units;
                    if(type==2) p.Sage+=units;
                    if(type==1) p.Honey+=units;
                    if(type==3) p.Core+=units;
                }
            }
            return p;
        }
    }
}
