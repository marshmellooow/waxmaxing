using System.Collections;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator SkateFrames(string dir,StringBuilder report)
        {
            showFps=false; OpenTrials(); opponent=2; showEcho=true;
            yield return CheckStart(2);
            ToggleShoulder();
            var rider=new Rider();
            float max=0,at=0;
            bool fast=false,brake=false,both=false;
            while(Racing && sprint.Rings<8)
            {
                RideFrame(ref rider);
                if(rider.Since>8 || sprint.Elapsed>45) throw new System.IO.IOException("Gleitstrecke stockt am Ring "+course);
                yield return null;
                if(!shoulderShown || !rails || rails.Stamps<4) continue;
                if(localBody.Stride.GlideWeight>.95f && echo.Model.activeSelf && echo.Stride.GlideWeight>.95f) both=true;
                if(rig.SkateSpeed>max) { max=rig.SkateSpeed; at=(float)sprint.Elapsed; }
                if(!fast && rig.SkateSpeed>5.37f)
                {
                    fast=true;
                    yield return GalleryFrame(dir,"01-Abfahrt.png",report);
                }
                else if(!brake && rig.SlideBrake>.91f && rig.SkateSpeed>3)
                {
                    brake=true;
                    yield return GalleryFrame(dir,"02-Bremse.png",report);
                }
            }
            VerifyShift(fast && brake && both && sprint.Rings==8 && rails.Stamps>65 &&
                localBody.Model.transform.Find("Skate") && rider.Brakes>.08f,"Kufen, Bremsweg oder Spuren fehlen");
            int count=rails.Stamps;
            SetPage(Page.TrailPause);
            var position=rig.transform.position;
            int progress=sprint.Rings;
            yield return new WaitForSecondsRealtime(.32f);
            VerifyShift(rails.Stamps==count && rig.transform.position==position && sprint.Rings==progress,"Pause auf der Piste");
            SetPage(Page.Game); ToggleShoulder();
            var me=economy.Get(net.LocalPlayerId);
            float top=position.y;
            for(int frame=0;frame<55;frame++)
            {
                var control=new WorkerRig.Motion{Jump=frame<2,Move=new Vector2(0,frame<13?.77f:0),Brake=frame>=13};
                rig.Navigate(control,me.Speed,true,me.JumpHeight,me.JetSeconds,true);
                GoldFrame();
                top=Mathf.Max(top,rig.transform.position.y);
                yield return null;
            }
            VerifyShift(top>position.y+.54f && rig.SkateSpeed<.1f,"Absprung und Landung · "+(top-position.y));
            AdvanceSprint(90);
            WatchRun(); filmStopped=true; filmView=1;
            SeekRun(at);
            yield return null;
            yield return new WaitForEndOfFrame();
            VerifyShift(filmRunner.Stride.GlideWeight>.96f && filmRunner.Model.transform.Find("Skate"),"Kufen in der Wiederholung");
            yield return GalleryFrame(dir,"03-Kurve.png",report);
            var feet=filmRunner.Model.transform;
            var cam=rig.Eye;
            galleryCloseup=true;
            cam.fieldOfView=35;
            var focus=feet.position+Vector3.up*.29f;
            cam.transform.position=focus+feet.right*1.35f+feet.forward*.26f+Vector3.up*.31f;
            cam.transform.LookAt(focus);
            yield return GalleryFrame(dir,"04-Kufen.png",report);
            galleryCloseup=false; CloseRun();
            OpenTrials();
            VerifyShift(!rails && rig.SkateSpeed<.1f,"Spur nach Streckenwechsel");
            report.AppendLine("Glutspur mit eigenem Fahrer und Gegner · 8 Treffer · "+max.ToString("0.0",WorkshopCulture)+
                " m/s · "+count+" Spurelemente · "+rider.Brakes.ToString("0.00",WorkshopCulture)+" s Bremszeit · Absprung und Landung.");
        }
    }
}
