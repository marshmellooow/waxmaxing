using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Vector3 PressPosition=Workshop.Furnace+new Vector3(-1.30f,-.080f,.08f);
        ForgeFrame forgeFieldFrame,forgePress,forgeCarried;
        Transform forgeHand,forgeKnife,forgeScraper;
        BladeProfile forgeShape,forgeImprint;
        bool forgeAtKiln,forgeHolding,forgeAcknowledged,forgeViewOpen;
        int forgeHandBits=-1,forgeStroke=-1;
        float forgeRequested=-100,forgeCastTime=-100,forgePickedUp=-100,forgeScratchAt=-100;
        float? forgeSampleTime;
        Vector3 forgePickupPosition,forgePreviousEye;
        Quaternion forgePickupRotation,forgePreviousLook;
        float forgePreviousFov;
        bool forgeHandWasShown;
        string forgeDraftKey;

        bool ForgeAvailable => Stage>=6 && playing && economy!=null && rig && net;

        void ForgeReady()
        {
            if(!forgeHand) forgeHand=rig.Eye.transform.Find("Werkzeughand");
            if(!forgePress)
                forgePress=ForgeFrame.Create(site,PressPosition,Quaternion.Euler(0,180,0),true);
            if(forgeDraftKey==null)
            {
                // Unfired moulds travel with the local player, keyed by workshop and field like the accepted tool.
                forgeDraftKey="forge.mould."+net.LocalPlayerId+"."+economy.HostId+"."+field.Seed+(developerTest?".probe":"");
                ReadBladeShelf();
                if(!visualCheck && !crewCheck && !campaignCheck && !scaleCheck && !shiftCheck && !smoke && !benchmarking)
                {
                    int bits=ShiftPrefs.GetInt(forgeDraftKey,0);
                    if(bits!=0 && BladeProfile.IsValid(bits))
                    {
                        forgeImprint=new BladeProfile(bits);forgeHolding=true;
                        forgeCarried=ForgeFrame.Create(site,rig.Eye.transform.position,Quaternion.identity,false);
                        forgeCarried.SetProfile(forgeImprint);forgeCarried.StowStylus();
                    }
                }
            }
        }
        void StoreForgeDraft()
        {
            if(forgeDraftKey==null || visualCheck || crewCheck || campaignCheck || scaleCheck || shiftCheck || smoke || benchmarking) return;
            if(forgeHolding) ShiftPrefs.SetInt(forgeDraftKey,forgeImprint.Bits);
            else ShiftPrefs.DeleteKey(forgeDraftKey);
            ShiftPrefs.Save();
        }
        bool ForgeTarget(out RaycastHit hit)
        {
            var eye=rig.Eye.transform;
            return Physics.Raycast(eye.position,eye.forward,out hit,3.25f,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore) &&
                hit.collider.gameObject.layer==9 && Vector3.Dot(hit.normal,Vector3.up)>.48f;
        }
        bool UseForge()
        {
            if(!ForgeAvailable || page!=Page.Game) return false;
            if(Near(rig.transform.position,Workshop.Furnace)) {OpenForgeKiln();return true;}
            if(ForgeTarget(out var hit)) {BeginForgeFrame(hit.point,hit.normal);return true;}
            Say(forgeHolding?"Trage den Abdruck zum Schmelzofen.":"Richte den Blick auf eine flache Stelle im Wachs.");return true;
        }

        void BeginForgeFrame(Vector3 point,Vector3 normal)
        {
            if(!ForgeAvailable || page!=Page.Game) return;
            ForgeReady();
            Vector3 up=normal.normalized;
            var forward=Vector3.ProjectOnPlane(rig.transform.forward,up);
            if(forward.sqrMagnitude<.01f) forward=Vector3.ProjectOnPlane(Vector3.forward,up);
            var rotation=Quaternion.LookRotation(forward,up);
            if(!forgeFieldFrame || (forgeFieldFrame.transform.position-point).sqrMagnitude>.48f*.48f)
            {
                if(forgeFieldFrame) Destroy(forgeFieldFrame.gameObject);
                forgeFieldFrame=ForgeFrame.Create(site,point+up*.012f,rotation,false);
                forgeShape=forgeHolding?forgeImprint:default;
            }
            else forgeShape=new BladeProfile(forgeFieldFrame.Profile);
            forgeAcknowledged=false;forgeAtKiln=false;forgeFieldFrame.SetProfile(forgeShape);
            OpenForgeView();
        }
        void SetForgeCell(int x,int row,bool filled,int from=-1)
        {
            if(page!=Page.Forge || !ForgeEditing || !ForgeBed || x<0 || x>=BladeProfile.Columns || row<0 || row>=BladeProfile.Rows) return;
            int to=row*BladeProfile.Columns+x;
            var next=WorkshopPatterns.Stroke(forgeShape,from<0?to:from,to,filled,forgeMirror);
            if(next.Bits==forgeShape.Bits) return;
            EditMould(next,true,true);
            if(filled) ForgeBed.CutMark(x,row);
        }
        void TakeForgeImprint()
        {
            if(page!=Page.Forge || forgeAtKiln || forgeShape.IsEmpty || !forgeFieldFrame) return;
            if(forgeCarried) {forgeCarried.gameObject.SetActive(false);Destroy(forgeCarried.gameObject);}
            forgeCarried=forgeFieldFrame;forgeFieldFrame=null;forgeCarried.StowStylus();
            forgePickedUp=Time.unscaledTime;forgePickupPosition=forgeCarried.transform.position;forgePickupRotation=forgeCarried.transform.rotation;
            forgeHolding=true;forgeImprint=forgeShape;StoreForgeDraft();
            SetPage(Page.Game);Say("Abdruck aufgenommen · bring ihn zum Schmelzofen.");sound.Cue("coin");
        }
        void OpenForgeKiln()
        {
            if(!ForgeAvailable || page!=Page.Game || !Near(rig.transform.position,Workshop.Furnace)) return;
            ForgeReady();
            var own=economy.Get(net.LocalPlayerId).Blade;
            forgeShape=forgeHolding?forgeImprint:!economy.LastCasting.IsEmpty?economy.LastCasting:own;
            forgeAtKiln=true;forgeAcknowledged=false;forgeCastTime=-100;
            forgePress.SetProfile(forgeShape);forgePress.CastPose(-1);
            OpenForgeView();
            if(forgeShape.IsEmpty || (!forgeHolding && own.Bits==forgeShape.Bits)) ShapeAtKiln();
            else ChargeMould();
        }
        void OpenForgeView()
        {
            var eye=rig.Eye;
            forgePreviousEye=eye.transform.localPosition;forgePreviousLook=eye.transform.localRotation;
            forgePreviousFov=eye.fieldOfView;forgeHandWasShown=forgeHand && forgeHand.gameObject.activeSelf;
            if(forgeHand) forgeHand.gameObject.SetActive(false);
            if(forgeCarried) forgeCarried.gameObject.SetActive(false);
            forgeViewOpen=true;FinishStroke();noticeUntil=0;
            forgeHistory.Clear(forgeShape.Bits);
            crucible.Set(forgeShape);
            SetPage(Page.Forge);PoseForgeCamera();
        }
        void LeaveForge()
        {
            if(!forgeViewOpen) return;
            EndSample();
            forgeViewOpen=false;FinishStroke();StopPour();
            if(forgeFieldFrame) {forgeFieldFrame.RestStylus();forgeFieldFrame.Guide(-20,0,false,false,false);}
            if(forgeAtKiln && forgePress)
            {
                forgePress.StowStylus();
                if(!forgeAcknowledged) forgePress.CastPose(-1);
            }
            if(rig && rig.Eye)
            {
                rig.Eye.transform.SetLocalPositionAndRotation(forgePreviousEye,forgePreviousLook);
                rig.Eye.fieldOfView=forgePreviousFov;
            }
            if(forgeHand) forgeHand.gameObject.SetActive(forgeHandWasShown);
            if(forgeCarried) forgeCarried.gameObject.SetActive(forgeHolding);
        }
        void PourForgeBlade(BladeProfile blade)
        {
            if(!ForgeAvailable || page!=Page.Forge || !forgeAtKiln || forgeWaiting || !BladeProfile.IsValid(blade.Bits)) return;
            forgeOrder=blade.Bits;forgeRequested=Time.unscaledTime;
            forgeWaiting=true;forgeRejected=forgeKilnEdit=false;
            forgePress.StowStylus();forgePress.StopStream();
            if(!Near(rig.transform.position,Workshop.Furnace)) {CastFailed();return;}
            Send(Act.CastBlade,blade.Bits);
        }
        void CastForgeEvent(string who)
        {
            if(!ForgeAvailable || !economy.IsOnline(who)) return;
            var blade=economy.Get(who).Blade;
            bool local=who==net.LocalPlayerId;
            bool inView=page==Page.Forge && forgeAtKiln && forgeOrder==blade.Bits;
            bool cooling=inView && !blade.IsEmpty && crucible.Full && crucible.Bits==blade.Bits;
            if(local)
            {
                forgeWaiting=false;
                KeepBlade(blade);
                if(forgeHolding && forgeImprint.Bits==blade.Bits)
                {
                    forgeHolding=false;forgeImprint=default;StoreForgeDraft();
                    if(forgeCarried) {forgeCarried.gameObject.SetActive(false);Destroy(forgeCarried.gameObject);forgeCarried=null;}
                }
                if(!blade.IsEmpty && selected>1) Equip(0);
                if(inView)
                {
                    forgeShape=blade;forgeAcknowledged=true;forgeRejected=forgeKilnEdit=false;
                    forgePress.StowStylus();
                }
                if(!Application.isBatchMode) sound.Cue(blade.IsEmpty?"coin":cooling?"ausheben":"klingenguss");
            }
            if(!Application.isBatchMode && (page!=Page.Forge || (local && inView)))
            {
                ForgeReady();forgePress.SetProfile(blade);forgeCastTime=Time.unscaledTime-(cooling?.99f:0);
            }
        }
        void ResetForge()
        {
            if(page==Page.Forge) LeaveForge();
            if(forgeSample) {forgeSample.gameObject.SetActive(false);Destroy(forgeSample.gameObject);forgeSample=null;}
            if(forgeFieldFrame) {forgeFieldFrame.gameObject.SetActive(false);Destroy(forgeFieldFrame.gameObject);}
            if(forgeCarried) {forgeCarried.gameObject.SetActive(false);Destroy(forgeCarried.gameObject);}
            if(forgePress) {forgePress.gameObject.SetActive(false);Destroy(forgePress.gameObject);}
            forgeFieldFrame=forgeCarried=forgePress=null;
            if(forgeKnife) ForgeTool.Apply(site,forgeKnife,default,false);
            if(forgeScraper) ForgeTool.Apply(site,forgeScraper,default,false);
            forgeShape=forgeImprint=default;forgeHolding=false;forgeHandBits=-1;forgeDraftKey=null;
            forgeAcknowledged=forgeWaiting=forgeRejected=forgeKilnEdit=forgeMirror=false;
            forgeOrder=-1;forgeRequested=forgeCastTime=forgePickedUp=-100;forgeSampleTime=null;
        }
        void ForgeLateUpdate()
        {
            if(!ForgeAvailable || Application.isBatchMode && page!=Page.Forge) return;
            ForgeReady();
            var blade=economy.Get(net.LocalPlayerId).Blade;
            if(forgeHandBits!=blade.Bits && forgeHand)
            {
                forgeHandBits=blade.Bits;
                if(!forgeKnife) forgeKnife=forgeHand.Find("BenchKnife");
                if(!forgeScraper) forgeScraper=forgeHand.Find("DrawScraper");
                ForgeTool.Apply(site,forgeKnife,blade,false);ForgeTool.Apply(site,forgeScraper,blade,false);
            }
            if(page==Page.Forge)
            {
                PoseForgeCamera();
                if(tryingBlade) AdvanceSample();
                if((ForgeEditing || tryingBlade) && ForgeBed) ForgeBed.StepShavings(StillWax);
                if(forgeAtKiln && !tryingBlade) AdvancePour(PourStep);
            }
            if(forgePress && forgeCastTime>=0 && !tryingBlade)
            {
                float age=forgeSampleTime??(Time.unscaledTime-forgeCastTime);
                forgePress.CastPose(StillWax?2:age);
                if(page!=Page.Forge && age>2.8f) {forgePress.CastPose(-1);forgeCastTime=-100;}
            }
            if(forgeCarried && page!=Page.Forge)
            {
                var eye=rig.Eye.transform;
                var t=forgeCarried.transform;
                float a=StillWax?1:Mathf.SmoothStep(0,1,(Time.unscaledTime-forgePickedUp)/.38f);
                t.position=Vector3.Lerp(forgePickupPosition,eye.TransformPoint(new Vector3(-.259f,-.196f,.478f)),a);
                t.rotation=Quaternion.Slerp(forgePickupRotation,eye.rotation*Quaternion.Euler(-17,5,9),a);
                t.localScale=Vector3.one*Mathf.Lerp(1,.34f,a);
                bool show=page==Page.Game && forgeHolding;
                if(forgeCarried.gameObject.activeSelf!=show) forgeCarried.gameObject.SetActive(show);
            }
        }
        void PoseForgeCamera()
        {
            var mount=forgeAtKiln?forgePress:forgeFieldFrame;if(!mount) return;
            var t=mount.transform;var eye=rig.Eye;
            float offset=Mathf.Clamp(.345f-eye.aspect*.077f,.13f,.25f);
            Vector3 look=t.TransformPoint(new Vector3(-offset,forgeAtKiln?.16f:.062f,0));
            Vector3 position=look+t.up*(forgeAtKiln?1.08f:1.06f)-t.forward*(forgeAtKiln?.79f:.62f);
            eye.transform.SetPositionAndRotation(position,Quaternion.LookRotation(look-position,t.up));
            // On a narrow window keep the far edge and the entire grip side in
            // reach without moving the camera behind the player or a wall.
            eye.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(24*Mathf.Deg2Rad)*Mathf.Max(1,1.56f/eye.aspect));
        }
    }
}
