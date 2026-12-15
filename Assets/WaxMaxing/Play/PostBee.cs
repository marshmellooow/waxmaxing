using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // Local guide. Every target is chosen from the replicated world. This cosmetic
    // actor never harvests for the player, obstructs a ray or changes the host state.
    public sealed class PostBee : MonoBehaviour
    {
        Transform left,right;
        Vector3 velocity,lastTarget;
        float nextChoice,launchAt=-1000,baseSize=1.1f;
        int target=-1;
        bool started;
        public Transform Body { get; private set; }
        public int Pilot { get; private set; }
        static readonly string[] Bodies={"CourierBee","Swift","Lady","Moth"};
        static readonly string[] Wings={"SilkWing","SwiftWing","LadyWing","MothWing"};
        static readonly Vector3[] Shoulder={new Vector3(.042f,.113f,-.046f),new Vector3(.057f,.033f,-.006f),
            new Vector3(.029f,.061f,-.012f),new Vector3(.041f,.018f,-.033f)};
        static readonly float[] Frequency={63,81,39,12};
        static readonly float[] Stroke={36,43,23,37};
        static readonly float[] Cant={21,17,29,26};
        static readonly float[] Rates={2.7f,4.35f,2.18f,1.76f};

        public void Build(int pilot=0)
        {
            if(Body && Pilot==pilot) return;
            var old=Body;
            Pilot=pilot;
            Body=WorkerToolModels.Scenery(Bodies[pilot],transform).transform;
            if(old)
            {
                Body.SetPositionAndRotation(old.position,old.rotation);
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            Body.localScale=Vector3.one*1.1f;
            for(int i=0;i<2;i++)
            {
                var w=WorkerToolModels.Scenery(Wings[pilot],Body).transform;
                var anchor=Shoulder[pilot];
                if(i==0) anchor.x=-anchor.x;
                w.localPosition=anchor;
                if(i==0) { left=w; w.localScale=new Vector3(-1,1,1); }
                else right=w;
            }
            Flap(0,false);
        }

        internal void Flap(float time,bool steady)
        {
            float phase=time*Frequency[Pilot];
            float beat=steady?0:Mathf.Sin(phase);
            float lift=Cant[Pilot]+Stroke[Pilot]*beat;
            float twist=steady?0:Mathf.Cos(phase)*(Pilot==1?23:Pilot==3?8:3);
            left.localRotation=Quaternion.Euler(twist,6,-lift);
            right.localRotation=Quaternion.Euler(twist,-6,lift);
        }

        public void Follow(Vector3[] blooms,Economy book,Vector3 feet,bool full,Vector3? marker,bool steady)
        {
            float now=Time.time;
            bool lost=target>=0 && (book.Picked(target/3)&(1<<(target%3)))!=0;
            if(lost) launchAt=now;
            if(now>=nextChoice || lost)
            {
                nextChoice=now+.26f;
                int pick=-1;
                float best=float.MaxValue;
                for(int i=0;i<blooms.Length;i++)
                {
                    if((book.Picked(i/3)&(1<<(i%3)))!=0) continue;
                    float d=(blooms[i]-feet).sqrMagnitude;
                    if(i==target) d*=.63f;
                    if(d<best) { best=d;pick=i; }
                }
                target=pick;
            }
            Vector3 destination=full?Workshop.Furnace+Vector3.up*.83f:
                marker??(target>=0?blooms[target]:Workshop.Terminal);
            var toward=Vector3.ProjectOnPlane(destination-feet,Vector3.up);
            var side=Vector3.Cross(Vector3.up,toward.normalized);
            float distance=toward.magnitude;
            float beats=steady?0:Mathf.Sin(now*Rates[Pilot]);
            float dance=steady?0:Mathf.Sin(now*1.27f+.31f);
            float jump=steady?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01((now-launchAt)/1.13f));
            var goal=destination+Vector3.up*(.803f+.107f*beats+.712f*jump)+side*(.56f+.24f*dance);
            // On longer errands it flies a little ahead. Keeping to the side leaves
            // the reticle clear and avoids flying between an active tool and the cut.
            if((full || marker.HasValue) && distance>4)
                goal=feet+toward.normalized*3.1f+side*(1.021f+.16f*dance)+Vector3.up*(1.88f+.107f*beats);
            // Look ahead at shoulder height. A ridge between the operator and
            // the next waypoint should lift the pilot, never swallow it.
            if(marker.HasValue || full)
            {
                Vector3 ray=goal-(feet+Vector3.up*1.52f);
                if(Physics.Raycast(feet+Vector3.up*1.52f,ray.normalized,out var wall,ray.magnitude,
                    (1<<8)|(1<<9),QueryTriggerInteraction.Ignore))
                    goal=wall.point+wall.normal*.28f+Vector3.up*.63f;
            }
            if(!started)
            {
                Body.position=goal; lastTarget=goal; started=true;
                var heading=feet+Vector3.up*1.52f-goal;
                if(heading.sqrMagnitude>.0001f) Body.rotation=Quaternion.LookRotation(heading);
            }
            if((lastTarget-goal).sqrMagnitude>4 && !steady) launchAt=now;
            lastTarget=goal;
            var where=Body.position;
            float rise=Mathf.Clamp01((now-launchAt)*4);
            float delta=Time.deltaTime*rise;
            var aim=delta>0?Vector3.SmoothDamp(where,goal,ref velocity,steady?.57f:Pilot==1?.207f:.29f,7.61f,delta):where;
            if((aim-feet).sqrMagnitude<1.6f) aim+=side*Time.deltaTime;
            Body.position=aim;
            var look=Vector3.Lerp(feet+Vector3.up*1.47f-aim,velocity,Mathf.Clamp01(velocity.magnitude*.34f));
            look.y=Mathf.Clamp(look.y,-.89f,.89f);
            if(look.sqrMagnitude>.0001f)
            {
                var face=Quaternion.LookRotation(look)*Quaternion.Euler(0,0,dance*9);
                Body.rotation=Quaternion.Slerp(Body.rotation,face,1-Mathf.Exp(-10*Time.deltaTime));
            }
            Flap(now,steady);
            float scale=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,1.23f,Vector3.Distance(feet+Vector3.up*1.52f,aim)));
            baseSize=1.08f*scale;
            Body.localScale=Vector3.one*baseSize;
        }

        public void ClearSight(Transform eye)
        {
            if(!Body) return;
            var delta=Body.position-eye.position;
            float range=delta.magnitude;
            float along=Vector3.Dot(delta,eye.forward);
            float side=(delta-eye.forward*along).magnitude;
            float cover=along>0?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.51f,side)):1;
            float near=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.87f,2.1f,range));
            Body.localScale=Vector3.one*(baseSize*cover*near);
        }
    }
}
