using UnityEngine;

namespace WaxMaxing.Play
{
    // One wrist pivot per arm. The tool and the fingers are siblings with a
    // common origin at the shaft. Rotate the offset as well as the object so
    // the heel cannot leave the cuff when a player looks down or sideways.
    internal sealed class WorkerHands
    {
        readonly Transform working,free,rest;
        readonly Quaternion freeBind,restBind;
        readonly Vector3 offset;
        Transform shank,standing;
        int pose=-1;
        internal Transform Tool=>working;
        internal Transform Right=>pose<0?rest:pose==3?standing:shank;
        internal Transform Left=>free;
        internal bool Empty=>pose<0;
        internal int Pose=>pose;
        internal Vector3 Wrist=>working.parent.position;
        internal Quaternion Cuff=>working.parent.rotation;

        internal WorkerHands(Transform root,Transform mesh,Transform left,Transform right)
        {
            Vector3 Joint(string name)=>WorkerToolModels.Seat(mesh,name);
            Transform Socket(Transform bone,Vector3 position)
            {
                var joint=new GameObject("Handfassung").transform;
                joint.SetParent(root,false);
                joint.position=position;
                joint.SetParent(bone,true);
                return joint;
            }
            Transform Open(Transform bone,Transform socket,bool mirror)
            {
                var hand=WorkerToolModels.GloveModel("OpenPalm",socket);
                Vector3 axis=socket.InverseTransformDirection(socket.position-bone.position);
                hand.localRotation=Quaternion.FromToRotation(Vector3.down,axis);
                hand.localScale=new Vector3(mirror?-1.075f:1.075f,1.015f,1.08f);
                return hand;
            }
            var r=Socket(right,Joint("RightWrist"));
            var l=Socket(left,Joint("LeftWrist"));
            free=Open(left,l,true); rest=Open(right,r,false);
            freeBind=free.localRotation;restBind=rest.localRotation;
            working=new GameObject("Werkzeuggriff").transform;
            working.SetParent(r,false);
            working.position=Joint("ToolSeat");
            offset=working.localPosition;
        }

        internal void Aim(Quaternion angle)
        {
            working.SetLocalPositionAndRotation(angle*offset,angle);
        }

        internal void Choose(int kind)
        {
            if(pose==kind) return;
            pose=kind;
            if(kind==3 && !standing) standing=WorkerToolModels.GloveModel("CaseGrip",working);
            if(kind>=0 && kind!=3 && !shank) shank=WorkerToolModels.GloveModel("ShankGrip",working);
            rest.gameObject.SetActive(kind<0);
            if(standing) standing.gameObject.SetActive(kind==3);
            if(shank) shank.gameObject.SetActive(kind>=0 && kind!=3);
        }

        internal void Relax(float step,float cycle,float motion)
        {
            float slack=3.1f*step*motion+1.35f*Mathf.Sin(cycle*1.35f);
            free.localRotation=freeBind*Quaternion.Euler(-slack,7+2*motion,-2);
            if(Empty) rest.localRotation=restBind*Quaternion.Euler(slack,-7-2*motion,2);
        }
    }
}
