using System;
using System.Collections.Generic;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    // One instance per live host world. Motors never run on a guest or on a load screen.
    public sealed partial class MotorWorks
    {
        const int Step=50;
        int remainder,freightClock,nextSource;
        long dispatchAt;
        WaxField surveyField;
        DigSite launch;
        public long ElapsedMs { get; private set; }
        public Action<string,UpgradeId> Purchased;
        public int NextPickup { get { return 2000-freightClock-remainder; } }
        public bool StepFleet(Economy book,WaxField field,int ms)
        {
            if(ms<0 || ms>60000) throw new ArgumentOutOfRangeException("ms");
            if(!book.MotorPool || !field.Dunes) return false;
            remainder+=ms;
            bool changed=false;
            while(remainder>=Step)
            {
                remainder-=Step;
                ElapsedMs+=Step;
                if(book.CheckPlan()) changed=true;
                if(book.Plan.Status==PlanStatus.Working)
                {
                    book.Plan.ElapsedMs+=Step;
                    if(ElapsedMs>=dispatchAt)
                    {
                        Dispatch(book,field);
                        dispatchAt=ElapsedMs+1000;
                    }
                    changed=true;
                }
                for(int slot=0;slot<Economy.MotorCount;slot++)
                {
                    var m=book.Motor(slot);
                    if(book.Plan.Status==PlanStatus.Paused && book.Plan.Assigned(slot)) continue;
                    if(m.Charge<3000 && !m.Push) { m.Charge=Math.Min(3000,m.Charge+20); changed=true; }
                    if(!m.Busy) continue;
                    changed=true;
                    if(m.Pilot!=null)
                    {
                        m.LeaseMs-=Step;
                        if(m.LeaseMs<=0) { m.Detach(); continue; }
                        // A dropped input packet must not keep an unattended blade moving.
                        if(m.LeaseMs<=4400) { m.Throttle=m.Steer=0; m.Drill=m.Push=false; }
                    }
                    if(m.Paused) continue;
                    if(m.LiftMs>0) { m.LiftMs=Math.Max(0,m.LiftMs-Step); m.Speed=0; continue; }
                    if(m.Pilot!=null) Drive(book,field,m,ElapsedMs%100==0);
                    else if(m.Working && ElapsedMs%100==0) Plot(book,field,m);
                    // Settle after each motor so simultaneous passes cannot
                    // overshoot a fixed order by one or two entire cuts.
                    if(book.Plan.Active) book.CheckPlan();
                }
                freightClock+=Step;
                if(freightClock>=2000)
                {
                    freightClock=0;
                    if(book.CollectFreight(nextSource)>0) changed=true;
                    book.AdvancePurchases(Purchased);
                    nextSource=(nextSource+1)%book.FreightSources;
                }
            }
            return changed;
        }

        void Dispatch(Economy book,WaxField field)
        {
            var plan=book.Plan;
            if(plan.WithSalvage && book.Phase>=5)
            {
                if(!book.FinaleUnlocked) return;
                // The normal launch survey decides when work is done, including
                // cuts made by hand and in other jobs. A blocked site simply waits.
                if(surveyField!=field) { launch=new DigSite(field,6); surveyField=field; }
                if(launch.Survey(true).Ready) book.ClosePlan(PlanStatus.Reached);
                else book.DispatchSalvage();
                return;
            }
            bool occupied=false;
            // Fill at most one seat each second. Prefer the largest unlocked
            // scraper, then add the others as the workshop expands.
            for(int i=Economy.MotorCount-1;i>=0;i--)
            {
                var m=book.Motor(i);
                if(!plan.Includes(i) || book.Phase<m.UnlockPhase) continue;
                if(m.Job!=MotorJob.None || m.Busy || m.Full) { occupied=true; continue; }
                bool sage=plan.Research && book.Extracted(2)<book.PlanSage(plan.Goal);
                int point=field.Recommend(book,m,MotorJob.Quarry,sage);
                if(point>=0 && book.Dispatch(i,point)) return;
            }
            if(!occupied) book.ClosePlan(PlanStatus.Exhausted);
        }

        static float Towards(float value,float target,float step)
        {
            return value<target?Math.Min(value+step,target):Math.Max(value-step,target);
        }
        static void Drive(Economy book,WaxField field,WaxMotor m,bool cutStep)
        {
            if(m.GoldLine && !m.Full)
            {
                m.GoldMs=Math.Max(0,m.GoldMs-Step);
                m.GateMs=Math.Max(0,m.GateMs-Step);
                if(m.GateMs==0)
                {
                    m.Streak=0;
                    NextGate(book,field,m);
                }
            }
            m.Milling=m.Blade && m.Drill && !m.Full;
            m.Turbo=!m.Milling && m.Push && m.Throttle>0 && m.Charge>=Step;
            if(m.Turbo) m.Charge-=Step;
            float aim=m.MaxSpeed*m.Throttle*.01f*(m.Milling?.29f:m.Turbo?1.58f:m.Throttle<0?.66f:1f);
            float slew=m.Throttle==0 || aim*m.Speed<0?2.45f:1.55f;
            m.Speed=Towards(m.Speed,aim,slew*.5f);
            m.Heading=(m.Heading+m.Steer*(.145f-.018f*m.Slot)*.5f*(m.Turbo?.64f:1f)+360)%360;
            double radians=m.Heading*Math.PI/180;
            float fx=(float)Math.Sin(radians),fz=(float)Math.Cos(radians);
            float x=m.X,z=m.Z;
            m.X=Math.Max(.125f,Math.Min(99.875f,x+fx*m.Speed*.05f));
            m.Z=Math.Max(.125f,Math.Min(59.875f,z+fz*m.Speed*.05f));
            if(!m.HasSample) { m.SampleX=x; m.SampleZ=z; m.HasSample=true; }
            if(!cutStep) return;
            float dx=m.X-m.SampleX,dz=m.Z-m.SampleZ;
            m.SampleX=m.X; m.SampleZ=m.Z;
            float travel=(float)Math.Sqrt(dx*dx+dz*dz);
            if(travel<.001f) m.Speed=0;
            m.HardStop=false;
            if(!m.Blade || m.Full || (travel<.001f && !m.Milling)) { m.Runup=Math.Max(0,m.Runup-4); return; }
            int power=book.MotorPower(m.Slot)*(m.Turbo?16:m.Milling?13:10)/100;
            if(!m.Milling) power+=power*m.FlowBonus/100;
            if(m.GoldMs>0) power+=power/2;
            int start=m.Stored;
            field.SweepMotor(book,m,Math.Min(power,m.Capacity-m.Stored),fx,fz,dx,dz,travel);
            if(m.GoldLine && m.Stored>start && travel>.06f) PassGate(book,field,m,dx,dz);
            // Hold a clean line at speed for a stronger pass. The bonus raises
            // the blade budget only. Each extra unit still comes out of the dune.
            m.Runup=!m.Milling && travel>.22f && m.Stored-start>=power/2?
                Math.Min(50,m.Runup+1):Math.Max(0,m.Runup-3);
        }

        static void Plot(Economy book,WaxField field,WaxMotor m)
        {
            m.Speed=0;
            if(m.Full) return;
            if(m.TurningMs>0)
            {
                m.TurningMs-=100;
                if(m.TurningMs<=0) { m.TurningMs=0; m.Align(); }
                return;
            }
            int budget=Math.Min(book.PilotPower(m.Slot)/10,m.Capacity-m.Stored);
            if(book.Plan.Assigned(m.Slot) && !book.Plan.Research)
                budget=(int)Math.Min(budget,book.PlanTarget(book.Plan.Goal)-book.Plan.Output);
            m.HardStop=false;
            // Keep the mill over the same strip until all its available mass is
            // accounted for. Crossing bare ground is faster, never a teleport.
            for(int i=0;i<3 && budget>0;i++)
            {
                m.Align();
                int before=m.Stored;
                bool complete=field.MillStrip(book,m,budget);
                budget-=m.Stored-before;
                if(!complete) break;
                m.Speed+=2.5f;
                m.Stripe++;
                if(m.Stripe>=m.Total)
                {
                    book.FinishRoute(m); break;
                }
                if(m.Stripe%m.PerPlot==0)
                {
                    m.Align(); m.LiftMs=WaxMotor.LiftTime; m.Speed=0; break;
                }
                if(m.Stripe%m.Length==0)
                {
                    m.TurningMs=700; m.Speed=0; break;
                }
            }
            field.FinishMotorCut();
        }
    }

    public sealed partial class WaxField
    {
        readonly List<int> motorCells=new List<int>(128);
        int OriginalTop(int x,int z) { return Dunes?Math.Min(Height-1,ZeroRow+geology.TopRow(x,z)):Height-1; }
        int MotorTop(int x,int z)
        {
            int y=OriginalTop(x,z);
            int i=Index(x,y,z);
            while(y>=0 && density[i]==0) { y--; i-=Width; }
            return y;
        }
        // Ground under a runner, including partially shaved cells and deep old pits.
        public float MotorGround(float px,float pz)
        {
            int x=Math.Max(0,Math.Min(Width-1,(int)(px/Cell)));
            int z=Math.Max(0,Math.Min(Depth-1,(int)(pz/Cell)));
            int y=MotorTop(x,z);
            return y<0?-ZeroRow*Cell:(y-ZeroRow+density[Index(x,y,z)]/255f)*Cell;
        }
        // Live sensor directly below the blade. This also follows other players'
        // cuts and distinguishes a missing layer from an untouched surface.
        public int MotorLayer(float px,float pz,out float depth)
        {
            int x=Math.Max(0,Math.Min(Width-1,(int)(px/Cell)));
            int z=Math.Max(0,Math.Min(Depth-1,(int)(pz/Cell)));
            int y=MotorTop(x,z);
            depth=Math.Max(0,(OriginalTop(x,z)+1-ZeroRow)*Cell-MotorGround(px,pz));
            return y<0?-1:MaterialAt(x,y,z);
        }
        internal void FinishMotorCut()
        {
            if(motorCells.Count==0) return;
            Commit(motorCells);
            motorCells.Clear();
        }
        bool PlaneColumn(Economy book,WaxMotor motor,int x,int z,int floor,int hardness,ref int budget)
        {
            for(int y=MotorTop(x,z);y>=floor;y--)
            {
                int cell=Index(x,y,z);
                int old=density[cell];
                if(old==0) continue;
                int material=MaterialAt(x,y,z);
                if(material>hardness) { motor.HardStop=true; return true; }
                if(budget<=0 || motorCells.Count>=512) return false;
                int cut=Math.Min(old,budget);
                book.BookCut(motor,material,cut);
                density[cell]=(byte)(old-cut);
                motorCells.Add(cell);
                budget-=cut;
                if(old!=cut) return false;
                hotUntil.Remove(cell);
            }
            return true;
        }

        internal bool MillStrip(Economy book,WaxMotor m,int budget)
        {
            bool salvage=m.Job==MotorJob.Salvage;
            int x,z0,z1,dir;
            m.NextStrip(out x,out z0,out z1,out dir);
            int hardness=m.HardnessFor(m.Job);
            for(int z=z0;z<z1;z++)
            {
                // Leave the cliff west of the launch shaft intact. The pilot opens
                // the shaft, the energy bay and the entrance from the surface.
                if(salvage && !m.Area.InSalvageCut(x,z)) continue;
                int floor=salvage?Height-4*(m.Bench+1):OriginalTop(x,z)+1-4*(m.Bench+1);
                if(!PlaneColumn(book,m,x,z,Math.Max(0,floor),hardness,ref budget)) return false;
            }
            return true;
        }

        internal void SweepMotor(Economy book,WaxMotor m,int budget,float fx,float fz,float dx,float dz,float travel)
        {
            float cx=m.X-dx*.5f,cz=m.Z-dz*.5f;
            float half=m.Swath*Cell*.5f, nose=Math.Max(m.Milling?.32f:.135f,travel*.5f+.055f);
            float rx=Math.Abs(fz)*half+Math.Abs(fx)*nose,rz=Math.Abs(fx)*half+Math.Abs(fz)*nose;
            int minX=Math.Max(0,(int)((cx-rx)/Cell)),maxX=Math.Min(Width-1,(int)((cx+rx)/Cell));
            int minZ=Math.Max(0,(int)((cz-rz)/Cell)),maxZ=Math.Min(Depth-1,(int)((cz+rz)/Cell));
            int hardness=book.Phase==1?1:m.Slot==2 && book.FinaleUnlocked?3:2;
            // Spread a pass across the full blade, even when only a sliver of room
            // remains. This keeps fast diagonals from cutting just the left corner.
            int share=Math.Max(1,(int)(budget*Cell*Cell/(4*half*nose)));
            for(int z=minZ;z<=maxZ && budget>0;z++)
            for(int x=minX;x<=maxX && budget>0;x++)
            {
                float a=(x+.5f)*Cell-cx,b=(z+.5f)*Cell-cz;
                if(Math.Abs(a*fz-b*fx)>half || Math.Abs(a*fx+b*fz)>nose) continue;
                int allowance=Math.Min(share,budget),remaining=allowance;
                PlaneColumn(book,m,x,z,0,hardness,ref remaining);
                budget-=allowance-remaining;
            }
            FinishMotorCut();
        }
    }
}
