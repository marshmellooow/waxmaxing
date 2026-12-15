using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void WalkSample(Vector2 move,Vector2 look,bool work=false,bool usePad=false,float speed=0)
        {
            ReturnToEye();
            var actor=economy.Get(net.LocalPlayerId);
            var input=new WorkerRig.Motion{Move=move,Look=look};
            if(usePad) gamepad.Apply(ref input,Time.deltaTime);
            CaptureOrbit(ref input,work,Time.deltaTime);
            rig.Navigate(input,speed>0?speed:actor.TravelSpeed,true,actor.JumpHeight,actor.JetSeconds,false);
        }

        void SetCameraMark(float x,float z,int face=3)
        {
            ReturnToEye();
            var controller=rig.GetComponent<CharacterController>();
            rig.ResetToDeck();
            controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(x,FindGround(x,z)+.07f,z),Quaternion.identity);
            controller.enabled=true;
            localLook=WorkerLook.Original(face);
            rig.SetLook(localLook);
            if(!shoulderView) ToggleShoulder();
            showFps=false; noticeUntil=0; teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            Equip(1);rig.AdvanceHands(1);rig.AdvanceHands(1);
            surface.Flush();
            Physics.SyncTransforms();
        }

        // A wall sideways to the player should slide the lens upward when
        // inspecting. Add a low ceiling as well and the real eye must regain
        // control instead of rotating a camera hidden inside the wall.
        IEnumerator OrbitObstacle(string dir,StringBuilder report)
        {
            SetCameraMark(12,4,6);
            var end=new WaitForEndOfFrame();
            for(int i=0;i<16;i++)
            {
                yield return null;
                WalkSample(default,i==0?new Vector2(0,7):Vector2.zero);
            }
            yield return end;
            var at=rig.transform.position;
            var wall=new GameObject("Seitliche Wand") {layer=8};
            var roof=new GameObject("Niedriger Gang") {layer=8};
            try
            {
                wall.transform.position=at+new Vector3(-.94f,1.9f,0);
                wall.AddComponent<BoxCollider>().size=new Vector3(.20f,6f,11f);
                Physics.SyncTransforms();
                float lift=0,shift=0;
                var travel=new StringBuilder("degrees,boom,lift,move,dt,realTime,x,y,z\n");
                var frame=rig.Eye.transform;
                for(int i=1;i<=128;i++)
                {
                    var before=frame.position;
                    yield return null;
                    WalkSample(default,new Vector2(i<=120?3:0,0));
                    yield return end;
                    VerifyShift(shoulderShown && footOrbit.Free && frame.position.x>at.x-.672f,
                        "Seitenwand bei "+(i*3)+"° / "+(frame.position-at)+" / "+boom);
                    lift=Mathf.Max(lift,wallLift);
                    float gap=Vector3.Distance(before,frame.position);
                    shift=Mathf.Max(shift,gap);
                    var p=frame.position-at;
                    travel.AppendLine(System.FormattableString.Invariant($"{i*3},{boom:F4},{wallLift:F4},{gap:F4},{Time.deltaTime:F4},{Time.unscaledDeltaTime:F4},{p.x:F4},{p.y:F4},{p.z:F4}"));
                    if(i==30) SavePortrait(proofTarget,Path.Combine(dir,"03-Seitenwand.png"));
                }
                File.WriteAllText(Path.Combine(dir,"Wandfahrt.csv"),travel.ToString());
                VerifyShift(lift>48 && wallLift<.01f && shift<.455f,
                    "Ausweichen an der Wand "+lift+" / "+wallLift+" / "+shift);
                roof.transform.position=at+Vector3.up*2.135f;
                roof.AddComponent<BoxCollider>().size=new Vector3(7,.18f,9);
                Physics.SyncTransforms();
                yield return null;
                WalkSample(default,new Vector2(90,0));
                yield return end;
                VerifyShift(!shoulderShown && !footOrbit.Offset && !eyeOffset,"Kein Platz im Gang");
                float initial=rig.transform.eulerAngles.y;
                yield return null;
                WalkSample(default,new Vector2(11,0));
                yield return end;
                VerifyShift(Mathf.Abs(Mathf.DeltaAngle(initial,rig.transform.eulerAngles.y)-11)<.02f,"Maus im Gang gesperrt");
                wall.SetActive(false);roof.SetActive(false);
                for(int i=0;i<20;i++) { yield return null;WalkSample(default,default); }
                yield return end;
                VerifyShift(shoulderShown && !footOrbit.Offset,"Schulter nach dem Gang");
                report.AppendLine("Seitliche Wand im 360°-Bogen. Ausweichen um "+lift.ToString("F1")+
                    "°. Größter Weg pro Bild "+shift.ToString("F3")+" m. Niedriger Gang gibt die Maus sofort frei.");
            }
            finally { Destroy(roof);Destroy(wall); }
        }

        IEnumerator OrbitAfterCut(string dir,StringBuilder report,bool ridge=false)
        {
            if(ridge)
            {
                // Replay the actual incline which exposed the excessive lift.
                // Only a terrain seed, never a saved account, is needed.
                SetWorld(NewField(-696347743),new WaxMaxing.Domain.Economy(net.LocalPlayerId,Stage));
            }
            SetCameraMark(12,4,4);
            var end=new WaitForEndOfFrame();
            for(int i=0;i<20;i++)
            {
                yield return null;
                WalkSample(default,i==2?new Vector2(0,-62):Vector2.zero);
            }
            yield return end;
            var target=PlayAim;
            VerifyShift(rig.AimPitch>74 && !footOrbit.Free,"Senkrechtes Zielen");
            for(int i=0;i<60;i++)
            {
                yield return null;
                WalkSample(default,new Vector2(-3,0));
            }
            yield return end;
            var eye=rig.Eye.transform;
            VerifyShift(footOrbit.Free && Mathf.Abs(Mathf.DeltaAngle(0,eye.eulerAngles.x)-14)<1 &&
                Quaternion.Angle(target,PlayAim)<.04f,"Porträt nach dem Schaben");
            if(!ridge) SavePortrait(proofTarget,Path.Combine(dir,"04-Nach-dem-Schaben.png"));
            for(int i=0;i<6;i++) { yield return null;WalkSample(default,new Vector2(0,3)); }
            yield return end;
            float tilt=Mathf.DeltaAngle(0,eye.eulerAngles.x);
            VerifyShift(Mathf.Abs(rig.AimPitch+footOrbit.PitchOffset+4)<.05f &&
                Mathf.Abs(tilt-wallLift+4)<1 && footOrbit.Free,"Neigung von Hand "+tilt+
                " / Wand "+wallLift+" / Blick "+rig.AimPitch+" / Versatz "+footOrbit.PitchOffset+" / Feld "+field.Seed);
            if(ridge)
            {
                for(int i=0;i<24;i++) { yield return null;WalkSample(default,default); }
                yield return end;
                float rise=field.InitialSurfaceY(12,6.2f)-field.InitialSurfaceY(12,4);
                float above=eye.position.y-field.InitialSurfaceY(eye.position.x,eye.position.z);
                VerifyShift(rise>.8f && wallLift>1 && wallLift<13 && above>.19f && boom>1.92f &&
                    Mathf.Abs(Mathf.DeltaAngle(0,eye.eulerAngles.x)+4-wallLift)<.3f &&
                    Quaternion.Angle(target,PlayAim)<.04f,"Neigung am Hang "+rise+" / "+wallLift+" / "+above+" / "+boom);
                SavePortrait(proofTarget,Path.Combine(dir,"05-Duenenhang.png"));
                report.AppendLine("Dünenhang +"+rise.ToString("F3")+" m über 2,20 m. Neigung um "+
                    wallLift.ToString("F2")+"° angepasst, Linse "+above.ToString("F3")+" m über dem Wachs.");
            }
            for(int i=0;i<51;i++) {yield return null;WalkSample(Vector2.up,Vector2.zero,false,false,1.3f);}
            yield return end;
            VerifyShift(!footOrbit.Offset && shoulderShown && Quaternion.Angle(eye.rotation,target)<.06f,
                "Schnittziel nach dem Rundblick");
            if(!ridge) report.AppendLine("Nach 75° Blick in die Grube ist die Figur im Schwenk von vorn sichtbar. Neigen und Rückkehr zum ursprünglichen Ziel geprüft.");
        }

        // Replays independent of GPU framerate check the sign of the shorter
        // arc, a mid-return steering input and work after an inspection.
        static void OrbitRates(StringBuilder report)
        {
            foreach(int rate in new[]{24,30,60,90,120,144})
            foreach(int angle in new[]{-310,-225,-134,-20,20,134,225,310})
            {
                float dt=1f/rate;
                var orbit=new ShoulderOrbit();
                for(int i=0;i<rate;i++)
                {
                    var pan=new WorkerRig.Motion{Look=new Vector2((float)angle/rate,0)};
                    orbit.Step(ref pan,6,true,false,dt);
                    VerifyShift(pan.Look==Vector2.zero && orbit.Free,"Schwenk bei "+rate);
                }
                float start=Mathf.DeltaAngle(0,angle);
                VerifyShift(Mathf.Abs(Mathf.DeltaAngle(start,orbit.Yaw))<.01f,"Winkel bei "+rate);
                var work=orbit;
                var stroke=new WorkerRig.Motion{Look=new Vector2(1,0)};
                work.Step(ref stroke,6,true,true,dt);
                VerifyShift(Mathf.Abs(stroke.Look.x-start-1)<.01f,"Werkzeugdrehen bei "+rate);
                float elapsed=0,previous=orbit.Yaw;
                while(orbit.Offset && elapsed<1.3f)
                {
                    var walk=new WorkerRig.Motion{Move=Vector2.up,Look=new Vector2(-1,0)};
                    orbit.Step(ref walk,6,true,false,dt);
                    VerifyShift(walk.Move==Vector2.up && walk.Look.x==-1 &&
                        Mathf.Abs(orbit.Yaw)<=Mathf.Abs(previous)+.0001f && orbit.Yaw*previous>=0,
                        "Rückweg bei "+rate+" Hz / "+angle+"°");
                    elapsed+=dt;previous=orbit.Yaw;
                }
                float expected=.56f+.52f*Mathf.Sqrt(Mathf.Abs(start)/180f);
                VerifyShift(!orbit.Offset && Mathf.Abs(elapsed-expected)<dt+.0001f,"Tempo bei "+rate);
            }
            report.AppendLine("48 Schwenks in beide Richtungen mit 24 bis 144 Hz. Kurzer Bogen, Lenken und Arbeitsbeginn geprüft.");
        }

        IEnumerator OrbitCheck(string dir,StringBuilder report)
        {
            OrbitRates(report);
            // A repeatable open patch keeps the manual pitch test independent
            // of the random incline of the dune behind the player. The wall
            // and tunnel test introduces its own obstacles on the same patch.
            Random.InitState(7341);
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Kameraprofil");
            var oldStep=Time.captureDeltaTime;
            var original=localLook;
            var end=new WaitForEndOfFrame();
            try
            {
                Time.captureDeltaTime=1f/40;
                SetCameraMark(12,4);
                for(int i=0;i<16;i++)
                {
                    yield return null;
                    WalkSample(default,i==0?new Vector2(0,7):Vector2.zero);
                }
                yield return end;
                VerifyShift(shoulderShown && rig.Planted,"Sicherer Stand "+rig.transform.position);
                var heading=rig.transform.rotation;
                var origin=rig.transform.position;
                var aim=PlayAim;
                var body=localBody.Model.transform;
                var forward=body.forward;
                var eye=rig.Eye.transform;
                int revision=field.Revision;
                var view0=eye.position;
                SavePortrait(proofTarget,Path.Combine(dir,"00-Schulter.png"));
                float drift=0;
                for(int i=1;i<=180;i++)
                {
                    yield return null;
                    WalkSample(default,new Vector2(3,i<=30?.085f:0));
                    yield return end;
                    VerifyShift(shoulderShown && footOrbit.Free,"Sicht verloren bei "+i*3+" Grad. Stand "+rig.Planted+" Abstand "+boom);
                    drift=Mathf.Max(drift,Quaternion.Angle(heading,rig.transform.rotation),
                        Vector3.Angle(forward,body.forward),Quaternion.Angle(aim,PlayAim));
                    if(i%30!=0) continue;
                    SavePortrait(proofTarget,Path.Combine(dir,"01-Kreis-"+(i*3)+".png"));
                    float error=Mathf.Abs(Mathf.DeltaAngle(eye.eulerAngles.y,aim.eulerAngles.y+i*3));
                    VerifyShift(error<.08f,"Drehwinkel "+i*3+" Fehler "+error);
                    using(var stream=new MemoryStream(PoseBytes()))
                    using(var reader=new BinaryReader(stream))
                    {
                        var sent=ReadPose(reader);
                        VerifyShift(Vector3.Angle(sent.Aim,aim*Vector3.forward)<.05f,"Inspektionswinkel im Netz");
                    }
                    var foot=rig.Eye.WorldToViewportPoint(rig.transform.position);
                    var head=rig.Eye.WorldToViewportPoint(rig.transform.position+Vector3.up*1.80f);
                    VerifyShift(foot.y>.03f && head.y<.975f && foot.z>0 && head.z>0,"Figur beschnitten "+foot+" / "+head);
                }
                VerifyShift(drift<.05f && Vector3.Distance(origin,rig.transform.position)<.02f &&
                    field.Revision==revision,"Abweichung im Stand "+drift);
                float last=180,maxSlice=0;
                var prev=eye.position;
                float maxStep=0;
                for(int i=1;i<=53;i++)
                {
                    yield return null;
                    WalkSample(Vector2.up,Vector2.zero,false,false,2.1f);
                    yield return end;
                    float angle=Mathf.Abs(footOrbit.Yaw);
                    maxSlice=Mathf.Max(maxSlice,last-angle);
                    maxStep=Mathf.Max(maxStep,Vector3.Distance(prev,eye.position));
                    VerifyShift(angle<=last+.002f && shoulderShown,"Unterbrechung der Rückfahrt "+angle);
                    last=angle;prev=eye.position;
                    if(i==1 || i==10 || i==22 || i==32 || i==44 || i==53)
                        SavePortrait(proofTarget,Path.Combine(dir,"02-Laufen-"+i+".png"));
                }
                var delta=rig.transform.position-origin;
                VerifyShift(!footOrbit.Offset && !footOrbit.Returning && delta.z>2 && Mathf.Abs(delta.x)<.06f &&
                    Quaternion.Angle(aim,PlayAim)<.04f && maxSlice<7.2f && maxStep<.39f &&
                    Vector3.Distance(view0+delta,eye.position)<.05f,"Rückkehr zur Schulter "+delta+" / "+maxSlice+" / "+maxStep);
                // The right stick orbits through the same filter. Pressing work
                // without walking aligns the real eye with the inspected angle.
                for(int i=0;i<18;i++)
                {
                    yield return null;
                    gamepad.Sample(new WorkshopPad.State{RX=-32617},false,false);
                    WalkSample(default,default,false,true);
                    yield return end;
                }
                VerifyShift(footOrbit.Free && footOrbit.Yaw < -60 && Quaternion.Angle(aim,PlayAim)<.04f,"Rechter Stick "+footOrbit.Yaw);
                var visible=eye.rotation;
                gamepad.Clear();
                yield return null;
                WalkSample(default,default,true);
                yield return end;
                VerifyShift(Quaternion.Angle(visible,PlayAim)<.07f && Quaternion.Angle(visible,eye.rotation)<.07f,
                    "Arbeitsrichtung nach Drehung");
                for(int i=0;i<12;i++)
                {
                    yield return null;
                    WalkSample(default,default,true);
                }
                yield return end;
                VerifyShift(!footOrbit.Offset,"Nachlauf beim Arbeiten");
                yield return null;
                WalkSample(default,new Vector2(76,0));
                yield return end;
                ToggleShoulder();
                VerifyShift(!footOrbit.Offset && !eyeOffset && !shoulderShown && Quaternion.Angle(visible,eye.rotation)<.07f &&
                    rig.Eye.transform.Find("Werkzeughand").gameObject.activeSelf,"C im Rundumblick");
                report.AppendLine("540° im Stand ohne Werkzeugaktion. Abweichung von Figur und Spielziel "+drift.ToString("F3")+
                    "°. Rückfahrt aus der Front in 1,08 s. Größter Schritt bei 40 Hz "+maxSlice.ToString("F2")+
                    "° und "+maxStep.ToString("F3")+" m. Linksdrehung am rechten Stick, Zielübernahme und Kamerataste geprüft.");
                yield return OrbitObstacle(dir,report);
                yield return OrbitAfterCut(dir,report);
                yield return OrbitAfterCut(dir,report,true);
            }
            finally
            {
                gamepad.Clear();Time.captureDeltaTime=oldStep;
                localLook=original;rig.SetLook(localLook);
                EndSession();
            }
        }
    }
}
