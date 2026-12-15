using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        sealed class Runner
        {
            readonly Transform bed,drum;
            readonly Transform[] wheels=new Transform[4];
            readonly Vector3[] mounts=new Vector3[4];
            readonly float[] travel=new float[4];
            Vector3 position,destination,direction;
            Quaternion frame=Quaternion.identity;
            float lift,roll,scan,slope,pitch,support,ride;
            internal bool Engaged;
            internal bool Rolling=>Engaged || lift>0;
            internal float Spin=>roll;

            internal Runner(Transform collector)
            {
                bed=WorkerToolModels.Scenery("RunnerBed",collector).transform;
                drum=WorkerToolModels.Scenery("RunnerDrum",bed).transform;
                drum.localPosition=new Vector3(0,.118f,.415f);
                for(int i=0;i<4;i++)
                {
                    var tyre=WorkerToolModels.Scenery("RunnerWheel",bed).transform;
                    mounts[i]=new Vector3(i%2==0?-.364f:.364f,.132f,i<2?-.238f:.119f);
                    tyre.localPosition=mounts[i]; wheels[i]=tyre;
                }
            }

            internal void Guide(Vector3 pos,Vector3 course,bool fresh)
            {
                destination=pos;
                if(fresh || !Rolling)
                {
                    position=pos;
                    if(fresh) { lift=0; pitch=slope=0; bed.gameObject.SetActive(false); }
                }
                Engaged=course.sqrMagnitude>.01f;
                if(Engaged)
                {
                    direction=course;
                    if(lift==0) frame=Quaternion.LookRotation(direction);
                }
            }

            void Measure(float time)
            {
                if(time<scan) return;
                scan=time+.12f;
                var yaw=Quaternion.LookRotation(direction);
                float fore=0,bow=0,upper=-1,second=-1;
                for(int i=0;i<wheels.Length;i++)
                {
                    var at=position+yaw*mounts[i]+Vector3.up*.72f;
                    float h=Physics.Raycast(at,Vector3.down,out var hit,1.5f,1<<9,QueryTriggerInteraction.Ignore)?
                        Mathf.Clamp(.852f-hit.distance,-.18f,.39f):-.18f;
                    if(h>upper) { second=upper; upper=h; } else if(h>second) second=h;
                    travel[i]=h;
                    fore+=(i<2?-h:h);
                    bow+=(i%2==0?-h:h);
                }
                support=Mathf.Clamp(second,-.07f,.34f);
                slope=Mathf.Clamp(Mathf.Atan2(bow*.5f,.728f)*Mathf.Rad2Deg,-14,14);
                pitch=Mathf.Clamp(-Mathf.Atan2(fore*.5f,.357f)*Mathf.Rad2Deg,-18,18);
            }

            internal float Pose(float time,ref Vector3 home,ref Quaternion orientation,bool calm)
            {
                float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
                var old=position;
                position=Vector3.MoveTowards(position,destination,dt*Mathf.Max(.81f,(destination-position).magnitude*5));
                float travelled=Vector3.Distance(position,old);
                roll=Mathf.Repeat(roll+travelled/.13f*Mathf.Rad2Deg,360);
                lift=Mathf.MoveTowards(lift,Engaged || travelled>.001f?1:0,dt*3.1f);
                float open=lift*lift*(3-2*lift);
                if(bed.gameObject.activeSelf!=(lift>0)) bed.gameObject.SetActive(lift>0);
                if(lift<=0) return 0;
                Measure(time);
                var desired=Quaternion.LookRotation(direction)*Quaternion.Euler(pitch,0,slope);
                frame=Quaternion.RotateTowards(frame,desired,dt*286);
                orientation=Quaternion.Slerp(orientation,frame,open);
                ride=Mathf.MoveTowards(ride,support,dt*1.4f);
                home=position+orientation*Vector3.up*(.20f*open)+Vector3.up*(ride*open);
                bed.localPosition=Vector3.down*(.20f*open);
                bed.localScale=new Vector3(.35f+.65f*open,open,.35f+.65f*open);
                for(int i=0;i<wheels.Length;i++)
                {
                    var m=mounts[i];
                    float tilt=(orientation*m).y-m.y;
                    float rest=m.y+Mathf.Clamp(travel[i]-ride-tilt,-.046f,.041f);
                    wheels[i].localPosition=new Vector3(m.x,
                        Mathf.MoveTowards(wheels[i].localPosition.y,rest,dt*.57f),m.z);
                    wheels[i].localRotation=Quaternion.Euler(roll,0,0);
                }
                drum.localRotation=Quaternion.Euler(-roll*(calm?1:2),0,0);
                return open;
            }
        }

        internal float DrumSpin(int index)
        {
            if(!pads.TryGetValue(index,out var p) || p.Rover==null) return -1;
            return p.Rover.Spin;
        }
    }
}
