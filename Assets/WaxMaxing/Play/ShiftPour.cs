using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        readonly WorkshopHistory<int> forgeHistory=new WorkshopHistory<int>();
        readonly MouldFill crucible=new MouldFill();
        readonly BladeProfile[] recentBlades=new BladeProfile[3];
        bool forgeKilnEdit,forgeMirror,forgeGesture,forgePourHeld,forgeAssisted,forgeWaiting,forgeRejected;
        float forgeTip,forgeTravel,forgeClock;
        // Help films compress the two pours into short loops. Normal play is
        // always driven by unscaled time, even while the solo world is paused.
        float? pourSampleStep;
        float PourStep=>pourSampleStep??Mathf.Min(.075f,Time.unscaledDeltaTime);
        int forgeHover=-1,forgeTarget=-1,forgeOrder=-1;
        bool ForgeEditing=>!forgeAtKiln || forgeKilnEdit;
        ForgeFrame ForgeBed=>forgeAtKiln?forgePress:forgeFieldFrame;
        bool HandCasting=>forgeAtKiln && !forgeKilnEdit && !forgeAcknowledged && !forgeWaiting && !forgeRejected;

        // Only this player's last three distinct *confirmed* patterns. Loading one
        // changes the draft and can be undone just like a freehand stroke.
        string ForgeShelf(int i)=>forgeDraftKey+".print."+i;
        void ReadBladeShelf()
        {
            for(int i=0;i<recentBlades.Length;i++)
            {
                int bits=ShiftPrefs.GetInt(ForgeShelf(i),0);
                recentBlades[i]=BladeProfile.IsValid(bits)?new BladeProfile(bits):default;
            }
        }
        void KeepBlade(BladeProfile profile)
        {
            if(profile.IsEmpty || forgeDraftKey==null || profile.Bits==recentBlades[0].Bits) return;
            int dest=0;
            while(dest<recentBlades.Length-1 && recentBlades[dest].Bits!=profile.Bits) dest++;
            for(int i=dest;i>0;i--) recentBlades[i]=recentBlades[i-1];
            recentBlades[0]=profile;
            for(int i=0;i<recentBlades.Length;i++) ShiftPrefs.SetInt(ForgeShelf(i),recentBlades[i].Bits);
            ShiftPrefs.Save();
        }
        void FinishStroke()
        {
            forgeGesture=false;forgeMouse=forgeStroke=-1;
        }
        void EditMould(BladeProfile profile,bool record=true,bool stroke=false)
        {
            if(profile.Bits==forgeShape.Bits) return;
            if(record) forgeHistory.Edit(profile.Bits,stroke && forgeGesture);
            if(stroke) forgeGesture=true;
            forgeShape=profile;
            ForgeBed.SetProfile(profile);
            crucible.Set(profile);
            if(Time.unscaledTime-forgeScratchAt>=.095f)
            {forgeScratchAt=Time.unscaledTime;sound.Cue("ritzen");}
        }
        void StepMould(bool redo)
        {
            FinishStroke();
            EditMould(new BladeProfile(forgeHistory.Step(redo)),false);
        }
        static bool HistoryKey(Event e,out bool redo)
        {
            redo=false;
            if(e.type!=EventType.KeyDown || !(e.control || e.command) ||
                (e.keyCode!=KeyCode.Z && e.keyCode!=KeyCode.Y)) return false;
            redo=e.keyCode==KeyCode.Y || e.shift;
            e.Use();return true;
        }
        void StopPour()
        {
            forgeHover=forgeTarget=-1;
            forgeAssisted=forgePourHeld=false;
            forgeTip=forgeTravel=forgeClock=0;
            if(sound) sound.EndPour();
        }
        void ShapeAtKiln(bool next=false)
        {
            StopPour();FinishStroke();
            forgeAcknowledged=forgeRejected=forgeWaiting=false;
            forgeKilnEdit=true;forgeOrder=-1;forgeCastTime=-100;
            if(next)
            {
                forgeShape=forgeHolding?forgeImprint:default;
                forgeHistory.Clear(forgeShape.Bits);
                forgePress.SetProfile(forgeShape);
            }
            crucible.Set(forgeShape);
            forgePress.CastPose(-1);
            forgePress.Guide(-20,0,false,false,true);
        }
        void ChargeMould()
        {
            if(!forgeAtKiln || forgeShape.IsEmpty || forgeWaiting || page!=Page.Forge) return;
            FinishStroke();StopPour();
            forgeAcknowledged=forgeRejected=false;forgeKilnEdit=false;
            forgeOrder=-1;forgeCastTime=-100;
            if(forgeHolding && forgeShape.Bits!=forgeImprint.Bits)
            {
                forgeImprint=forgeShape;
                if(forgeCarried) forgeCarried.SetProfile(forgeShape);
                StoreForgeDraft();
            }
            forgePress.StowStylus();forgePress.CastPose(-1);
            crucible.Set(forgeShape);
        }

        bool BedPosition(Rect panel,Vector2 mouse,float height,out Vector3 local)
        {
            local=default;
            if(panel.Contains(mouse) || canvasW<1 || canvasH<1) return false;
            var frame=ForgeBed.transform;
            var plane=new Plane(frame.up,frame.TransformPoint(Vector3.up*height));
            var pointer=new Vector3(mouse.x*Screen.width/canvasW,(canvasH-mouse.y)*Screen.height/canvasH,0);
            var ray=rig.Eye.ScreenPointToRay(pointer);
            if(!plane.Raycast(ray,out float distance)) return false;
            local=frame.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(local.x)<ForgeFrame.Width*.5f && Mathf.Abs(local.z)<ForgeFrame.Length*.5f;
        }
        void IngotInput(Rect panel,Event evt)
        {
            if(evt.type==EventType.MouseLeaveWindow || (evt.type==EventType.MouseUp && evt.button==0)) forgePourHeld=false;
            if(evt.type==EventType.Layout || evt.type==EventType.Used || evt.type==EventType.Ignore) return;
            forgeHover=-1;
            if(!BedPosition(panel,evt.mousePosition,.052f,out var point)) return;
            float x=(.5f+point.x/ForgeFrame.Width)*BladeProfile.Columns-.5f;
            float y=(.5f+point.z/ForgeFrame.Length)*BladeProfile.Rows-.5f;
            int at=Mathf.RoundToInt(x)+Mathf.RoundToInt(y)*BladeProfile.Columns;
            if(crucible.HasRoom(at)) forgeHover=at;
            else if((crucible.Bits&(1<<at))==0) forgeHover=crucible.Closest(x,y,.76f);
            if(evt.type==EventType.MouseDown && evt.button==0)
            {
                forgePourHeld=true;
                forgeAssisted=false;
                evt.Use();
            }
        }
        void CastFailed()
        {
            if(!forgeWaiting) return;
            forgeWaiting=false;forgeRejected=true;StopPour();
        }
        void AdvancePour(float dt)
        {
            if(forgeWaiting && Time.unscaledTime-forgeRequested>6) CastFailed();
            if(!HandCasting) return;
            bool steady=StillWax;
            if(!visualCheck && !Application.isFocused) {forgeAssisted=forgePourHeld=false;forgeHover=-1;}
            if(!visualCheck && forgePourHeld && !(menuCursor?gamepad.Held(WorkshopPad.Key.A):Input.GetMouseButton(0))) forgePourHeld=false;
            if(forgeAssisted)
            {
                if(!crucible.HasRoom(forgeTarget))
                    forgeTarget=crucible.Closest(forgeTarget<0?0:forgeTarget%MouldFill.Width,
                        forgeTarget<0?BladeProfile.Rows-1:forgeTarget/MouldFill.Width,10);
            }
            else forgeTarget=crucible.HasRoom(forgeHover)?forgeHover:-1;
            bool active=(forgeAssisted || forgePourHeld) && forgeTarget>=0;
            int mark=forgeTarget>=0?forgeTarget:crucible.Closest(0,BladeProfile.Rows-1,10);
            forgePress.Guide(mark<0?-20:mark%MouldFill.Width,mark/MouldFill.Width,false,forgeTarget>=0,false);
            var landing=ForgeFrame.Centre(Mathf.Max(0,mark));
            bool aligned=forgePress.Aim(landing,dt,steady);
            active &= aligned;
            forgeTip=Mathf.MoveTowards(forgeTip,active?1:0,dt*(steady?30:6.7f));
            float oldTravel=forgeTravel;
            forgeTravel=active && forgeTip>=.48f ? Mathf.Min(1,forgeTravel+dt*9.5f):0;
            forgeClock+=dt;
            // Do not bank flow between pockets or while the ladle is in transit.
            if(forgeTravel>=1)
            {
                int before=crucible.FilledPockets;
                crucible.Pour(forgeTarget,Mathf.Max(0,dt-(1-oldTravel)/9.5f));
                if(before<crucible.FilledPockets && !crucible.Full && sound) sound.Cue("mulde");
            }
            landing.y=Mathf.Max(.03f,.025f+.052f*crucible.Level(mark));
            forgePress.Flow(crucible,landing,forgeTip,forgeTravel,forgeClock,steady);
            if(sound) sound.Pour(forgeTravel>0,crucible.Fraction,false);
            if(crucible.Full)
            {
                StopPour();forgePress.Guide(-20,0,false,false,false);
                PourForgeBlade(forgeShape);
            }
        }
    }
}
