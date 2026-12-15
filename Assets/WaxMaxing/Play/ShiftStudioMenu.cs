using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void ChangeLamp(BeaconDesign next,bool stroke=false)
        {
            if(working.Bits==next.Bits) return;
            studioHistory.Edit(next.Bits,stroke && contourGesture);
            if(stroke) contourGesture=true;
            else { turning=-1; sound.Cue("sample"); }
            castNotice=null;
            working=next;modelCandle.Form(next);
        }
        void StepLamp(bool redo)
        {
            turning=-1;
            working=new BeaconDesign(studioHistory.Step(redo));modelCandle.Form(working);
            castNotice=null;
        }
        void RefineLamp(bool reverse)
        {
            var next=working;
            for(int i=0;i<BeaconDesign.Steps;i++)
            {
                int w=reverse?working.Width(BeaconDesign.Steps-1-i):
                    Mathf.RoundToInt((working.Width(Mathf.Max(0,i-1))+2*working.Width(i)+
                    working.Width(Mathf.Min(BeaconDesign.Steps-1,i+1)))*.25f);
                next=next.Turn(i,w);
            }
            ChangeLamp(next);
        }
        Vector2 ContourGrip(int index,int side)
        {
            // Project the silhouette itself so a twisted or star-shaped edge
            // stays under the cursor, even when the player parks the spindle.
            var matrix=rig.Eye.projectionMatrix*rig.Eye.worldToCameraMatrix*modelCandle.transform.localToWorldMatrix;
            float best=-100,high=0;
            for(int i=0;i<TurnedLight.Facets;i++)
            {
                var point=matrix.MultiplyPoint(modelCandle.Point(index*5+1,i));
                if(point.x*side<=best) continue;
                best=point.x*side;high=point.y;
            }
            return new Vector2((best*side+1)*.5f*canvasW,(1-high)*.5f*canvasH);
        }

        void DragContour(float centre,float bottom,float px)
        {
            Event e=PadPointer.Current;
            var mouse=e.mousePosition;
            var area=new Rect(centre-178,bottom-12*px,356,12*px+14);
            if(e.type==EventType.MouseUp || e.type==EventType.MouseLeaveWindow) turning=-1;
            bool down=e.type==EventType.MouseDown && area.Contains(mouse) && e.button==0;
            int side=mouse.x<centre?-1:1;
            if(down || turning>=0 && e.type==EventType.MouseDrag)
            {
                int knot=Mathf.Clamp(Mathf.RoundToInt((bottom-mouse.y)/(1.014f*px)),0,BeaconDesign.Steps-1);
                int nearest=knot;
                float distance=float.MaxValue;
                for(int i=Mathf.Max(0,knot-1);i<=Mathf.Min(knot+1,BeaconDesign.Steps-1);i++)
                {
                    float d=Mathf.Abs(ContourGrip(i,side).y-mouse.y);
                    if(d<distance) {distance=d;nearest=i;}
                }
                knot=nearest;
                float radius=TurnedLight.Radius(working.Width(knot));
                float onScreen=Mathf.Abs(ContourGrip(knot,side).x-centre);
                float desired=radius*Mathf.Abs(centre-mouse.x)/Mathf.Max(onScreen,1);
                int step=Mathf.Clamp(Mathf.RoundToInt((desired-1.15f)/.145f),0,15);
                if(down) { turning=knot; previousWidth=step;contourGesture=false; }
                int delta=knot-turning;
                var next=working;
                for(int j=0;j<=Mathf.Abs(delta);j++)
                {
                    int n=turning+(delta<0?-j:j);
                    next=next.Turn(n,delta==0?step:Mathf.RoundToInt(Mathf.Lerp(previousWidth,step,j/(float)Mathf.Abs(delta))));
                }
                ChangeLamp(next,true);
                turnTool.localPosition=new Vector3(-side*TurnedLight.Radius(step),knot*1.014f,.12f);
                turnTool.localRotation=Quaternion.Euler(0,side<0?0:180,-9);
                if(Time.unscaledTime-lastGlide>.072f) sound.Cue("lathe");
                lastGlide=Time.unscaledTime; turning=knot; previousWidth=step;
                e.Use();
            }
            if(Event.current.type!=EventType.Repaint || turning<0 && !area.Contains(mouse)) return;
            for(int i=0;i<BeaconDesign.Steps;i++)
                MapSymbol(ContourGrip(i,side),i==turning?Mint:Paper,i==turning?6:3.3f);
        }
        void PigmentRow(float x,float y,bool trim)
        {
            Write(x,y,104,41,trim?"Einlage":"Wachs",small);
            for(int i=0;i<BeaconDesign.Palettes;i++)
            {
                bool on=i==(trim?working.Trim:working.Ground);
                var r=new Rect(x+94+43*i,y+1,40,38);
                bool hit=PadPointer.Button(r);
                CastFace(r,on?Gold:Dark,8);
                var swatch=new Rect(r.x+3,r.y+3,r.width-6,r.height-6);
                CastFace(swatch,TurnedLight.Pigment[i],6);
                if(on) { MapSymbol(swatch.center,Paper,3.8f,true); }
                else if(r.Contains(PadPointer.Position))
                    CastFace(new Rect(r.x+7,r.y+30,26,2),Paper,1);
                if(hit) ChangeLamp(working.Dye(trim?working.Ground:i,trim?i:working.Trim,working.Pattern,working.Twist));
            }
        }

        void DrawStudio()
        {
            if(!turntable) return;
            if(panoramic)
            {
                float left=canvasW*.5f-323,bottom=canvasH-107;
                WaxInterface.Panel(new Rect(left,bottom,646,84),true);
                WaxLettering.Draw(WaxLabel.Tallicht,new Rect(left+19,bottom+7,111,30),false);
                Write(left+141,bottom+9,93,26,LightsInValley+" VON 6",caption);
                Write(left+20,bottom+31,233,42,LightPlaces[commission],planHeadline);
                if(Button(left+245,bottom+19,163,46,"Bearbeiten")) AtBench();
                if(Button(left+418,bottom+19,205,46,"Zurück ins Revier",true)) SetPage(Page.Game);
                return;
            }
            if(dialogue==null) dialogue=new GUIStyle(text){wordWrap=true,alignment=TextAnchor.UpperLeft};
            if(castingLight) {DrawLightPour();return;}
            if(HistoryKey(Event.current,out bool redo)) StepLamp(redo);
            float x=canvasW*.5f+2,y=canvasH*.5f-324;
            float centre=canvasW*.5f-240;
            const float px=720f/22.6f;
            DragContour(centre,canvasH*.5f+px*6.88f,px);
            WaxInterface.Well(new Rect(centre-214,y-22,428,43));
            Write(centre-197,y-21,401,41,"Ziehe die Kontur direkt an der Kerze.",quiet);
            WaxInterface.Panel(new Rect(centre-216,y+598,432,60));
            if(Button(centre-206,y+608,116,40,"Glätten")) RefineLamp(false);
            if(Button(centre-85,y+608,120,40,"Umdrehen")) RefineLamp(true);
            if(AvailableButton(!StillWax,centre+40,y+608,166,40,spindleStopped || StillWax?"Drehung starten":"Drehung stoppen"))
                spindleStopped=!spindleStopped;
            WaxInterface.Panel(new Rect(x,y,484,648),true);
            WaxLettering.Draw(WaxLabel.Kerzenstube,new Rect(x+24,y+12,321,49),false);
            Write(x+342,y+21,111,28,(commission+1)+"  /  6",rightValue);
            float l=x+25;
            if(Button(l,y+66,48,41,"‹")) LoadCommission(commission-1);
            Write(l+67,y+59,285,49,LightPlaces[commission],heading);
            if(Button(l+384,y+66,48,41,"›")) LoadCommission(commission+1);
            if(forgeCopy==null) forgeCopy=new GUIStyle(quiet){fontSize=16,fontStyle=FontStyle.Normal,wordWrap=true,alignment=TextAnchor.UpperLeft};
            Write(l+1,y+115,430,68,LightRequests[commission],forgeCopy);
            WaxInterface.Rule(new Rect(l,y+184,433,2));
            if(Button(l,y+195,155,35,shapePage==0?"Formen  1/2   ›":"‹   Formen  2/2")) shapePage=1-shapePage;
            if(AvailableButton(studioHistory.CanUndo,l+163,y+195,131,35,"Rückgängig")) StepLamp(false);
            if(AvailableButton(studioHistory.CanRedo,l+301,y+195,132,35,"Wiederholen")) StepLamp(true);
            for(int i=0;i<4;i++)
            {
                int patternIndex=i+shapePage*4;
                if(Button(l+i*109,y+237,104,40,Profiles[patternIndex]))
                    ChangeLamp(Blank(commission,patternIndex).Dye(working.Ground,working.Trim,working.Pattern,working.Twist));
            }
            PigmentRow(l,y+287,false);
            PigmentRow(l,y+331,true);
            Write(l+1,y+376,216,28,"MUSTER",caption);
            if(Button(l+247,y+373,186,31,"Farben tauschen"))
                ChangeLamp(working.Dye(working.Trim,working.Ground,working.Pattern,working.Twist));
            for(int i=0;i<Patterns.Length;i++)
                if(Button(l+87*i,y+406,84,38,Patterns[i],working.Pattern==i))
                    ChangeLamp(working.Dye(working.Ground,working.Trim,i,working.Twist));
            for(int i=0;i<Twists.Length;i++)
                if(Button(l+109*i,y+453,104,38,Twists[i],working.Twist==i))
                    ChangeLamp(working.Dye(working.Ground,working.Trim,working.Pattern,i));
            WaxInterface.Rule(new Rect(l,y+505,433,2));
            bool stale=economy.Lantern(commission).Bits!=priorCast;
            bool can=economy.MayCast(commission),same=priorCast==working.Bits;
            bool waiting=LightPending;
            string detail=stale?"Jemand hat das Tallicht neu gegossen.":castNotice??(!can?
                commission==0?"Vorschau · Liefere zuerst 12 WU zum Ofen.":"Vorschau · Frei mit Forschungsstufe "+commission:
                same?"Das Tallicht steht im Revier.":"Der Guss ist kostenlos und für alle sichtbar.");
            Write(l,y+511,432,51,detail,hudDetail);
            if(Button(l,y+572,147,48,"Zurück")) { BackFromStudio(); return; }
            if(waiting) Write(l+182,y+570,250,51,"Form wird geprüft …",quiet);
            else if(stale)
            {
                if(Button(l+157,y+572,275,48,"Neuen Guss ansehen",true)) LoadCommission(commission);
            }
            else if(!can)
            {
                if(Button(l+157,y+572,275,48,"Nächstes Tallicht")) LoadCommission(commission+1);
            }
            else if(Button(l+157,y+572,275,48,same?"Im Tal ansehen":"Tallicht gießen",true))
            {
                if(same) Panorama(false);
                else BeginLightPour();
            }
        }
    }
}
