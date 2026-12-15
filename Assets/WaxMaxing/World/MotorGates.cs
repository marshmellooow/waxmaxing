using System;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    // An optional slalom across actual wax. Only the host chooses gates. A
    // credited cut on the swept path of the blade is required to score one.
    public sealed partial class MotorWorks
    {
        static void PassGate(Economy book,WaxField field,WaxMotor m,float dx,float dz)
        {
            float x=m.GateX-m.X,z=m.GateZ-m.Z;
            float t=Math.Max(0,Math.Min(1,-(x*dx+z*dz)/(dx*dx+dz*dz)));
            x+=t*dx; z+=t*dz;
            if(x*x+z*z>m.GateRadius*m.GateRadius) return;
            m.Gates++; m.Streak++;
            m.BestStreak=Math.Max(m.BestStreak,m.Streak);
            if(m.Streak%3==0)
            {
                m.GoldMs=WaxMotor.GoldDuration;
                m.Charge=3000;
            }
            NextGate(book,field,m);
        }

        static void NextGate(Economy book,WaxField field,WaxMotor m)
        {
            float bend=m.Streak==0?0:((m.Gates&1)==0?1:-1)*(26+(m.Gates*7%21));
            float height=field.MotorGround(m.X,m.Z);
            var landing=book.Landing;
            int hardness=book.Phase==1?1:m.Slot==2 && book.FinaleUnlocked?3:2;
            float minCost=float.MaxValue;
            // Keep the first goal straight ahead. When the wall is close, bend
            // the next stretch into the valley, away from deep pits and claims.
            for(int i=0;i<24;i++)
            {
                int turn=i%12;
                float change=bend+(turn%2==0?1:-1)*((turn+1)/2)*30;
                float yaw=(m.Heading+change+720)%360;
                double radians=yaw*Math.PI/180;
                float span=i<12?12:8;
                float x=m.X+span*(float)Math.Sin(radians),z=m.Z+span*(float)Math.Cos(radians);
                if(x<3 || x>97 || z<3 || z>57) continue;
                float depth;
                int layer=field.MotorLayer(x,z,out depth);
                if(layer<0 || layer>hardness) continue;
                var box=new MotorPlot((int)(x*4)-8,(int)(z*4)-8,17,17);
                float rise=Math.Abs(field.MotorGround(x,z)-height);
                float cost=turn+Math.Min(5,rise)*.39f+depth*.5f+(i>=12?3:0);
                if(box.Overlaps(landing) || book.Overlap(m.Slot,box)>=0) cost+=28;
                // A parked vehicle can hide an otherwise valid gate. Sample
                // both the line of sight over a ridge and the whole approach.
                float dx=x-m.X,dz=z-m.Z;
                for(int s=0;s<Economy.MotorCount;s++)
                {
                    if(s==m.Slot) continue;
                    var other=book.Motor(s);
                    if(other.UnlockPhase>book.Phase) continue;
                    float ox=other.X-m.X,oz=other.Z-m.Z;
                    float projection=Math.Max(.26f,Math.Min(1,(ox*dx+oz*dz)/(span*span)));
                    ox-=dx*projection; oz-=dz*projection;
                    if(ox*ox+oz*oz<24) cost+=32;
                }
                float end=field.MotorGround(x,z);
                for(int k=1;k<5;k++)
                {
                    float u=k*.2f;
                    float land=field.MotorGround(m.X+dx*u,m.Z+dz*u);
                    float slope=land-(height+(end-height)*u);
                    if(slope>.75f || slope< -2.5f) cost+=5;
                }
                if(cost>=minCost) continue;
                minCost=cost;
                m.GateX=x; m.GateZ=z; m.GateYaw=yaw;
            }
            if(minCost==float.MaxValue) { m.ResetLine(false); return; }
            m.GateMs=WaxMotor.GateDuration;
        }
    }
}
