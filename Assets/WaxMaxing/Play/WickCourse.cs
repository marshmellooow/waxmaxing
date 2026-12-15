using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // The seed fixes the plan of each seam. Its exposed strands settle onto the current excavation.
    sealed class WickCourse
    {
        readonly WaxField field;
        readonly Vector3[][] paths={new Vector3[23],new Vector3[23],new Vector3[41]};
        int revision=-1;
        public Vector3 Root => paths[0][0];
        public Vector3 Knot => paths[0][22];
        public Vector3 Gate(bool deep) => Point(deep?2:1,deep?.26f:.43f);
        public Vector3 End(bool deep) => Point(deep?2:1,1);

        public WickCourse(WaxField field,int slot)
        {
            this.field=field;
            var random=new System.Random(unchecked(field.Seed*733+slot*65537));
            float x=slot==0?8f+Unit(random)*3.2f:14+(slot-1)*16+Unit(random)*4;
            float z=slot==0?4.2f+Unit(random)*2.6f:12+Unit(random)*33;
            float yaw=(slot==0?0:Unit(random)*3.8f)+Unit(random)*.65f-.325f;
            var forward=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
            var side=new Vector3(forward.z,0,-forward.x)*(random.Next(2)==0?1:-1);
            var start=new Vector3(x,0,z);
            float bend=.32f+Unit(random)*.38f;
            var knot=start+forward*3.15f;
            for(int leg=0;leg<3;leg++)
            {
                var path=paths[leg];
                for(int i=0;i<path.Length;i++)
                {
                    float t=i/(float)(path.Length-1);
                    if(leg==0) path[i]=start+forward*(3.15f*t)+side*(Mathf.Sin(t*Mathf.PI)*bend);
                    else if(leg==1) path[i]=knot+forward*(2.6f*t)+side*(-2.55f*t-Mathf.Sin(t*Mathf.PI)*bend);
                    else path[i]=knot+forward*(6.15f*t)+side*(4.4f*t+Mathf.Sin(t*Mathf.PI*1.65f)*1.08f);
                }
            }
            Settle();
        }
        static float Unit(System.Random random) => (float)random.NextDouble();

        public void Settle()
        {
            if(revision==field.Revision) return;
            foreach(var path in paths)
            for(int i=0;i<path.Length;i++)
            {
                Vector3 p=path[i];
                float initial=field.InitialSurfaceY(p.x,p.z);
                int x=Mathf.FloorToInt(p.x/WaxField.Cell),z=Mathf.FloorToInt(p.z/WaxField.Cell);
                int top=Mathf.Min(field.Height-1,field.ZeroRow+Mathf.FloorToInt(initial/WaxField.Cell)+1);
                float y=(-field.ZeroRow+.5f)*WaxField.Cell;
                for(int row=top;row>=0;row--)
                {
                    int density=field.GetDensity(x,row,z);
                    if(density<8) continue;
                    y=density==field.InitialDensity(x,row,z) && field.InitialDensity(x,row+1,z)==0?
                        initial:Mathf.Min(initial,(row-field.ZeroRow+.5f+density/255f)*WaxField.Cell);
                    break;
                }
                p.y=y+.043f; path[i]=p;
            }
            revision=field.Revision;
        }
        public Vector3 Point(int leg,float progress)
        {
            var path=paths[leg];
            float f=Mathf.Clamp01(progress)*(path.Length-1);
            int a=Mathf.FloorToInt(f);
            return Vector3.LerpUnclamped(path[a],path[Mathf.Min(a+1,path.Length-1)],f-a);
        }
        public Vector3 Band(bool deep,float t)
        {
            float fork=deep?.30f:.47f;
            return t<fork?Point(0,t/fork):Point(deep?2:1,(t-fork)/(1-fork));
        }
    }
}
