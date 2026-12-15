using System;

namespace WaxMaxing.Domain
{
    // One connected pocket can be filled from any of its cells. A diagonal touch
    // has no open edge. Keep these small, transient volumes out of the savegame.
    public sealed class MouldFill
    {
        public const int Width=BladeProfile.Columns, Size=Width*BladeProfile.Rows;
        readonly int[] path=new int[Size], chambers=new int[Size];
        readonly float[] levels=new float[Size];
        int pattern, count, source=-1, pathLength;
        public int Pockets { get; private set; }
        public int FilledPockets { get; private set; }
        public bool Full { get { return count>0 && FilledPockets==Pockets; } }
        public float Fraction { get; private set; }
        public float Duration { get { return 1.21f+count*.103f; } }
        public int Bits { get { return pattern; } }
        public float Level(int i) { return (uint)i<Size ? levels[i] : 0; }
        public int Pocket(int i) { return (uint)i<Size ? chambers[i] : 0; }
        public bool IsOpen(int i) { return (uint)i<Size && chambers[i]!=0 && levels[i]<1; }

        void Visit(int cell,ref int visited)
        {
            int mask=1<<cell;
            if((pattern&mask)==0 || (visited&mask)!=0) return;
            visited|=mask;
            path[pathLength++]=cell;
        }

        // Breadth first from the point of impact, through channels with a shared edge.
        void Route(int start)
        {
            if(source==start) return;
            source=start;
            int visited=0;
            pathLength=0;
            Visit(start,ref visited);
            for(int j=0;j<pathLength;j++)
            {
                int i=path[j];
                if(i%Width>0) Visit(i-1,ref visited);
                if(i%Width<Width-1) Visit(i+1,ref visited);
                if(i>=Width) Visit(i-Width,ref visited);
                if(i<Size-Width) Visit(i+Width,ref visited);
            }
        }

        public void Set(BladeProfile profile)
        {
            pattern=profile.Bits;
            count=profile.CellCount;
            source=-1;
            Fraction=0;
            FilledPockets=Pockets=0;
            Array.Clear(levels,0,Size);
            Array.Clear(chambers,0,Size);
            for(int i=0;i<Size;i++)
            {
                if((pattern&(1<<i))==0 || chambers[i]!=0) continue;
                Route(i);
                Pockets++;
                for(int j=0;j<pathLength;j++) chambers[path[j]]=Pockets;
            }
        }

        public bool HasRoom(int cell)
        {
            if((uint)cell>=Size || chambers[cell]==0 || Full) return false;
            for(int i=0;i<Size;i++)
                if(chambers[i]==chambers[cell] && levels[i]<1) return true;
            return false;
        }

        // Fractional cell coordinates, measured from the centre of the bottom left mark.
        public int Closest(float x,float y,float reach)
        {
            int best=-1;
            float cost=reach*reach;
            for(int i=0;i<Size;i++)
            {
                if(!IsOpen(i)) continue;
                float dx=x-i%Width,dy=y-i/Width,d=dx*dx+dy*dy;
                if(d<=cost) { best=i; cost=d; }
            }
            return best;
        }

        void Share(int a,int b,float ratio)
        {
            if(chambers[b]==0) return;
            float amount=(levels[a]-levels[b])*ratio;
            levels[a]-=amount; levels[b]+=amount;
        }

        // Two stable pairwise passes spread the pool without creating any metal.
        // Limiting the substep keeps the flood front close at 30 and 144 frames/s.
        public void Pour(int at,float seconds)
        {
            if(!HasRoom(at) || !(seconds>0) || float.IsInfinity(seconds)) return;
            Route(at);
            float left=Math.Min(seconds,Duration);
            while(left>0)
            {
                float dt=Math.Min(1f/90,left);
                left-=dt;
                float amount=dt*count/Duration;
                for(int j=0;j<pathLength && amount>0;j++)
                {
                    int i=path[j];
                    float add=Math.Min(1-levels[i],amount);
                    levels[i]+=add;
                    amount-=add;
                }
                float balance=dt*11;
                for(int j=0;j<pathLength;j++)
                {
                    int i=path[j];
                    if(i%Width<Width-1) Share(i,i+1,balance);
                    if(i<Size-Width) Share(i,i+Width,balance);
                }
                if(amount>0) break;
            }
            float remaining=0;
            for(int j=0;j<pathLength;j++) remaining+=1-levels[path[j]];
            if(remaining<.0001f)
            {
                for(int j=0;j<pathLength;j++) levels[path[j]]=1;
                FilledPockets++;
            }
            float total=0;
            for(int i=0;i<Size;i++) total+=levels[i];
            Fraction=Full?1:total/count;
        }
    }
}
