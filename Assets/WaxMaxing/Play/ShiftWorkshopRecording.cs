using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool recordingWorkshop;

        // Print real tool and wick movement into the same 8 × 12 format as the
        // pocket lessons. Key hints stay live in the player for remapped controls.
        IEnumerator RecordWorkshopLessons(string dir,StringBuilder report)
        {
            VerifyShift(proofTarget && AudioListener.volume==0,"Stummes Aufnahmeprofil für die Werkstatt");
            Random.InitState(591133);
            yield return StartQuarryCheck();
            var body=rig.GetComponent<CharacterController>();body.enabled=false;
            var eye=rig.Eye.transform;
            var path=wickBeds[0];
            var forward=Vector3.ProjectOnPlane(path.Knot-path.Root,Vector3.up).normalized;
            var right=Vector3.Cross(Vector3.up,forward);
            var knot=path.Knot;var ring=WickRing(path,true);
            var face=Vector3.ProjectOnPlane(ring-knot,Vector3.up).normalized;
            var foot=knot-forward*1.67f;
            var choice=ring-face*1.55f;
            var end=path.End(true);
            var pick=end-forward*1.18f;
            float oldView=rig.Eye.fieldOfView;
            int rate=Time.captureFramerate;
            void Shot(Vector3 spot,Vector3 target)
            {
                rig.transform.position=new Vector3(spot.x,FindGround(spot.x,spot.z)+.06f,spot.z);
                eye.LookAt(target);
            }
            float Ease(int frame,int start,int stop)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,stop,frame));
            try
            {
                surface.Flush();Physics.SyncTransforms();
                teachPlayer=false;recordingWorkshop=true;
                Time.captureFramerate=30;
                rig.Eye.fieldOfView=61;
                yield return LessonShot(dir,Lessons[WickChapter],(n,t)=>{
                    if(n<47)
                    {
                        Shot(path.Root-forward*1.2f+right*(.22f-.43f*t),path.Root+Vector3.up*(.15f*(1-Ease(n,0,14))));
                        if(n==10) rig.Stroke();
                        if(n==15)
                        {
                            Send(Act.Cut,0);
                            VerifyShift(economy.Wick(0).Phase==WickPhase.Exposed,"Film braucht den freigelegten Zopf");
                            surface.Flush(); Physics.SyncTransforms();
                        }
                        if(n==45)
                        {
                            WickUse(rig.transform.position,true);
                            VerifyShift(economy.Wick(0).Phase==WickPhase.Fork,"Zündung für Lehrfilm");
                        }
                    }
                    else if(n<108)
                    {
                        float x=Ease(n,68,87);
                        Shot(Vector3.Lerp(foot,choice,x),Vector3.Lerp(knot+forward*.42f,ring,x));
                        if(n<63) TickWicks(170);
                        wickPrompt=0;
                        wickRing=AimedWickRing(path,rig.transform.position+Vector3.up*1.52f,PlayAim*Vector3.forward);
                    }
                    else if(n<157)
                    {
                        if(n==108)
                        {
                            WickUse(rig.transform.position,true);
                            VerifyShift(economy.Wick(0).Phase==WickPhase.LongBurn,"Doppelring im Film");
                        }
                        TickWicks(105);
                        float u=(n-108)/48f;
                        Vector3 at=path.Point(2,Mathf.Clamp01(u+.07f));
                        var camera=Vector3.Lerp(at-face*2.15f+right*.37f,pick,Ease(n,140,156));
                        Shot(camera,at+Vector3.up*.21f);
                    }
                    else
                    {
                        Shot(pick,end+Vector3.up*.2f);
                        if(n==165)
                        {
                            WickUse(rig.transform.position,true);
                            VerifyShift(economy.Wick(0).Phase==WickPhase.Spent,"Honigwachs für den Lehrfilm");
                        }
                        if(n>=165) wickPullAt[0]=Time.unscaledTime-(n-165)*.051f;
                    }
                    WickFrame();
                },12);

                wickPrompt=wickTrack=wickRing=-1;
                rig.Eye.fieldOfView=68;
                rig.transform.position=Workshop.Spawn;
                VerifyShift(economy.IssueTestTool(UpgradeId.Scraper),"Handschaber für Lehrfilm");
                Equip(0); ResetToolBelt();
                yield return LessonShot(dir,Lessons[WheelChapter],(n,t)=>{
                    eye.LookAt(Workshop.Spawn+new Vector3(Mathf.Sin(t*4.8f)*1.12f,.54f,5f));
                    if(n==16) BeginToolWheel(false);
                    if(n>=43 && n<=70)
                        AimToolWheel(Vector2.Lerp(ToolVector(0)*.10f,ToolVector(1),Ease(n,43,65)));
                    if(n==98) ReleaseToolWheel(2);
                    if(n==115) VerifyShift(selected==1,"Rad im Film");
                    if(n==145)
                    {
                        BeginToolWheel(false);ReleaseToolWheel(.07f);
                        VerifyShift(selected==0,"Rückwechsel im Film");
                    }
                    WickFrame();
                },12);
                report.AppendLine("Zwei stumme Aufnahmen aus der Spielkamera. Docht anzünden, Doppelring bestätigen, Honigwachs einsammeln. Werkzeugrad öffnen, Handschaber wählen, Handklinge zurückholen.");
            }
            finally
            {
                recordingWorkshop=false;CancelToolWheel();body.enabled=true;
                Time.captureFramerate=rate;rig.Eye.fieldOfView=oldView;
                EndSession();
            }
        }
    }
}
