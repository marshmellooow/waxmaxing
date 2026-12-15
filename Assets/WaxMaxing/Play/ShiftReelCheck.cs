using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Film mode only. Cuts fall on the 112 BPM grid of the time trial song.
        bool reelRolling;
        float reelSign;

        void PrintReelSign()
        {
            float u=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var prior=GUI.color;
            float w=634*u;
            GUI.color=new Color(1,1,1,reelSign);
            if(wordmark) GUI.DrawTexture(new Rect((Screen.width-w)*.5f,(88+22*(1-reelSign))*u,w,220*u),
                wordmark,ScaleMode.ScaleToFit);
            GUI.color=prior;
        }

        IEnumerator FilmShot(FoundryRecorder film,int count,Action<int,float> move)
        {
            var endFrame=new WaitForEndOfFrame();
            for(int n=0;n<count;n++)
            {
                move(n,n/(float)(count-1));
                yield return endFrame;
                DrawProof();
                film.Frame(proofTarget);
                yield return null;
            }
        }

        IEnumerator ReelFrames(string dir,StringBuilder report,bool brief)
        {
            if(!proofTarget) throw new InvalidDataException("Der Film braucht den separaten Bildspeicher.");
            UnityEngine.Random.InitState(80241);
            showFps=false;
            if(!brief)
            {
                int resolution=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxFilmPreview")>=0?720:1080;
                Screen.SetResolution(resolution*16/9,resolution,FullScreenMode.Windowed);
                yield return null;
            }
            yield return StartQuarryCheck();
            surface.Flush();
            if(!GoldEnabled) throw new InvalidDataException("Kerzental fehlt.");
            teachPlayer=false;
            // Keep the game effects on their own track. The full edit uses
            // the stereo game song without restarting it at each track change.
            radio.Tune(0,false);
            radio.SetVolume(brief?.36f:0);
            var controller=rig.GetComponent<CharacterController>();
            controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(5,.04f,-.41f),Quaternion.identity);
            var cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(flowers[1]);
            yield return new WaitForSeconds(.4f);
            reelRolling=true;
            using(var spool=new FoundryRecorder(dir))
            {
                try
                {
                    if(!brief)
                    {
                        galleryCloseup=true;
                        rig.Overview(true);
                        rig.Eye.fieldOfView=54;
                        yield return FilmShot(spool,96,(n,f)=>
                        {
                            float t=f*.57f+Mathf.SmoothStep(0,1,f)*.43f;
                            cam.position=Vector3.Lerp(new Vector3(2.4f,5.6f,-.27f),new Vector3(9.4f,2.52f,2.22f),t);
                            cam.LookAt(Vector3.Lerp(new Vector3(13.6f,3.8f,18),new Vector3(24.2f,2.13f,25),t));
                            GoldFrame();
                        });
                        var bee=guide.Body;
                        var lens=bee.rotation;
                        var perch=bee.position;
                        yield return FilmShot(spool,65,(n,t)=>
                        {
                            GoldFrame();
                            perch=Vector3.Lerp(perch,bee.position,.19f);
                            lens=Quaternion.Slerp(lens,bee.rotation,.06f);
                            cam.position=perch+lens*new Vector3(.35f-.63f*t,.10f,.77f-.15f*t);
                            cam.LookAt(perch+Vector3.up*.03f);
                        });
                        rig.Overview(false);
                        galleryCloseup=false; rig.Eye.fieldOfView=70;
                    }
                    cam.localPosition=Vector3.up*1.52f;
                    rig.transform.position=new Vector3(1.38f,.04f,-.41f);
                    var id=net.LocalPlayerId;
                    yield return FilmShot(spool,brief?150:193,(n,f)=>
                    {
                        float travel=Mathf.Clamp01(n/108f);
                        float px=1.38f+travel*3.62f;
                        rig.transform.position=new Vector3(px,.04f,-.41f);
                        cam.localPosition=Vector3.up*(1.52f+.012f*Mathf.Sin(travel*24));
                        var aim=new Vector3(px+.25f+.14f*Mathf.Sin(travel*10),-.03f,.42f+.18f*travel);
                        if(n<108)
                        {
                            cam.LookAt(aim);
                            rig.WorkInput(n==0,true);
                        }
                        else
                        {
                            if(n==108) rig.CancelWork();
                            var target=Vector3.Lerp(aim,flowers[1],Mathf.SmoothStep(0,1,(n-108f)/11));
                            int slot=MarkFor(id);
                            if(slot>=0 && n>139)
                                target=Vector3.Lerp(target,curls[slot].At,Mathf.SmoothStep(0,1,(n-139f)/15));
                            if(n<=168) cam.LookAt(target);
                            if(n==119) TryFan();
                            if(n>=156 && n<=167) rig.WorkInput(n==156,n<167);
                        }
                        GoldFrame();
                    });
                    rig.CancelWork();
                    if(economy.Sweeps<1) throw new InvalidDataException("Kein Fächerschnitt in der Handaufnahme. Schwung "+economy.Get(id).Momentum+" / "+notice);
                    if(!brief)
                    {
                        report.AppendLine("Handaufnahme · "+economy.Sweeps+" Fächer, "+economy.Blossoms+" Blüten, "+economy.GoldThreads+" Goldspan.");
                        rig.transform.position=new Vector3(4.86f,.04f,-3.54f);
                        cam.localPosition=Vector3.up*1.52f;
                        cam.LookAt(Workshop.Furnace+Vector3.up*.39f);
                        yield return FilmShot(spool,64,(n,t)=>
                        {
                            if(n==12) Send(Act.Deposit);
                            site.FurnaceActivity(n>=12,t,false,false);
                            GoldFrame();
                        });
                        if(economy.Delivered==0) throw new InvalidDataException("Abgabe ohne Ladung.");
                        galleryCloseup=true;
                        rig.Overview(true);
                        rig.Eye.fieldOfView=52;
                        yield return FilmShot(spool,64,(n,t)=>
                        {
                            cam.position=new Vector3(2.05f+1.4f*t,1.49f-.11f*t,-2.8f);
                            cam.LookAt(new Vector3(2.69f,1.12f,-5.72f));
                        });
                        galleryCloseup=false;
                        rig.Overview(false);
                        rig.Eye.fieldOfView=70;
                        controller.enabled=true;
                        EndSession();
                        OpenTrials();
                        for(int i=0;i<2;i++)
                        {
                            yield return CheckStart(i);
                            radio.SetVolume(0);
                            if(i==1) ToggleShoulder();
                            var rider=new Rider();
                            AdvanceSprint(3.025);
                            yield return FilmShot(spool,i==0?129:193,(n,t)=>RideFrame(ref rider));
                            report.AppendLine(Track.Name+" · "+sprint.Rings+" Ringe, "+sprint.Points+" Punkte, "+rider.Flights+" Jetstarts.");
                            if(sprint.Rings==0 || i==1 && rider.Flights==0) throw new InvalidDataException("Zeitrennen ohne Zielkontakt oder Flug.");
                            SetPage(Page.TrailPause);
                            EndSession();
                            if(i==0) OpenTrials();
                        }
                        SetPage(Page.Title);
                        yield return StartQuarryCheck();
                        radio.SetVolume(0);
                        surface.Flush();
                        galleryCloseup=true;
                        rig.Overview(true);
                        rig.Eye.fieldOfView=46;
                        site.SampleDay=195f;
                        var crew=new WorkerStride[2];
                        for(int i=0;i<2;i++)
                        {
                            var actor=new GameObject("Vorstellung am Gießhof").transform;
                            actor.SetPositionAndRotation(new Vector3(5.36f+i*1.08f,.019f,-1.62f-i*.24f),Quaternion.Euler(0,19-i*32,0));
                            var look=i==0?new WorkerLook(1,2,3,1,2):WorkerLook.Default;
                            var grip=WorkerToolModels.BuildAvatar(site,actor,look);
                            WorkerToolModels.AttachTool(site,grip,i==0?1:4);
                            crew[i]=actor.GetComponent<WorkerStride>();
                        }
                        yield return FilmShot(spool,96,(n,t)=>
                        {
                            cam.position=Vector3.Lerp(new Vector3(6.6f,1.46f,1.1f),new Vector3(5.55f,1.4f,.12f),t);
                            cam.LookAt(new Vector3(5.9f,1.19f+.15f*t,-1.67f));
                            WatchLaunch(crew[0],cam.position,t*.31f);
                            WatchLaunch(crew[1],cam.position,t*.31f-.04f);
                        });
                        foreach(var worker in crew) Destroy(worker.gameObject);
                        site.SampleDay=562f;
                        rig.Eye.fieldOfView=62;
                        yield return FilmShot(spool,129,(n,t)=>
                        {
                            reelSign=Mathf.SmoothStep(0,1,(n-8f)/17f);
                            cam.position=Vector3.Lerp(new Vector3(13.4f,3.44f,14),new Vector3(18,4.92f,19),t);
                            cam.LookAt(new Vector3(8,7.91f,50));
                        });
                    }
                    spool.Report(report);
                }
                finally
                {
                    reelRolling=false; reelSign=0; galleryCloseup=false;
                    site.SampleDay=null; controller.enabled=true;
                }
            }
            EndSession();
        }
    }
}
