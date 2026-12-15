using System;
using UnityEngine;

namespace WaxMaxing.Play
{
    [DefaultExecutionOrder(30)]
    public sealed class WorkerStride : MonoBehaviour
    {
        internal Transform PackMount { get; set; }
        internal WorkerHands Hands {get;set;}
        int gripKind;
        float gripPitch,gripYaw;
        internal void AimGrip(float pitch,float yaw=0)
        {
            gripPitch=Mathf.Clamp(pitch,-89,89);
            gripYaw=Mathf.Clamp(yaw,-40,40);
        }
        bool skating,braking;
        float lean,glide,brake;
        internal float GlideWeight=>glide;
        internal void Skate(bool active,bool stop)
        {
            if(active && !skating)
            {
                left.PrepareRunner(transform);
                right.PrepareRunner(transform);
            }
            skating=active;
            braking=active && stop;
        }
        bool onMark;
        float salute,syllable;
        Joint jaw;
        bool voiced;
        internal void Talk(float vowel,float wave)
        {
            onMark=true; syllable=vowel; salute=wave;
        }
        internal void CrewPose(bool planted,float time=0)
        {
            onMark=planted;
            if(onMark && skating)
            {
                skating=braking=false; glide=lean=brake=0;
                left.SkatePose(transform,0,0,0); right.SkatePose(transform,0,0,0);
            }
            salute=planted?Mathf.SmoothStep(0,1,(time-.025f)/.066f)*(1-Mathf.SmoothStep(0,1,(time-.153f)/.072f)):0;
        }
        struct Joint
        {
            readonly Transform bone;
            readonly Quaternion rest;
            readonly Vector3 restPosition;

            public Joint(Transform[] bones,string name)
            {
                bone=Array.Find(bones,b=>b.name==name);
                if(!bone) throw new InvalidOperationException("Fehlendes Gelenk: "+name);
                rest=bone.localRotation;
                restPosition=bone.localPosition;
            }

            public void ResetHeight() { bone.localPosition=restPosition; }
            public Vector3 Position => bone.position;
            public Quaternion Rotation => bone.rotation;
            public void Rotate(Quaternion rotation) { bone.rotation=rotation; }
            public void Translate(Vector3 offset) { bone.position+=offset; }
            public Vector3 BindPoint(Vector3 world) { return bone.InverseTransformPoint(world); }
            public Vector3 WorldPoint(Vector3 local) { return bone.TransformPoint(local); }

            public void Pose(Transform facing,float pitch,float yaw=0,float roll=0)
            {
                // FBX joint axes also differ between left and right bones.
                var parent=bone.parent;
                var forward=parent.InverseTransformDirection(facing.forward);
                var right=parent.InverseTransformDirection(facing.right);
                var up=parent.InverseTransformDirection(facing.up);
                bone.localRotation=Quaternion.AngleAxis(roll,forward)*Quaternion.AngleAxis(yaw,up)
                    *Quaternion.AngleAxis(pitch,right)*rest;
            }
        }

        sealed class Limb
        {
            readonly Joint thigh,shin,foot,arm,forearm;
            readonly bool toolSide;
            readonly Vector3 palmAxis;
            readonly Vector3[] sole;
            readonly float upper,lower;
            readonly Quaternion restAnkle;
            readonly Vector3 ankle;
            readonly Vector3 binding;
            Transform runner;
            Vector3 footTarget,groundNormal=Vector3.up;
            Quaternion soleAngle;
            float ground,tuck;

            public Limb(Transform[] bones,bool right,Transform facing)
            {
                toolSide=right;
                string side=right?"Right":"Left";
                thigh=new Joint(bones,"Thigh"+side);
                shin=new Joint(bones,"Shin"+side);
                foot=new Joint(bones,"Foot"+side);
                arm=new Joint(bones,"UpperArm"+side);
                forearm=new Joint(bones,"Forearm"+side);
                // The right glove wraps the tool shaft and points along +Z in the
                // bind pose, whereas the free glove hangs below the elbow.
                palmAxis=Quaternion.Inverse(forearm.Rotation)*facing.TransformDirection(
                    right?new Vector3(.024f,-.044f,.201f):new Vector3(.006f,-.223f,.054f));
                upper=Vector3.Distance(thigh.Position,shin.Position);
                lower=Vector3.Distance(shin.Position,foot.Position);
                ankle=facing.InverseTransformPoint(foot.Position);
                restAnkle=Quaternion.Inverse(facing.rotation)*foot.Rotation;
                binding=foot.BindPoint(facing.TransformPoint(new Vector3(ankle.x,.004f,.02f)));
                // Contact samples follow the heel, toes and lugs of the exported boot.
                float x=right?.108f:-.108f;
                sole=new[]{new Vector3(x,.009f,-.089f),new Vector3(x,.009f,.180f),
                    new Vector3(x-.069f,.0035f,-.067f),new Vector3(x+.069f,.0035f,-.067f),
                    new Vector3(x-.069f,.0035f,.133f),new Vector3(x+.069f,.0035f,.133f)};
                for(int i=0;i<sole.Length;i++) sole[i]=foot.BindPoint(facing.TransformPoint(sole[i]));
            }

            public float ContactHeight(Transform facing)
            {
                float lowest=float.MaxValue;
                foreach(var point in sole)
                    lowest=Mathf.Min(lowest,facing.InverseTransformPoint(foot.WorldPoint(point)).y);
                return lowest;
            }

            // Stance moves opposite to the character. During recovery the toe clears
            // the next tread. Sampling the sole centre keeps the heel off the hillside.
            public float PlaceBoot(Transform facing,float phase,float motion,Vector3 heading,float air,float dt,
                float glide,float lean,float brake)
            {
                float swing=Mathf.Sin(phase)*motion, up=Mathf.Max(0,Mathf.Cos(phase))*motion;
                var stride=new Vector3(heading.x*.164f,0,heading.z*.269f)*swing;
                float side=toolSide?1:-1;
                stride.x=side*Mathf.Max(-.052f,side*stride.x);
                var anchor=ankle+stride;
                anchor.x+=glide*side*(.041f+.069f*brake);
                anchor.z+=glide*side*(.069f+.096f*lean);
                anchor.y+=glide*.058f;
                var probe=facing.TransformPoint(new Vector3(anchor.x,0,anchor.z+.043f));
                bool hit=Physics.Raycast(probe+Vector3.up*.367f,Vector3.down,out var step,.69f,
                    (1<<8)|(1<<9),QueryTriggerInteraction.Ignore) && step.normal.y>.54f;
                float delta=hit?Mathf.Clamp(step.point.y-probe.y,-.224f,.247f):0;
                Vector3 normal=hit?Vector3.RotateTowards(Vector3.up,step.normal,.404f,0):Vector3.up;
                float blend=1-Mathf.Exp(-dt*30);
                ground=Mathf.Lerp(ground,delta,blend);
                groundNormal=Vector3.Lerp(groundNormal,normal,blend).normalized;
                tuck=Mathf.MoveTowards(tuck,hit?air:1,dt*7);
                float flex=Mathf.Max(tuck,air);
                float toe=up*up;
                anchor.z+=flex*(toolSide?-.124f:.11f);
                anchor.y+=ground*(1-flex)+toe*.127f+flex*(toolSide?.117f:.164f);
                var tilt=Quaternion.Slerp(Quaternion.FromToRotation(Vector3.up,groundNormal),
                    Quaternion.identity,Mathf.Max(flex,up));
                var twist=Quaternion.Euler(13*toe+flex*(toolSide?22:5),side*1.6f+heading.x*motion*8,0);
                if(glide>.001f)
                {
                    float yaw=Mathf.Clamp(Mathf.Atan2(heading.x,Mathf.Max(.12f,heading.z))*Mathf.Rad2Deg,-56,56);
                    twist=Quaternion.Slerp(twist,Quaternion.Euler(-8*flex,yaw-13*side*brake,-lean*7),glide);
                }
                soleAngle=tilt*facing.rotation*twist*restAnkle;
                var heel=facing.TransformVector(new Vector3(0,ankle.y,-.043f));
                footTarget=facing.TransformPoint(anchor)+tilt*heel-heel;
                Vector3 diff=thigh.Position-footTarget;
                float length=upper+lower-.0022f;
                return Mathf.Sqrt(Mathf.Max(.001f,length*length-diff.x*diff.x-diff.z*diff.z))-diff.y;
            }

            public void BendKnee(Transform facing)
            {
                var hip=thigh.Position;
                Vector3 ray=footTarget-hip;
                float length=Mathf.Clamp(ray.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.0001f);
                var dir=ray.normalized;
                var bend=Vector3.ProjectOnPlane(facing.forward+facing.right*(toolSide?.072f:-.072f),dir).normalized;
                float along=(upper*upper-lower*lower+length*length)/(2*length);
                var knee=dir*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                thigh.Rotate(Quaternion.FromToRotation(shin.Position-hip,knee)*thigh.Rotation);
                shin.Rotate(Quaternion.FromToRotation(foot.Position-shin.Position,dir*length-knee)*shin.Rotation);
                foot.Rotate(soleAngle);
            }
            public void Wave(Transform facing,float amount,float clock)
            {
                var fore=new Vector3(.097f*Mathf.Sin(10.7f*clock),.231f,.043f);
                Raise(facing,new Vector3(-.193f,.101f,.135f),fore,amount);
            }

            void Raise(Transform facing,Vector3 upperDirection,Vector3 lowerDirection,float blend)
            {
                Quaternion start=arm.Rotation;
                var up=Quaternion.FromToRotation(forearm.Position-arm.Position,facing.TransformDirection(upperDirection));
                arm.Rotate(up*start);
                Quaternion elbow=forearm.Rotation;
                var flex=Quaternion.FromToRotation(elbow*palmAxis,facing.TransformDirection(lowerDirection));
                forearm.Rotate(Quaternion.Slerp(Quaternion.identity,flex,blend)*elbow);
                arm.Rotate(Quaternion.Slerp(Quaternion.identity,up,blend)*start);
            }

            // A palm is presented by rolling the forearm about its long axis.
            // Both the knitted cuff and the glove follow the same bone, so
            // the wrist stays seated while the inside of the hand turns up.
            public void TurnPalm(WorkerHands hands,float amount)
            {
                var axis=forearm.Position-hands.Wrist;
                forearm.Rotate(Quaternion.AngleAxis(56*amount,axis)*forearm.Rotation);
            }

            public void Celebrate(Transform facing,bool airborne,float lift)
            {
                var side=toolSide?1:-1;
                Raise(facing,new Vector3(side*(.141f+.016f*lift),.194f+.021f*lift,.082f),
                      new Vector3(side*(.013f+.024f*lift),.23f,-.012f),1);
                if(!airborne) return;
                thigh.Pose(facing,toolSide?-21:6,0,side*10);
                shin.Pose(facing,toolSide?33:47);
                foot.Pose(facing,toolSide?11:21);
            }

            public void PrepareRunner(Transform facing)
            {
                if(runner) return;
                runner=WorkerToolModels.Scenery("Skate",facing).transform;
                runner.gameObject.SetActive(false);
            }
            public void SkatePose(Transform facing,float glide,float carve,float brake)
            {
                if(glide<.001f)
                {
                    if(runner && runner.gameObject.activeSelf) runner.gameObject.SetActive(false);
                    return;
                }
                PrepareRunner(facing);
                if(!runner.gameObject.activeSelf) runner.gameObject.SetActive(true);
                runner.SetPositionAndRotation(foot.WorldPoint(binding),foot.Rotation*Quaternion.Inverse(restAnkle));
                runner.localScale=new Vector3(glide,glide,Mathf.SmoothStep(0,1,glide));
                if(!toolSide)
                {
                    arm.Pose(facing,glide*(14+carve*10+brake*16),-12*glide,glide*(-39-12*carve));
                    forearm.Pose(facing,-18*glide,0,-12*glide);
                }
            }

            // Split an aimed stroke across the shoulder, elbow and wrist.
            // Recompute from the current animated cuff every frame, preserving
            // both the gesture and the requested final direction of the tool.
            internal void Aim(WorkerHands hands,float pitch,float yaw)
            {
                if(!toolSide || hands==null || hands.Empty) return;
                var cuff=hands.Cuff;
                var inv=Quaternion.Inverse(cuff);
                var elbow=Quaternion.Euler(pitch*.68f,yaw*.56f,0);
                var shoulder=Quaternion.Euler(pitch*(pitch<0?.23f:.052f),yaw*.19f,0);
                var bind=forearm.Rotation;
                arm.Rotate(cuff*shoulder*inv*arm.Rotation);
                forearm.Rotate(cuff*elbow*inv*bind);
                hands.Aim(Quaternion.Inverse(elbow)*Quaternion.Euler(pitch,yaw,0));
            }

            public void Pose(Transform facing,float t,float motion,float breath,Vector3 reach,Vector3 edge,float flying,bool unarmed)
            {
                float swing=Mathf.Sin(t);
                float lift=Mathf.Max(0,Mathf.Cos(t));
                float hip=-23*swing*motion-flying*(toolSide?11:17);
                float knee=lift*31*motion+flying*(toolSide?16:24);
                thigh.Pose(facing,hip);
                shin.Pose(facing,knee);
                foot.Pose(facing,(-hip-knee)*.72f-3*lift*motion);
                float shoulder=toolSide ? -reach.z*95-reach.y*98 : reach.z*24;
                bool carrying=toolSide && !unarmed;
                arm.Pose(facing,(carrying?8:16)*swing*motion+breath*(toolSide?.65f:1.15f)+shoulder,
                    toolSide?edge.y*.35f:0,toolSide?-edge.z*.22f:0);
                // The right elbow is bent around a handle in the bind pose. Let it rest when trying on clothes.
                float elbow=toolSide && unarmed?48f:0;
                forearm.Pose(facing,elbow-(carrying?5:11)*lift*motion-breath*.55f+(toolSide?edge.x*.75f:0),
                    0,toolSide?edge.z*.48f:0);
            }
        }

        // A glance holds its target between short saccades. The head begins to follow
        // after the eyes have landed, and the pupils compensate for its rotation.
        static readonly Vector3[] Fixations={
            new Vector3(0,0,0), new Vector3(.94f,-29,-6), new Vector3(1.69f,-23,-4),
            new Vector3(2.24f,0,0), new Vector3(3.64f,31,9), new Vector3(4.54f,23,4),
            new Vector3(5.08f,0,0), new Vector3(6.28f,4,18), new Vector3(6.82f,0,0)
        };
        Joint pelvis,chest,head,eyeLeft,eyeRight,lidLeft,lidRight,flame;
        Limb left,right;
        Vector3 previous,look,direction=Vector3.forward;
        Vector2 neckAngles,eyeAngles;
        float speed,phase,idleClock,previewClock,attentionTime,glanceOffset,glanceSide;
        float workTime=1,jetLean,fanTime=1,tipTime=1,airborne,heave;
        int workingTool;
        bool jetActive;
        bool initialized,preview,playback;

        public void Configure(Transform[] skeleton,bool glanceRightFirst)
        {
            pelvis=new Joint(skeleton,"Pelvis");
            chest=new Joint(skeleton,"Chest");
            head=new Joint(skeleton,"Head");
            flame=new Joint(skeleton,"Flame");
            voiced=Array.Exists(skeleton,b=>b.name=="Jaw");
            if(voiced) jaw=new Joint(skeleton,"Jaw");
            eyeLeft=new Joint(skeleton,"EyeLeft"); eyeRight=new Joint(skeleton,"EyeRight");
            lidLeft=new Joint(skeleton,"LidLeft"); lidRight=new Joint(skeleton,"LidRight");
            left=new Limb(skeleton,false,transform);
            right=new Limb(skeleton,true,transform);
            speed=phase=idleClock=previewClock=attentionTime=0;
            neckAngles=eyeAngles=Vector2.zero; look=Vector3.zero;
            glanceOffset=Mathf.Repeat(GetInstanceID()*.371f,8);
            glanceSide=glanceRightFirst?-1:1;
            previous=transform.position;
            initialized=true;
            preview=false;
        }

        // Drives the same bones as live play from the locker-room preview or a fixed capture clock.
        public void PreviewPose(float elapsed,float walking,float turnPalm=0)
        {
            preview=true;
            if(initialized)
            {
                Pose(elapsed*Mathf.PI*2,elapsed,Mathf.Clamp01(walking),Mathf.Clamp(elapsed-previewClock,0,.25f));
                if(turnPalm>0 && Hands!=null && Hands.Empty) right.TurnPalm(Hands,turnPalm);
            }
            previewClock=elapsed;
        }

        // A still photograph has its own motion sample. Never move or re-pose a
        // playing worker. Use an unarmed, planted copy of the same dressed rig.
        internal void Photograph(Vector3 lens,int stance,int position)
        {
            float t=.48f+position*.292f;
            LookDirection(lens-(transform.position+Vector3.up*1.52f));
            CrewPose(true,stance==0?.113f:0);
            preview=true;
            for(int i=0;i<3;i++) Pose(0,t,0,.24f);
            if(stance==0 || stance==3) return;
            bool jump=stance==2;
            float shift=Mathf.Sin(t*4.83f);
            left.Celebrate(transform,jump,shift);
            right.Celebrate(transform,jump,-shift);
            if(jump)
            {
                chest.Pose(transform,-4,shift*9,shift*6);
                pelvis.Translate(Vector3.up*(.37f+.071f*shift));
            }
        }

        public void LookDirection(Vector3 worldDirection)
        {
            if(worldDirection.sqrMagnitude<.0001f) { ClearLookDirection(); return; }
            var next=worldDirection.normalized;
            if(Vector3.Dot(look,next)<.9994f) attentionTime=0;
            look=next;
        }

        public void ClearLookDirection() { look=Vector3.zero; attentionTime=0; }

        Vector2 Glance(float clock,float transition)
        {
            float t=Mathf.Repeat(clock,8);
            int i=Fixations.Length-1;
            while(i>0 && Fixations[i].x>t) i--;
            Vector3 a=Fixations[Mathf.Max(0,i-1)], b=Fixations[i];
            float blend=Mathf.SmoothStep(0,1,(t-b.x)/transition);
            return new Vector2(Mathf.Lerp(a.y,b.y,blend)*glanceSide,Mathf.Lerp(a.z,b.z,blend));
        }

        static float Blink(float clock,float start)
        {
            float t=Mathf.Repeat(clock,8)-start;
            return Mathf.SmoothStep(0,1,t/.085f)*(1-Mathf.SmoothStep(0,1,(t-.105f)/.14f));
        }

        void PoseFace(float clock,float dt,float motion,float pitch,float yaw,float roll)
        {
            float time=clock+(preview?0:glanceOffset);
            Vector2 aim=Vector2.zero;
            float roaming=1-.62f*motion;
            if(look.sqrMagnitude>.5f)
            {
                var local=transform.InverseTransformDirection(look);
                aim=new Vector2(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-Mathf.Asin(Mathf.Clamp(local.y,-1,1))*Mathf.Rad2Deg);
                attentionTime+=dt;
                roaming*=.38f*Mathf.SmoothStep(0,1,(attentionTime-1.6f)/1.1f);
            }
            var delayed=aim*.59f+Glance(time-.12f,.29f)*(.31f*roaming);
            delayed.x=Mathf.Clamp(delayed.x,-43,43); delayed.y=Mathf.Clamp(delayed.y,-29,36);
            neckAngles=Vector2.Lerp(neckAngles,delayed,1-Mathf.Exp(-dt/.145f));
            head.Pose(transform,pitch+neckAngles.y-1.6f*syllable,yaw+neckAngles.x,roll-1.7f*syllable);
            if(voiced) jaw.Pose(transform,syllable*5.2f);
            // The wick is planted in the wax. Only the two nested flames lean
            // in the slipstream and flutter at a second, slower frequency.
            flame.Pose(transform,-15*motion+2.9f*Mathf.Sin(time*5.73f),0,
                4.7f*Mathf.Sin(time*4.15f)+2.2f*Mathf.Sin(time*9.73f));
            var eyes=aim+Glance(time,.10f)*roaming-neckAngles;
            eyes.x=Mathf.Clamp(eyes.x,-25,25); eyes.y=Mathf.Clamp(eyes.y,-16,16);
            eyeAngles=Vector2.Lerp(eyeAngles,eyes,1-Mathf.Exp(-dt/.032f));
            eyeLeft.Pose(transform,eyeAngles.y,eyeAngles.x+.8f);
            eyeRight.Pose(transform,eyeAngles.y,eyeAngles.x-.8f);
            float blink=Mathf.Max(Blink(time,2.13f),Blink(time,5.91f));
            lidLeft.Pose(transform,blink*80); lidRight.Pose(transform,blink*80);
        }

        internal void ConfirmStroke(int tool)
        {
            if(tool==workingTool && workTime<ToolGesture.For(tool).Duration) return;
            workingTool=tool; workTime=ToolGesture.For(tool).ContactTime;
        }

        internal void Jetting(bool active) { jetActive=active; }
        internal void ConfirmSweep() { fanTime=ToolGesture.FanContact; }
        Transform ladle,ladleBowl,heldTool;
        float ladleAt=-2;
        internal Transform TipLoad(Transform hand,Transform tool)
        {
            if(!hand) return null;
            if(!ladle) ladle=WorkerToolModels.CreateLadle(hand,out ladleBowl);
            ladleAt=Time.time; tipTime=0;
            ladle.gameObject.SetActive(true);
            HoldTool(tool);
            return ladleBowl;
        }
        internal void HoldTool(Transform tool,int kind=-1)
        {
            if(kind>=0) gripKind=kind;
            heldTool=tool;
            Hands?.Choose(tipTime<.77f?0:heldTool?gripKind:-1);
            if(heldTool && tipTime<.77f) heldTool.gameObject.SetActive(false);
        }

        internal void PlaybackPose(TrialEcho line,float seconds,int tool,float stepTime)
        {
            if(!initialized) return;
            playback=true;
            var before=line.At(seconds-.05f,out _);
            var after=line.At(seconds+.05f,out _);
            var d=after.Feet-before.Feet;
            float lift=d.y;
            d.y=0;
            direction=d.sqrMagnitude>.0001f?transform.InverseTransformDirection(d.normalized):Vector3.forward;
            workingTool=tool;
            workTime=line.ContactClock(seconds,2,ToolGesture.For(tool).ContactTime);
            fanTime=line.ContactClock(seconds,4,ToolGesture.FanContact);
            bool ground=Physics.Raycast(transform.position+Vector3.up*.26f,Vector3.down,.46f,
                (1<<8)|(1<<9),QueryTriggerInteraction.Ignore);
            airborne=jetActive || !ground?1:Mathf.Clamp01(Mathf.Abs(lift)*2);
            jetLean=jetActive?1:0;
            float walk=Mathf.Clamp01(d.magnitude/.28f)*(1-.8f*airborne);
            Pose(line.DistanceAt(seconds)*2.95f,seconds,walk,stepTime);
        }

        void LateUpdate()
        {
            float dt=Time.unscaledDeltaTime;
            if(!initialized || preview || playback || dt<=0) return;
            var move=transform.position-previous;
            previous=transform.position;
            move.y=0;
            if(move.sqrMagnitude>.0000001f && move.sqrMagnitude<7.29f)
                direction=Vector3.Lerp(direction,transform.InverseTransformDirection(move.normalized),1-Mathf.Exp(-dt*18));
            else if(speed<.08f) direction=Vector3.forward;
            AdvancePose(dt,move.magnitude);
        }

        internal void AdvancePose(float dt,float distance)
        {
            if(dt<=0 || !initialized) return;
            workTime=Mathf.Min(1,workTime+dt);
            fanTime=Mathf.Min(1,fanTime+dt);
            // A wall can hide the whole actor, suspending LateUpdate. Use the
            // same clock as the wax already travelling towards the furnace.
            float elapsed=Mathf.Clamp01(Time.time-ladleAt);
            if(tipTime<.77f && elapsed>=.77f)
            {
                if(ladle) ladle.gameObject.SetActive(false);
                if(heldTool) heldTool.gameObject.SetActive(true);
            }
            tipTime=elapsed;
            jetLean=Mathf.MoveTowards(jetLean,jetActive?1:0,dt*5);
            if(distance>2.7f) { speed=0; distance=0; }
            speed=Mathf.Lerp(speed,distance/dt,1-Mathf.Exp(-dt/.13f));
            idleClock=(idleClock+dt)%48f;
            bool ground=onMark || Physics.Raycast(transform.position+Vector3.up*.26f,Vector3.down,.46f,
                (1<<8)|(1<<9),QueryTriggerInteraction.Ignore);
            airborne=Mathf.MoveTowards(airborne,ground && !jetActive?0:1,dt*6.8f);
            phase=(phase+dt*Mathf.Min(speed,6.6f)*2.95f*(1-.82f*airborne))%(2*Mathf.PI);
            Pose(phase,idleClock,Mathf.Clamp01(speed/2.8f)*(1-.8f*airborne),dt);
        }

        void Pose(float t,float clock,float motion,float dt)
        {
            bool onRunners=skating && !preview && !onMark;
            float blend=playback?1:1-Mathf.Exp(-dt*17);
            glide=Mathf.Lerp(glide,onRunners?1:0,blend);
            brake=Mathf.Lerp(brake,braking?1:0,blend);
            lean=Mathf.Lerp(lean,onRunners?direction.x*motion:0,blend);
            float crouch=motion*glide;
            motion*=1-glide;
            float breath=Mathf.Sin(clock*Mathf.PI*.5f);
            float weight=Mathf.Sin(clock*Mathf.PI*.25f)*(1-motion);
            float step=Mathf.Sin(t)*motion;
            float transfer=Mathf.Cos(t)*motion;
            pelvis.ResetHeight();
            ToolGesture.For(workingTool).Sample(workTime,out var reach,out var edge);
            if(fanTime<ToolGesture.FanDuration) ToolGesture.Rake(fanTime,out reach,out edge);
            if(tipTime<.77f)
            {
                float lift=Mathf.SmoothStep(0,1,tipTime/.19f)*(1-Mathf.SmoothStep(0,1,(tipTime-.41f)/.36f));
                float pour=Mathf.SmoothStep(0,1,(tipTime-.08f)/.16f)*(1-Mathf.SmoothStep(0,1,(tipTime-.39f)/.2f));
                reach+=new Vector3(-.065f,.18f,.128f)*lift;
                edge+=new Vector3(-13*lift,14*pour,-46*pour);
            }
            float turn=fanTime<ToolGesture.FanDuration?edge.y:edge.y*.32f;
            float strafe=preview?0:direction.x*motion;
            pelvis.Pose(transform,jetLean*5-3*crouch,3*step+turn*.21f+strafe*10+lean*19,1.25f*transfer+.6f*weight-lean*4);
            chest.Pose(transform,(preview?1.5f:5*direction.z)*motion-.95f*breath+reach.z*24+18*crouch-10*brake,
                -5.1f*step+turn*.47f-strafe*7-lean*13,-1.8f*transfer-.6f*weight+edge.z*.12f-strafe*4.4f-lean*11);
            PoseFace(clock,dt,motion,-1.3f*motion+.45f*breath-11*crouch+7*brake,1.8f*weight+1.7f*step,.35f*weight+lean*5);
            if(Hands!=null)
            {
                Hands.Choose(tipTime<.77f?0:heldTool?gripKind:-1);
                Hands.Relax(step,clock,motion);
            }
            bool empty=Hands?.Empty??preview;
            left.Pose(transform,t,motion,breath,reach,edge,jetLean,true);
            right.Pose(transform,t+Mathf.PI,motion,breath,reach,edge,jetLean,empty);
            right.Aim(Hands,gripPitch,gripYaw);
            if(onMark && salute>0) left.Wave(transform,salute,clock);
            if(!preview && !onMark)
            {
                float a=left.PlaceBoot(transform,t,motion,direction,airborne,dt,glide,lean,brake);
                float b=right.PlaceBoot(transform,t+Mathf.PI,motion,direction,airborne,dt,glide,lean,brake);
                float offset=(Mathf.Clamp(Mathf.Min(a,b),-.214f,.069f)-.091f*crouch-.045f*brake)*(1-airborne);
                heave=Mathf.Lerp(heave,offset,1-Mathf.Exp(-dt*37));
                pelvis.Translate(Vector3.up*heave);
                left.BendKnee(transform); right.BendKnee(transform);
                left.SkatePose(transform,glide,lean,brake);
                right.SkatePose(transform,glide,lean,brake);
                return;
            }
            float floor=Mathf.Min(left.ContactHeight(transform),right.ContactHeight(transform));
            pelvis.Translate(transform.TransformVector(Vector3.up*(.0035f-floor)*(1-jetLean)));
        }
    }
}
