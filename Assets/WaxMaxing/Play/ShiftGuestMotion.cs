using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Vector3 broadcastFeet;
        Quaternion broadcastView;
        bool broadcastBurn;
        int broadcastTool=-1;
        float heartbeatAt;

        // Send at up to 20 Hz while moving, four times a second when idle.
        // An idle heartbeat must not delay the first frame of a jump or turn.
        void SendMovement()
        {
            float now=Time.unscaledTime;
            var feet=rig.transform.position;
            var view=PlayAim;
            if(now<heartbeatAt && now<nextLookPresence && broadcastBurn==rig.Thrusting && broadcastTool==selected &&
                (broadcastFeet-feet).sqrMagnitude<.000025f && Quaternion.Angle(view,broadcastView)<.25f) return;
            nextPose=now+.05f;
            heartbeatAt=now+.25f;
            broadcastFeet=feet; broadcastView=view; broadcastTool=selected; broadcastBurn=rig.Thrusting;
            net.SendPresence(PoseBytes());
        }

        // A single bad sample is discarded immediately, but the client keeps
        // predicting. Correct only a sustained disagreement, at most twice/s.
        static bool CorrectionDue(Visitor v,float now)
        {
            if(v.InvalidSince<0) v.InvalidSince=now;
            return now>=v.CorrectAt && now-v.InvalidSince>=.115f;
        }

        static float HighestCoast(float jumpHeight,float elapsed)
        {
            // The first airborne packet is already part-way through the arc.
            // Find the highest point compatible with that observation. The
            // entire ascent is bounded by the apex, never by height at t=0.
            const float g=WorkerRig.Gravity;
            float peakTime=Mathf.Sqrt(2*jumpHeight/g);
            float fall=Mathf.Max(0,elapsed-.16f-peakTime);
            float free=Mathf.Min(fall,WorkerRig.FallLimit/g);
            return jumpHeight-.5f*g*free*free-WorkerRig.FallLimit*(fall-free);
        }

        bool AllowGuestStep(string id,Visitor v,Pose pose,Vector3 step,float now,float dt)
        {
            var person=economy.Get(id);
            float speed=person.TravelSpeed+(Stage>=6 && economy.FindEffect(id)==PocketWax.Glide?4.6f:0f);
            float jump=person.JumpHeight,up=Mathf.Sqrt(2*WorkerRig.Gravity*jump);
            // Bound displacement by elapsed host time even when several samples
            // arrive on the same frame. Falling cannot fund a faster ascent.
            v.WalkCredit=Mathf.Min(speed*.60f,v.WalkCredit+dt*(speed+.18f));
            v.LiftCredit=Mathf.Min(up*.60f,v.LiftCredit+dt*(up+.25f));
            v.FallCredit=Mathf.Min(WorkerRig.FallLimit*.60f,v.FallCredit+dt*WorkerRig.FallLimit);
            float walk=new Vector2(step.x,step.z).magnitude;
            if(walk>v.WalkCredit || step.y>v.LiftCredit || -step.y>v.FallCredit) return false;
            if(step.sqrMagnitude>.00001f && Physics.SphereCast(v.Feet+Vector3.up*.93f,.18f,
                step.normalized,out _,step.magnitude,SolidSurfaces,QueryTriggerInteraction.Ignore)) return false;
            var p=pose.Feet;
            bool grounded=Physics.Raycast(p+Vector3.up*.23f,Vector3.down,.39f,SolidSurfaces,QueryTriggerInteraction.Ignore);
            if(grounded)
            {
                v.JetLeft=v.LastGroundAt<=0?person.JetSeconds:Mathf.Min(person.JetSeconds,v.JetLeft+1.35f*dt);
                v.LastGroundAt=now; v.GroundHeight=p.y; v.CoastY=p.y; v.AirSince=0; v.FallSpeed=0;
            }
            else
            {
                float start=v.AirSince>0?v.AirSince:now;
                float floor=v.GroundHeight, coast=v.AirSince>0?v.CoastY:floor;
                // Buffered jumps may touch down and lift off between two
                // samples. Require a real landing surface on the travelled path.
                if(v.FallSpeed>1 && step.y>0 && now-start>.25f && !pose.Thrusting)
                {
                    var origin=v.Feet+new Vector3(step.x*.5f,.15f,step.z*.5f);
                    float gap=Mathf.Min(.25f,dt+.08f);
                    float reach=Mathf.Min(1.3f,.23f+v.FallSpeed*gap+.5f*WorkerRig.Gravity*gap*gap);
                    if(Physics.Raycast(origin,Vector3.down,out var hit,reach,SolidSurfaces,QueryTriggerInteraction.Ignore) &&
                        hit.normal.y>.55f && p.y-hit.point.y<=up*(dt+.12f)+.10f)
                    {
                        start=now; floor=coast=hit.point.y;
                    }
                }
                float fuel=v.JetLeft;
                if(pose.Thrusting)
                {
                    if(person.JetSeconds<=0 || fuel<=-.10f) return false;
                    fuel-=dt;
                }
                float gainedByJet=(person.JetSeconds-Mathf.Max(0,fuel))*WorkerRig.JetSpeed;
                if(p.y>floor+jump+gainedByJet+.28f) return false;
                if(!pose.Thrusting && p.y>coast+HighestCoast(jump,now-start)+.28f) return false;
                v.GroundHeight=floor;
                v.CoastY=pose.Thrusting?p.y:coast;
                v.AirSince=pose.Thrusting?now:start;
                v.JetLeft=fuel;
                // A sample pair straddling a landing and the next take-off
                // can have nearly identical heights. Keep the observed descent
                // until we see an ascent, thrust or actual contact. Otherwise
                // the near-zero net velocity hides a valid buffered jump.
                if(step.y>0 || pose.Thrusting) v.FallSpeed=0;
                else if(step.y<0) v.FallSpeed=Mathf.Max(v.FallSpeed,
                    Mathf.Min(WorkerRig.FallLimit,-step.y/Mathf.Max(.025f,dt)));
            }
            v.WalkCredit-=walk;
            v.LiftCredit-=Mathf.Max(0,step.y);
            v.FallCredit-=Mathf.Max(0,-step.y);
            return true;
        }
    }
}
