using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Optional capture in a throwaway profile. The last cut, the seal, map
        // transitions and the vehicle are all recorded in the running player.
        IEnumerator JourneyFilm(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Aufnahmeprofil");
            Random.InitState(7341);
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            gamepad.Clear();sampledSteadyUi=false;
            string id=net.LocalPlayerId;
            VerifyShift(economy.IssueTestTool(UpgradeId.HotTool),"Testwerkzeug im Film");
            var p=economy.Study(3);
            BenchWax(economy,id,(int)p.MissingSampleWu*Economy.Wu,p.Sample);
            BenchWax(economy,id,(int)(p.Goal*Economy.Wu-economy.TotalExtracted)-1);
            VerifyShift(economy.Phase==2 && !economy.HasPilot,"Vor dem letzten Schnitt");
            MotorSend(MotorAction.Commission);
            MotorFrame(false);RefreshDig();ClearMilestones();ReadMilestones();
            previousPhase=economy.Phase;lastStamps=economy.Stamps;pendingPlan=economy.UpcomingPlan();
            noticeUntil=goldAt=-40;context="";
            var body=rig.GetComponent<CharacterController>();body.enabled=false;
            var hand=rig.Eye.transform;
            rig.transform.SetPositionAndRotation(new Vector3(12.125f,.035f,-.39f),Quaternion.identity);
            hand.localPosition=Vector3.up*1.52f;
            Physics.SyncTransforms();Equip(0);lastTool.Remove(id);
            const int rate=24,frames=24*rate;
            int previous=Time.captureFramerate;
            var frame=new Texture2D(proofTarget.width,proofTarget.height,TextureFormat.RGB24,false);
            var view=new Rect(0,0,frame.width,frame.height);
            var end=new WaitForEndOfFrame();
            int badgeFrames=0;
            try
            {
                Time.captureFramerate=rate;
                using(var movie=new FileStream(Path.Combine(dir,"Fortschritt.mjpg"),FileMode.Create,FileAccess.Write,FileShare.None,131072))
                for(int n=0;n<frames;n++)
                {
                    float t=(float)n/rate;
                    float Move(float start,float finish)=>Mathf.SmoothStep(0,1,(t-start)/(finish-start));
                    if(n<144)
                    {
                        hand.localRotation=Quaternion.Euler(16+31*Move(.02f,.88f)-34*Move(1.38f,2.1f),-6+22*Move(1.41f,5.75f),0);
                        if(n==22) rig.WorkInput(true,false);
                        if(n==31) rig.CancelWork();
                        GoldFrame();
                        if(activeAward.Kind==Milestone.Research) badgeFrames++;
                    }
                    if(n==144)
                    {
                        VerifyShift(badgeFrames>70 && economy.Phase==3 && economy.HasPilot && field.Revision>0,
                            "Stufe 3 nach echtem Schnitt. Siegelbilder "+badgeFrames+" / "+economy.Phase);
                        ToggleOrders();leaf=BookPart.Journey;
                    }
                    if(n==216) FollowSignal();
                    if(n==258)
                    {
                        VerifyShift(AtlasOpen && tracingSignal && RouteInView(),"Kurs zum Signal");
                        TurnMap(true);
                    }
                    if(n==300)
                    {
                        VerifyShift(atlas3D && !mapTurning,"3D-Revierkarte");
                        ToggleOrders();ClearDestination();OpenGarage();
                        MotorFrame(false);PickMachine(1);fleetHelp=true;
                    }
                    if(n==378)
                    {
                        fleetHelp=false;garageJob=MotorJob.Quarry;
                        garageTargets[1]=MotorCommand.Point(148,106);
                        garageMessageUntil=0;
                    }
                    if(n==424) garage3D=true;
                    if(n==464)
                    {
                        VerifyShift(garage3D && compactRelief && garageBlend==1,"Flächenplanung im Relief");
                        MotorSend(MotorAction.Quarry,1,garageTargets[1]);
                        VerifyShift(economy.Motor(1).Working,"Auftrag für den Walzenbär");
                    }
                    if(n>=464)
                    {
                        TickWorkshop(n%3==0?41:42);MotorFrame(true);RefreshDig();
                        if(n==494) { WatchMotor(1,true);motorCameraHeight=float.NaN;noticeUntil=0; }
                        if(n>=494) { orbit=Mathf.Lerp(137,53,Move(20.5f,24));tilt=19+9*Move(20.5f,24);zoom=.95f; }
                    }
                    yield return end;
                    var old=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=proofTarget;
                        frame.ReadPixels(view,0,0,false);
                        byte[] bytes=frame.EncodeToJPG(94);
                        movie.Write(bytes,0,bytes.Length);
                    }
                    finally { RenderTexture.active=old; }
                    yield return null;
                }
                VerifyShift(page==Page.Driving && watchOnly && economy.Motor(1).Raised>0 && AudioListener.volume==0,
                    "Selbstständige Mitfahrt bis zum ersten Ertrag");
                report.AppendLine(frames+" Bilder bei "+rate+" Hz. Letzter Schnitt, Stufe 3, Signal, Revierkarte, Automatik und Tagebau. Ohne Tonspur.");
            }
            finally
            {
                rig.CancelWork();body.enabled=true;Destroy(frame);
                sampledSteadyUi=null;Time.captureFramerate=previous;
                SetPage(Page.Game);EndSession();
            }
        }
    }
}
