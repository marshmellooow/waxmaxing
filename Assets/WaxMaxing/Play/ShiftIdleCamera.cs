using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const string IdleKey="view.idleDelay";
        const float CurtainTime=.84f;
        static readonly int[] IdleTimes={0,30,60,120};
        static readonly string[] IdleLabels={"Aus","30 s","1 min","2 min"};
        int idleDelay=60;
        float cinemaWait,curtain,shotAge,shotDuration,previewGrace;
        bool watching,waitForWorkRelease;
        bool Filming=>watching && curtain>=CurtainTime;
        static float BarFraction(float aspect)=>Mathf.Clamp((1-aspect/2.39f)*.5f,.085f,.168f);
        bool CanFilm=>playing && GoldEnabled && !toolDial && !trial && !Racing && cup==null && !rehearsalView &&
            !benchmarking && !crewCheck && !Application.isBatchMode && rig && rig.Planted && !rig.Pouring && !rig.Working;

        void ReadCinemaChoice()
        {
            int value=ShiftPrefs.GetInt(IdleKey,60);
            idleDelay=System.Array.IndexOf(IdleTimes,value)<0?60:value;
        }

        void CinemaOptions(float y)
        {
            Write(7,y,158,42,"AFK-Kamera",text);
            if(CanFilm)
            {
                if(Button(168,y+3,124,36,"Vorschau"))
                {
                    ShiftPrefs.Save();
                    SetPage(Page.Game);
                    BeginCinema(true);
                    return;
                }
            }
            for(int i=0;i<IdleTimes.Length;i++)
                if(Button(304+92*i,y+3,87,36,IdleLabels[i],idleDelay==IdleTimes[i]))
                {
                    idleDelay=IdleTimes[i];
                    ShiftPrefs.SetInt(IdleKey,idleDelay);
                }
        }

        void BeginCinema(bool preview)
        {
            if(page!=Page.Game || !CanFilm) return;
            watching=true; cinemaWait=curtain=shotAge=0;
            previewGrace=preview?.18f:0;
            StartProgramme(director??new System.Random());
            NextIdleShot();
            rig.CancelWork(); toggled=false;
        }

        void StopCinema()
        {
            cinemaWait=0;
            if(!watching) return;
            watching=false;
            RestoreSkyView(); trackedSkip=null;
            ReturnToEye();
            rig.FocusCinema(0,0);
            if(!shoulderView) ShoulderVisibility(false);
            // A wide shot can hide a worker very close to the lens. Restore
            // the right first-person mode even if it was already hidden.
            rig.ShowHands(!shoulderShown);
            curtain=shotAge=previewGrace=0;
        }

        // A button used to wake up must not cut, spend a pastille, open a
        // panel or skip a tool. Walking may resume on the wake frame itself.
        bool ReadCinemaInput()
        {
            bool held=Input.GetKey(WorkerRig.Bind("Work")) || gamepad.Using(WorkshopPad.Key.RT);
            bool mouse=previewGrace<=0 && (Mathf.Abs(Input.GetAxisRaw("Mouse X"))+
                Mathf.Abs(Input.GetAxisRaw("Mouse Y"))>.001f || Input.mouseScrollDelta.sqrMagnitude>0);
            return StepCinema(Time.unscaledDeltaTime,mouse || Input.anyKey || Input.anyKeyDown || gamepad.HasInput,held);
        }

        bool StepCinema(float dt,bool action,bool work)
        {
            if(!work) waitForWorkRelease=false;
            if(page!=Page.Game || !CanFilm || !visualCheck && !Application.isFocused)
            {
                StopCinema();
                return false;
            }
            if(action || work)
            {
                bool wasWatching=watching;
                if(wasWatching && work) waitForWorkRelease=true;
                StopCinema();
                return wasWatching;
            }
            if(!watching)
            {
                if(idleDelay==0) {cinemaWait=0;return false;}
                cinemaWait+=dt;
                if(cinemaWait>=idleDelay) BeginCinema(false);
                return false;
            }
            previewGrace=Mathf.Max(0,previewGrace-dt);
            if(curtain<CurtainTime)
                curtain=Mathf.Min(CurtainTime,curtain+dt);
            else
            {
                shotAge+=dt;
                if(shotAge>=shotDuration)
                {
                    shotAge=0;
                    NextIdleShot();
                }
            }
            return false;
        }

        // Reuse the main eye and its existing lens effects. No duplicate
        // scene, player, render texture or additional audio listener.
        void ShowCinema()
        {
            var eye=rig.Eye.transform;
            var frame=TrackIdleShot(Mathf.Clamp01(shotAge/shotDuration));
            var delta=frame.position-frame.target;
            float distance=delta.magnitude;
            // Keep the subject in view if a worker stands on uneven ground
            // or a new barrier enters the move after the initial clearance test.
            if(subject==IdleShot.Portrait && Physics.SphereCast(frame.target,.16f,delta/distance,out var wall,
                distance,SolidSurfaces,QueryTriggerInteraction.Ignore))
            {
                distance=Mathf.Max(.12f,wall.distance-.07f);
                frame.position=frame.target+delta.normalized*distance;
            }
            var toPlayer=rig.transform.position+Vector3.up*.99f-frame.position;
            // Keep the cast constant for the entire shot. Crossing the near
            // plane halfway through a glide must not pop a head into frame.
            bool showWorker=subject==IdleShot.Portrait || subject==IdleShot.Panorama;
            if(showWorker && toPlayer.sqrMagnitude>.79f)
                DressShoulder(eye,frame.position,subject==IdleShot.Portrait?1:0);
            else ShoulderVisibility(false);
            rig.ShowHands(false);
            CaptureEye();
            eye.SetPositionAndRotation(frame.position,Quaternion.LookRotation(frame.target-frame.position,Vector3.up));
            // Compose inside the bars even on ultrawide and 4:3 screens.
            float aspect=rig.Eye.aspect;
            float margin=Mathf.Max(Mathf.Max(1f,(16f/9)/aspect),.744f/(1-2*BarFraction(aspect)));
            rig.Eye.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(frame.lens*Mathf.Deg2Rad*.5f)*margin);
            rig.FocusCinema(frame.depth>0?distance:0,frame.depth,subject==IdleShot.Samples);
        }

        void DrawCurtain()
        {
            // Snap to the physical screen edges. Rounding the scaled menu
            // canvas can leave a one-pixel sliver of scene at the bottom.
            int w=Screen.width,h=Screen.height;
            if(w<=0 || h<=0) return;
            float progress=Mathf.Clamp01(curtain/CurtainTime);
            int height=Mathf.CeilToInt(h*BarFraction((float)w/h)*Mathf.SmoothStep(0,1,progress));
            if(height>0)
            {
                Fill(new Rect(0,0,w,height),Color.black);
                Fill(new Rect(0,h-height,w,height),Color.black);
            }
            float fade=Filming?1-Mathf.SmoothStep(0,1,Mathf.Min(shotAge,shotDuration-shotAge)/.48f):
                Mathf.SmoothStep(0,1,(progress-.49f)/.51f);
            if(fade>0) Fill(new Rect(0,height,w,h-height*2),new Color(.015f,.009f,.009f,fade));
        }
    }
}
