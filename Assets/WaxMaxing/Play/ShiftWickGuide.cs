using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Keep the map destination. This short-lived guide belongs to the wick,
        // not to the player's route, and yields to other local interactions.
        int WickGuideIndex()
        {
            if(wickBeds==null || trial || Racing || Inspecting) return -1;
            if(wickPrompt>=0) return economy.Wick(wickPrompt).Phase==WickPhase.Spent?-1:wickPrompt;
            if(wickTrack<0 || context.Length!=0) return -1;
            var state=economy.Wick(wickTrack);
            var path=wickBeds[wickTrack];
            if(state.Phase<WickPhase.Fork || state.Phase==WickPhase.Spent ||
               (rig.transform.position-path.Knot).sqrMagnitude>13*13)
            { wickTrack=-1;return -1; }
            if(state.Core && economy.Free(net.LocalPlayerId)==0) return -1;
            return wickTrack;
        }

        static int BranchWax(bool far)=>(far?Economy.LongWickYield:Economy.ShortWickYield)/Economy.Wu;

        void DrawWickGuide(int index,PlayerAccount account,float cx,float cy)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var state=economy.Wick(index);
            var path=wickBeds[index];
            bool full=account.Inventory>=account.Capacity;
            float row=canvasH-186;
            var sight=new Vector2(cx,cy);
            if(state.Phase==WickPhase.Buried)
            {
                if(full) { WickCaption("Tasche voll   ·   Geh zum Ofen",Sign.Bag,row); return; }
                if(selected==3) { Interaction(ActionHint("ToolWheel"),"Klinge wählen",row); return; }
                DrawWickPoint(path.Root,"Docht",SeaGlass,sight);
                Interaction(ActionHint("Work"),"Wachs am Fuß des Dochts abschaben",row);
            }
            else if(state.Phase==WickPhase.Exposed)
                Interaction(ActionHint("Use"),"Docht anzünden",row);
            else if(state.Phase==WickPhase.Fork)
                DrawWickFork(path,state,sight,row);
            else if(state.Core && wickPrompt==index)
            {
                if(full) WickCaption("Tasche voll   ·   Das Wachs bleibt hier",Sign.Bag,row);
                else Interaction(ActionHint("Use"),Wu(state.Honey)+" WU Honigwachs nehmen",row);
            }
            else
            {
                int duration=state.Long?Economy.LongWickTime:Economy.ShortWickTime;
                var point=state.Core?path.End(state.Long):path.Point(state.Long?2:1,1-state.Milliseconds/(float)duration);
                int reward=BranchWax(state.Long);
                string amount=state.Core?Wu(state.Honey):reward.ToString();
                DrawWickPoint(point+Vector3.up*.21f,amount+" WU",Gold,sight);
                string hint=state.Core?"Geh zum leuchtenden Wachsband":"Folge dem Funken";
                WickCaption(hint,Sign.Fire,row);
            }
        }

        void WickCaption(string label,Sign sign,float y)
        {
            float w=LineSize(label,signValue)+55,x=(canvasW-w)*.5f;
            HudPlate(new Rect(x,y,w,39));
            Glyph(new Rect(x+12,y+9,21,21),sign,Gold);
            Write(x+41,y,w-47,39,label,signValue);
        }

        void DrawWickFork(WickCourse path,WickVein state,Vector2 sight,float row)
        {
            var a=WickRing(path,false);var b=WickRing(path,true);
            var shortAt=WickAnchor(a);var longAt=WickAnchor(b);
            var one=LabelAboveWick(shortAt,sight);
            var two=LabelAboveWick(longAt,sight);
            // The branches can line up when viewed from the side. Separate only
            // the captions, keeping both pointers attached to their own rings.
            if(Mathf.Abs(one.x-two.x)<163 && Mathf.Abs(one.y-two.y)<48)
            {
                if(shortAt.y<=longAt.y) one.y=two.y<177?two.y+54:two.y-54;
                else two.y=one.y<177?one.y+54:one.y-54;
            }
            WickPin(shortAt,one,BranchWax(false)+" WU",SeaGlass,wickRing==0,"Kurz");
            WickPin(longAt,two,BranchWax(true)+" WU",Gold,wickRing==1,"Lang");
            if(recordingWorkshop) return;
            var origin=rig.transform.position+Vector3.up*1.52f;
            bool close=wickRing>=0 || RingInReach(origin,a) || RingInReach(origin,b);
            string key=wickRing>=0?ActionHint("Use"):"";
            string instruction=wickRing>=0?BranchWax(wickRing==1)+" WU wählen":
                close?"Ziele auf einen der beiden Ringe":"Geh näher an einen Ring";
            int seconds=Mathf.Max(1,Mathf.CeilToInt(state.Milliseconds*.001f));
            string timer="In "+seconds+" s automatisch "+BranchWax(false)+" WU";
            float icon=wickRing>=0?KeyWidth(key):24;
            float inside=LineSize(instruction,signValue)+icon+10;
            float width=Mathf.Max(inside,LineSize(timer,briefCentre)+20)+36;
            float x=(canvasW-width)*.5f;float y=row-20;
            HudPlate(new Rect(x,y,width,71),wickRing>=0);
            float start=(canvasW-inside)*.5f;
            if(wickRing>=0) HintCap(start,y+8,key);
            else Glyph(new Rect(start,y+9,22,22),close?Sign.Locate:Sign.Route,Brass);
            Write(start+icon+10,y+5,inside-icon-8,30,instruction,signValue);
            Write(x+10,y+32,width-20,21,timer,briefCentre);
            TrackLine(new Rect(x+19,y+57,width-38,5),state.Milliseconds/(float)Economy.WickChoiceTime,Gold);
        }

        void DrawWickPoint(Vector3 world,string caption,Color ink,Vector2 sight)
        {
            Vector2 point=WickAnchor(world);
            WickPin(point,LabelAboveWick(point,sight),caption,ink,false,null);
        }

        Vector2 WickAnchor(Vector3 point)
        {
            var cam=rig.Eye;
            var uv=cam.WorldToViewportPoint(point);
            if(uv.z<=.06f)
                return new Vector2(cam.transform.InverseTransformPoint(point).x<0?-canvasW:2*canvasW,canvasH*.46f);
            return new Vector2(uv.x*canvasW,(1-uv.y)*canvasH);
        }

        Vector2 LabelAboveWick(Vector2 anchor,Vector2 sight)
        {
            float x=Mathf.Clamp(anchor.x,102,canvasW-102);
            float y=Mathf.Clamp(anchor.y-66,135,canvasH-266);
            if(Mathf.Abs(x-sight.x)<132 && Mathf.Abs(y-sight.y)<111)
                y=Mathf.Clamp(sight.y-124,135,canvasH-266);
            return new Vector2(x,y);
        }

        void WickPin(Vector2 anchor,Vector2 at,string caption,Color ink,bool chosen,string branch)
        {
            float w=branch==null?LineSize(caption,shortGoal)+49:148;
            float x=at.x-w*.5f, y=at.y-18;
            Vector2 dir=anchor-at;
            float distance=dir.magnitude;
            if(distance>1)
            {
                dir/=distance;
                float edge=Mathf.Min((w*.5f)/Mathf.Max(.001f,Mathf.Abs(dir.x)),18/Mathf.Max(.001f,Mathf.Abs(dir.y)));
                float nudge=!StillWax && (chosen || Time.unscaledTime-wickCueAt<.8f)?3*Mathf.Sin(Time.unscaledTime*7):0;
                float d=Mathf.Min(distance-17,edge+46)+nudge;
                if(d>edge+8)
                {
                    Vector2 tip=at+dir*d;
                    Spur(at+dir*(edge-3),tip-dir*5,ink,false);
                    var matrix=GUI.matrix;
                    WaxInterface.RotateAbout(tip,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg+90);
                    Glyph(Square(tip,20),Sign.Pointer,PressInk);
                    Glyph(Square(tip,15),Sign.Pointer,ink);
                    GUI.matrix=matrix;
                }
            }
            var plate=new Rect(x,y,w,36);
            CastFace(new Rect(x-2,y-2,w+4,41),PressInk,19);
            CastFace(plate,ink,18);
            if(!chosen) CastFace(Inset(plate,1.5f),Cocoa,17);
            Color icon=chosen?Cocoa:ink;
            Glyph(new Rect(x+10,y+8,20,20),chosen?Sign.Check:Sign.Drop,icon);
            Color old=shortGoal.normal.textColor;
            shortGoal.normal.textColor=chosen?Cocoa:Silk;
            Write(x+35,y,w-40,36,caption,shortGoal);
            shortGoal.normal.textColor=old;
            if(branch==null) return;
            var prev=briefCentre.normal.textColor;
            briefCentre.normal.textColor=icon;
            Write(x+w-56,y,47,36,branch,briefCentre);
            briefCentre.normal.textColor=prev;
        }
    }
}
