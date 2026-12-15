using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Silent, reproducible capture in a disposable visual-test profile.
        // Use the live fitting camera, controller and AFK dolly throughout.
        IEnumerator LichtFilm(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Aufnahmeprofil");
            Random.InitState(7341);
            var original=localLook;
            yield return StartQuarryCheck();
            var end=new WaitForEndOfFrame();
            int previous=Time.captureFramerate;
            const int rate=30,frames=72*rate;
            var frame=new Texture2D(proofTarget.width,proofTarget.height,TextureFormat.RGB24,false);
            var view=new Rect(0,0,frame.width,frame.height);
            try
            {
                Time.captureFramerate=rate;
                gamepad.Clear();sampledSteadyUi=false;
                SetCameraMark(12,4,0);
                site.SampleDay=100;
                context="";noticeUntil=0;
                for(int i=0;i<20;i++) { yield return null;WalkSample(default,default); }
                OpenWardrobe(Page.Game);
                FitModel(WorkerLook.Original(0));
                TurnLook(-16);
                yield return null;
                int travelFrames=0,stills=0;
                float previousPitch=rig.AimPitch;
                var forward=rig.transform.forward;
                var subjects=new System.Collections.Generic.HashSet<IdleShot>();
                using(var movie=new FileStream(Path.Combine(dir,"Lichtspiel.mjpg"),FileMode.Create,FileAccess.Write,FileShare.None,131072))
                for(int n=0;n<frames;n++)
                {
                    float t=(float)n/rate;
                    float Ease(float a,float b)=>Mathf.SmoothStep(0,1,(t-a)/(b-a));
                    if(n<17*rate)
                    {
                        if(n<288 && n%36==0)
                        {
                            FitModel(WorkerLook.Original(n/36));
                            stills++;
                        }
                        if(n==46 || n==176) FittingLens(1);
                        if(n==115) { FittingLens(0);walkingPreview=true; }
                        if(n==170) walkingPreview=false;
                        if(n<288) TurnLook(-20+43*Ease(.1f,3.8f)-48*Ease(3.9f,8.2f));
                        if(n==288) FittingLens(2);
                        if(n>=303 && n<360)
                        {
                            float palm=Ease(10.24f,11.45f);
                            TurnLook(-53+87*palm);
                            wantedTilt=12+2*palm;
                        }
                        if(n==360) TryTool(0);
                        if(n>=373 && n<432)
                        {
                            TurnLook(57-14*Ease(12.5f,14.35f));
                            wantedTilt=36-70*Ease(12.65f,14.24f);
                        }
                        if(n==432) TryTool(3);
                        if(n==468) PresentGrip(false);
                    }
                    if(n==17*rate)
                    {
                        VerifyShift(stills==8 && fittingHand && toolPreview==3 && WearLook(),"Anprobe übernehmen");
                        VerifyShift(localLook.Body==7,"Kerzenmalerin");
                        if(shoulderView) ToggleShoulder();
                        Equip(0);
                    }
                    if(n>=17*rate && n<34*rate)
                    {
                        if(n==558) Equip(3);
                        if(n==602) Equip(1);
                        if(n==630) ToggleShoulder();
                        float pitch=13+29*Ease(17.1f,17.92f)-36*Ease(19.76f,21.14f)-2.5f*Ease(22,23);
                        float yaw=539.9f*Ease(22,30.65f);
                        float last=539.9f*Mathf.SmoothStep(0,1,(t-1f/rate-22)/8.65f);
                        bool walk=n>=941 && n<998;
                        WalkSample(walk?Vector2.up:Vector2.zero,new Vector2(yaw-last,previousPitch-pitch),false,false,2.1f);
                        previousPitch=pitch;
                        if(footOrbit.Returning) travelFrames++;
                        if(n==938) VerifyShift(footOrbit.Free && Mathf.Abs(footOrbit.Yaw)>179 &&
                            Vector3.Angle(forward,rig.transform.forward)<.05f,"Umrundung von vorn");
                    }
                    if(n==34*rate)
                    {
                        VerifyShift(!footOrbit.Offset && travelFrames>=30 && shoulderShown && CanFilm,"Wieder auf der Schulter");
                        director=new System.Random(140124);
                        StepCinema(60,false,false);
                        // Only the wait and order are staged. Camera paths, cuts,
                        // focus and the in/out transition use the game code.
                        programme[0]=IdleShot.Samples;programme[1]=IdleShot.Portrait;
                        programme[2]=IdleShot.Airship;programme[3]=IdleShot.Wick;
                        nextShot=0;
                        NextIdleShot();
                        VerifyShift(watching,"Filmstart");
                    }
                    if(n>34*rate && n<2094)
                    {
                        StepCinema(1f/rate,false,false);
                        if(subject!=IdleShot.Samples) shotDuration=9;
                        if(Filming && subjects.Add(subject))
                        {
                            report.AppendLine("Bild "+n+" · "+subject);
                            if(subject==IdleShot.Airship) site.SampleDay=470;
                            if(subject==IdleShot.Wick) site.SampleDay=110;
                        }
                    }
                    if(n>=2094)
                    {
                        if(n==2094) VerifyShift(subjects.Count==4 && subject==IdleShot.Wick &&
                            StepCinema(1f/rate,true,false),"Wecken mit einer Bewegung");
                        WalkSample(n<2150?Vector2.up:Vector2.zero,Vector2.zero,false,false,2.1f);
                    }
                    yield return end;
                    if(n==534 || n==581) VerifyShift(!shoulderShown && rig.ShownTool==(n==534?0:3),
                        "Werkzeug in der Hand "+n);
                    if(n==2096) VerifyShift(shoulderShown && !watching,"Zurück im Spiel");
                    var old=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=proofTarget;
                        frame.ReadPixels(view,0,0,false);
                        var bytes=frame.EncodeToJPG(94);
                        movie.Write(bytes,0,bytes.Length);
                    }
                    finally { RenderTexture.active=old; }
                    yield return null;
                }
                report.AppendLine(frames+" Bilder bei "+rate+" Hz. Umkleide, Griffe, Rundblick und vier AFK-Fahrten. Ohne Tonspur.");
            }
            finally
            {
                StopCinema();site.SampleDay=null;rig.CancelWork();
                Destroy(frame);sampledSteadyUi=null;Time.captureFramerate=previous;
                if(page==Page.Wardrobe) CloseWardrobe();
                CommitLook(original);
                EndSession();
            }
        }
    }
}
