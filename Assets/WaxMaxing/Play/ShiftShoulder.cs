using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // The small deck permits several players at the same station. Hide a
        // visitor only while the camera is inside their working space. The
        // rig must keep animating: it still drives pouring and tool contacts.
        readonly System.Collections.Generic.List<Renderer> nearParts=new System.Collections.Generic.List<Renderer>(36);
        void KeepCameraClear()
        {
            if(peers.Count==0 || !rig || !rig.Eye) return;
            var camera=rig.Eye.transform.position;
            foreach(var v in peers.Values)
            {
                if(!v.Model) continue;
                var d=camera-v.Model.transform.position;
                d.y-=Mathf.Clamp(d.y,.24f,1.73f);
                // Hysteresis keeps a standing neighbour from blinking at the cutoff.
                float radius=v.WithinCamera?.74f:.60f;
                bool near=!LaunchPlaying && d.sqrMagnitude<radius*radius;
                if(!near && !v.WithinCamera) continue;
                v.WithinCamera=near;
                // Include newly equipped hats, tools and the temporary ladle.
                v.Model.GetComponentsInChildren(true,nearParts);
                foreach(var part in nearParts) if(part.forceRenderingOff!=near) part.forceRenderingOff=near;
                nearParts.Clear();
            }
        }

        Visitor localBody;
        bool shoulderView,shoulderShown,eyeOffset;
        bool leftShoulder,largeSight,showReceipts=true,showOrderMeter=true,showBee=true,showShortcuts=true;
        float boom=3.1f,wallLift;
        Vector3 inputEye,lastBoomDirection;
        Quaternion inputRotation;
        float inputFov;
        ShoulderOrbit footOrbit;
        Quaternion PlayAim=>eyeOffset?rig.transform.rotation*inputRotation:rig.Eye.transform.rotation;
        bool Inspecting=>shoulderShown && (footOrbit.Free || Mathf.Abs(footOrbit.Yaw)>3 || Mathf.Abs(footOrbit.PitchOffset)>2);

        void CaptureOrbit(ref WorkerRig.Motion input,bool aiming,float dt)
        {
            if(!ShoulderEnabled || trial || rig.Pouring || (!shoulderShown && !footOrbit.Offset))
            {
                footOrbit=default;
                return;
            }
            footOrbit.Step(ref input,rig.AimPitch,rig.Planted,aiming || rig.Working,dt);
        }
        bool ShoulderEnabled => shoulderView && playing && page==Page.Game && GoldEnabled;

        void CaptureEye()
        {
            inputEye=rig.Eye.transform.localPosition;
            inputRotation=rig.Eye.transform.localRotation;
            inputFov=rig.Eye.fieldOfView;
            eyeOffset=true;
        }

        void ReturnToEye()
        {
            if(!eyeOffset) return;
            rig.Eye.transform.SetLocalPositionAndRotation(inputEye,inputRotation);
            rig.Eye.fieldOfView=inputFov;
            eyeOffset=false;
        }

        void ShoulderVisibility(bool visible)
        {
            if(shoulderShown==visible) return;
            shoulderShown=visible;
            if(localBody?.Model) localBody.Model.SetActive(visible);
            rig.ShowHands(!visible);
        }

        void CloseShoulder()
        {
            ReturnToEye();
            ShoulderVisibility(false);
            if(localBody?.Model) Destroy(localBody.Model);
            localBody=null; shoulderView=false; footOrbit=default; boom=3.1f;
        }

        void ToggleShoulder()
        {
            if(!GoldEnabled || page!=Page.Game) return;
            shoulderView=!shoulderView; footOrbit=default;
            if(!crewCheck && !benchmarking)
            {
                ShiftPrefs.SetInt("view.shoulder",shoulderView?1:0);
                ShiftPrefs.Save();
            }
            if(!shoulderView) { ReturnToEye(); ShoulderVisibility(false); }
            boom=3.1f;
            sound.KeySound(true);
        }

        void RestoreViewChoices()
        {
            // Visual tests have an isolated in-memory ShiftPrefs profile, so
            // let them exercise the very same view toggles as a normal shift.
            if(crewCheck || benchmarking || Application.isBatchMode) return;
            shoulderView=ShiftPrefs.GetInt("view.shoulder",0)!=0;
            ReadCinemaChoice();
            leftShoulder=ShiftPrefs.GetInt("view.left",0)!=0;
            largeSight=ShiftPrefs.GetInt("view.large",0)!=0;
            showReceipts=ShiftPrefs.GetInt("view.receipt",1)!=0;
            showOrderMeter=ShiftPrefs.GetInt("view.orders",1)!=0;
            showShortcuts=ShiftPrefs.GetInt("view.shortcuts",1)!=0;
            showBee=ShiftPrefs.GetInt("view.postbee",1)!=0;
            if(guide && guide.Body) guide.Body.gameObject.SetActive(showBee);
        }

        static float ShoulderRoom(Vector3 pivot,Vector3 direction,float reach,out RaycastHit obstacle)
        {
            if(Physics.SphereCast(pivot,.193f,direction,out obstacle,reach,SolidSurfaces,QueryTriggerInteraction.Ignore))
                return Mathf.Max(0,obstacle.distance-.045f);
            return reach;
        }

        // As the boom approaches a wall, ride up its face. A short cast to
        // the raised position also respects overhangs. Only free inspection
        // can tilt this way, so it never offsets the cutting reticle.
        void ClearOrbit(Vector3 pivot,Vector3 mount,float centered,RaycastHit hit,ref Quaternion view,ref Vector3 dir,ref float room)
        {
            Vector3 travel=dir-lastBoomDirection;
            lastBoomDirection=dir;
            if(!footOrbit.Offset) { wallLift=0;return; }
            float length=mount.magnitude;
            float tilt=Mathf.DeltaAngle(0,view.eulerAngles.x);
            float maxRise=Mathf.Max(0,80-tilt)*Mathf.SmoothStep(0,1,centered*2);
            float goal=0;
            // The first few frames of a pan also move the shoulder pivot.
            // Look a tenth of a second ahead along this arc so that the
            // camera starts climbing before the wall forces it inwards.
            float near=room;
            Vector3 probe=dir;
            travel.y=0;
            if(maxRise>0 && travel.sqrMagnitude>.000002f && Time.deltaTime>.0001f)
            {
                var advance=Vector3.ClampMagnitude(travel*(.123f/Time.deltaTime),.37f);
                var ahead=(dir+advance).normalized;
                float predicted=ShoulderRoom(pivot,ahead,length,out var next);
                if(predicted<near) { near=predicted;hit=next;probe=ahead; }
            }
            if(near<length && maxRise>0)
            {
                float horizontal=near*Mathf.Cos(tilt*Mathf.Deg2Rad);
                float rise=Mathf.Acos(Mathf.Clamp01(horizontal/length))*Mathf.Rad2Deg;
                // Do not jump upward when the player was looking up already.
                float amount=Mathf.SmoothStep(0,1,(length-near)/.58f);
                goal=Mathf.Clamp((rise-tilt)*amount,0,maxRise);
                // On an uphill slope the lens only needs to clear the
                // tangent plane of the wax. Treating a dune like a vertical
                // wall would push the whole view towards the player's feet.
                // Recheck the raised position below for ridges and overhangs.
                if(hit.normal.y>.24f)
                {
                    float liftSpeed=Vector3.Dot(hit.normal,Vector3.Cross(view*Vector3.right,probe));
                    float gap=(length-near)*Mathf.Max(0,-Vector3.Dot(probe,hit.normal));
                    float clearance=Mathf.Min(.027f,(length-near)*.16f);
                    if(liftSpeed>.18f)
                        goal=Mathf.Min(goal,(gap+clearance)*Mathf.Rad2Deg/(length*liftSpeed));
                }
            }
            float lift=Mathf.Min(maxRise,Mathf.MoveTowards(wallLift,goal,
                Time.deltaTime*(goal>wallLift?192:102)));
            for(int attempt=0;lift>0 && attempt<2;attempt++)
            {
                var raised=view*Quaternion.AngleAxis(lift,Vector3.right);
                var way=raised*(mount/length);
                float free=ShoulderRoom(pivot,way,length,out _);
                if(free<1.10f && lift<goal && attempt==0) {lift=goal;continue;}
                if(free>=room || free>1.50f)
                {
                    wallLift=lift;room=free;dir=way;view=raised;
                    return;
                }
                break;
            }
            wallLift=0;
        }

        // Rewind both position and rotation before reading the next input.
        // On foot the lens may orbit a planted worker while all commands
        // continue to originate at the real eye.
        void ShowShoulder()
        {
            if(!ShoulderEnabled || !rig || !rig.Eye || rig.Pouring)
            { ShoulderVisibility(false); return; }
            var eye=rig.Eye.transform;
            var pivot=eye.position;
            float fov=Mathf.Tan(rig.Eye.fieldOfView*Mathf.Deg2Rad*.5f);
            float back=Mathf.Clamp(2.12f/fov,1.94f,4.56f);
            var view=eye.rotation;
            float centered=Mathf.SmoothStep(0,1,footOrbit.Amount);
            if(footOrbit.Offset)
            {
                var a=view.eulerAngles;
                float tilt=Mathf.DeltaAngle(0,a.x)+footOrbit.PitchOffset;
                float framing=Mathf.Clamp(1.48f/fov,1.61f,3.54f);
                float aboveFloor=-Mathf.Asin(.665f/framing)*Mathf.Rad2Deg;
                tilt=Mathf.Lerp(tilt,Mathf.Clamp(tilt,aboveFloor,71),centered);
                view=Quaternion.Euler(tilt,a.y+footOrbit.Yaw,0);
                back=Mathf.Lerp(back,framing,centered);
                pivot=Vector3.Lerp(pivot,rig.transform.position+Vector3.up*.968f,centered);
            }
            var mount=new Vector3((leftShoulder?-.89f:.89f)*(1-centered),.26f*(1-centered),-back);
            float length=mount.magnitude;
            var dir=view*(mount/length);
            float room=ShoulderRoom(pivot,dir,length,out var hit);
            ClearOrbit(pivot,mount,centered,hit,ref view,ref dir,ref room);
            boom=room<boom?room:Mathf.MoveTowards(boom,room,Time.deltaTime*7.5f);
            if(boom<(shoulderShown?.95f:1.26f))
            {
                // In a low tunnel return the mouse to the actual eye. An
                // invisible orbit must never consume the next camera input.
                footOrbit=default;wallLift=0;
                ShoulderVisibility(false);return;
            }
            var lens=pivot+dir*boom;
            DressShoulder(eye,lens,footOrbit.Free?centered:0);
            CaptureEye();
            eye.SetPositionAndRotation(lens,view);
        }

        void DressShoulder(Transform eye,Vector3 lens,float attention)
        {
            var pos=rig.transform.position;
            var costume=cup!=null && !cup.Complete?CupUniforms[cup.Finished]:localLook;
            if(localBody==null || !localBody.Model || !localBody.Look.Equals(costume))
            {
                if(localBody?.Model) { localBody.Model.SetActive(false); Destroy(localBody.Model); }
                localBody=new Visitor {Look=costume};
                BuildVisitor(localBody);
                localBody.Model.name="Deine Fachkraft";
                localBody.Model.transform.SetPositionAndRotation(pos,rig.transform.rotation);
            }
            ShoulderVisibility(true);
            var v=localBody;
            var me=economy.Get(net.LocalPlayerId);
            v.Feet=pos;
            v.Model.transform.position=pos;
            v.AimPitch=Mathf.DeltaAngle(0,eye.eulerAngles.x);
            v.AimYaw=eye.eulerAngles.y;
            v.WalkFacingUntil=Time.unscaledTime+1;
            // Make brief eye contact as the lens passes in front. Keep the
            // real tool pitch, body facing and network pose independent.
            var gaze=eye.forward;
            if(attention>0)
            {
                var toward=lens-(pos+Vector3.up*1.5f);
                float face=Vector3.Dot(rig.transform.forward,toward.normalized);
                float amount=attention*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,.89f,face));
                if(amount>0) gaze=Vector3.Slerp(gaze,toward.normalized,amount);
            }
            v.Stride.LookDirection(gaze);
            AdvanceVisitorFacing(v,Time.unscaledDeltaTime);
            PoseEquipment(v,me,rig.ShownTool,rig.Thrusting);
        }

        void PoseEquipment(Visitor visitor,PlayerAccount user,int tool,bool flying)
        {
            bool hasPack=user!=null && user.JetSeconds>0;
            WorkerRig.SetBackpack(site,visitor.Model.transform,hasPack,hasPack && flying,
                user==null?0:user.Inventory/(float)user.Capacity,
                user!=null && user.Owns(UpgradeId.Updraft),user!=null && user.Owns(UpgradeId.HoneyRack));
            visitor.Stride.Jetting(hasPack && flying);
            bool slide=trial?trailNumber==2:
                Stage>=6 && user!=null && economy.FindEffect(user.Id)==PocketWax.Glide;
            visitor.Stride.Skate(slide,visitor==localBody && rig.SlideBrake>.76f);
            if(!visitor.Tool || visitor.Tool.gameObject.name!=ToolNames[tool])
            {
                if(visitor.Tool) { visitor.Tool.gameObject.SetActive(false); Destroy(visitor.Tool.gameObject); }
                var model=WorkerToolModels.AttachTool(site,visitor.Hand,tool);
                model.name=ToolNames[tool]; visitor.Tool=model.transform;
                visitor.GaugePart=model.GetComponentInChildren<MeshRenderer>();
                visitor.GaugeLevel=-1;
            }
            if(Stage>=6 && tool<=1 && user!=null) ForgeTool.Apply(site,visitor.Tool,user.Blade,true);
            int gauge=user==null?0:user.Momentum/20+(user.GoldenCuts>0?8:0);
            if(user!=null && visitor.GaugePart && visitor.GaugeLevel!=gauge)
            {
                visitor.GaugeLevel=gauge;
                WorkerToolModels.SetGauge(visitor.GaugePart,user.Momentum/20,user.GoldenCuts>0);
            }
        }

        void ProjectShoulderSight(PlayerAccount a,ref float cx,ref float cy)
        {
            if(!shoulderShown || !eyeOffset || Inspecting) return;
            var origin=rig.transform.position+Vector3.up*1.52f;
            var aim=PlayAim*Vector3.forward;
            var point=origin+aim*2.83f;
            if(field.Probe(new WaxPoint(origin.x,origin.y,origin.z),new WaxPoint(aim.x,aim.y,aim.z),
                selected,a.Hardness(selected),a.ReachBonus,ClearWorkDistance,out var voxel,out _,out _,out _))
                point=new Vector3(voxel.X,voxel.Y,voxel.Z);
            else if(Physics.Raycast(origin,aim,out var hit,28,SolidSurfaces,QueryTriggerInteraction.Ignore)) point=hit.point;
            var screen=rig.Eye.WorldToViewportPoint(point);
            if(screen.z<=0) return;
            cx=screen.x*canvasW; cy=(1-screen.y)*canvasH;
        }
    }
}
