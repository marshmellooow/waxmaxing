using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        int forgeMouse=-1;
        GUIStyle forgeCopy;

        void DrawForgeHint()
        {
            if(!ForgeAvailable || page!=Page.Game) return;
            bool near=Near(rig.transform.position,Workshop.Furnace);
            if(finalSurvey!=null && finalSurvey.Ready && !near && !forgeHolding) return;
            bool first=economy.Get(net.LocalPlayerId).Blade.IsEmpty && !forgeHolding;
            bool target=ForgeTarget(out _);
            if(!near && !forgeHolding && (!target || (!first && selected>1) ||
                GoldEnabled && (!firstCut || Time.unscaledTime-lastContactAt<.8f))) return;
            string title=near?"Klingengießerei öffnen":forgeHolding?"Abdruck zum Ofen tragen":target?"Kühlrahmen in Wachs drücken":"Für den Guss auf Wachs zielen";
            bool actionable=near || !forgeHolding && target;
            var r=new Rect(canvasW-323,canvasH-62,303,42);
            HudPlate(r);
            if(actionable)
            {
                var key=ActionHint("Forge");float width=Mathf.Clamp(keycap.CalcSize(new GUIContent(key)).x+15,35,91);
                WaxInterface.Well(new Rect(r.x+7,r.y+6,width,29));Write(r.x+7,r.y+6,width,27,key,keycap);
                Write(r.x+width+15,r.y+4,r.width-width-23,33,title,small);
            }
            else
            {
                WaxInterface.Seal(new Rect(r.x+9,r.y+7,28,28),forgeHolding?"fire":"tool");
                Write(r.x+44,r.y+4,r.width-50,33,title,small);
            }
        }
        static readonly string[] FormNames={"Gabel","Spitze","Krone","Herz","Welle","Rahmen"};
        bool ShelfVisible=>!recentBlades[0].IsEmpty;
        Rect ForgePanel
        {
            get
            {
                float h=!tryingBlade && ForgeEditing?534+(ShelfVisible?84:0)+(forgeAtKiln && !economy.Get(net.LocalPlayerId).Blade.IsEmpty?44:0):413;
                return new Rect(21,(canvasH-h)*.5f,316,h);
            }
        }

        void DrawForge()
        {
            if(!ForgeAvailable || !ForgeBed) return;
            if(forgeCopy==null) forgeCopy=new GUIStyle(quiet){fontSize=16,fontStyle=FontStyle.Normal,wordWrap=true,alignment=TextAnchor.UpperLeft};
            var panel=ForgePanel;
            if(tryingBlade) {DrawSample(panel);return;}
            if(ForgeEditing)
            {
                if(HistoryKey(Event.current,out bool redo)) StepMould(redo);
                ForgeCarveInput(panel,PadPointer.Current);
            }
            else if(HandCasting) IngotInput(panel,PadPointer.Current);
            WaxInterface.Panel(panel,true);
            float x=panel.x+18,w=panel.width-36,y=panel.y;
            WaxLettering.Draw(ForgeEditing?WaxLabel.Kuehlrahmen:WaxLabel.Klingenguss,new Rect(x,y+15,w,57));
            WaxInterface.Rule(new Rect(x+1,y+80,w-2,2));
            if(ForgeEditing) DrawMouldControls(x,y,w);
            else ForgeKilnControls(x,y,w);
        }

        // The small casts show the actual silhouette with the same orientation as
        // the work surface. A dark gap in a thumbnail is a gap in the cutting edge.
        void BladeStamp(Rect box,BladeProfile profile,string title)
        {
            bool used=!profile.IsEmpty,chosen=used && forgeShape.Bits==profile.Bits;
            bool hover=used && box.Contains(PadPointer.Position);
            if(used && PadPointer.Button(box)) {FinishStroke();EditMould(profile);chosen=true;}
            WaxInterface.Well(box);
            if(hover || chosen)
                CastFace(new Rect(box.x+3,box.y+3,box.width-6,box.height-6),chosen?new Color(.31f,.68f,.57f,.23f):new Color(1,.7f,.28f,.14f),6);
            if(!used)
            {
                Write(box.x,box.y,box.width,box.height,"–",keycap);return;
            }
            float step=title==null?7:7.5f;
            float left=box.center.x-3.5f*step,top=box.y+(title==null?7:8);
            for(int j=0;j<BladeProfile.Rows;j++) for(int i=0;i<BladeProfile.Columns;i++)
            {
                if(!profile.Has(i,j)) continue;
                float px=left+i*step,py=top+(BladeProfile.Rows-1-j)*step;
                CastFace(new Rect(px,py,step-.25f,step-.25f),chosen?Mint:hover?Paper:Gold,1.55f);
            }
            if(title!=null) Write(box.x,box.y+39,box.width,20,title,keycap);
            if(chosen) CastFace(new Rect(box.center.x-11,box.yMax-4,22,2),Mint,1);
        }

        bool AvailableButton(bool enabled,float x,float y,float width,float height,string label,bool primary=false)
        {
            bool was=GUI.enabled;GUI.enabled=was && enabled;
            bool pressed=Button(x,y,width,height,label,primary);
            GUI.enabled=was;
            return pressed;
        }
        void DrawMouldControls(float x,float y,float w)
        {
            float half=(w-6)*.5f,third=(w-10)/3;
            Write(x+3,y+90,w-6,24,gamepad.Active?"A halten und ritzen":"Mit links eine Form ritzen",hudTitle);
            Write(x+3,y+115,w-6,21,gamepad.Active?"Mit X füllst du Kerben wieder auf.":"Rechtsklick füllt Kerben wieder auf.",small);
            if(AvailableButton(forgeHistory.CanUndo,x,y+145,half,35,"Rückgängig")) StepMould(false);
            if(AvailableButton(forgeHistory.CanRedo,x+half+6,y+145,half,35,"Wiederholen")) StepMould(true);
            if(Button(x,y+185,half,36,forgeMirror?"Spiegel an":"Spiegel aus",forgeMirror))
            {FinishStroke();forgeMirror=!forgeMirror;}
            if(AvailableButton(!forgeShape.IsEmpty,x+half+6,y+185,half,36,"Leeren"))
            {FinishStroke();EditMould(default);}
            Write(x+3,y+233,w-6,19,"VORLAGEN",caption);
            for(int i=0;i<FormNames.Length;i++)
                BladeStamp(new Rect(x+i%3*(third+5),y+257+i/3*66,third,62),WorkshopPatterns.Samples[i],FormNames[i]);
            if(ShelfVisible)
            {
                Write(x+3,y+393,w-6,21,"ZULETZT GEGOSSEN",caption);
                for(int i=0;i<recentBlades.Length;i++)
                    BladeStamp(new Rect(x+i*(third+5),y+419,third,45),recentBlades[i],null);
                y+=84;
            }
            ForgeMeasures(x+3,y+404,w-6);
            if(AvailableButton(!forgeShape.IsEmpty,x,y+436,w,44,forgeAtKiln?"Zum Gießen":"Form abnehmen",true))
            {
                if(forgeAtKiln) ChargeMould();else TakeForgeImprint();
                return;
            }
            if(forgeAtKiln && !economy.Get(net.LocalPlayerId).Blade.IsEmpty)
            {
                if(Button(x,y+485,w,38,"Werksklinge einsetzen")) {PourForgeBlade(default);return;}
                y+=44;
            }
            if(MenuButton(x,y+485,w,35,"Zurück","back")) SetPage(Page.Game);
        }

        void ForgeMeasures(float x,float y,float width)
        {
            WaxInterface.Rule(new Rect(x,y-7,width,2));
            string count=crucible.Pockets==1?"1 Mulde":crucible.Pockets+" Mulden";
            Write(x,y,width-120,23,forgeShape.IsEmpty?"Unbearbeitete Form":count+"  ·  "+forgeShape.CellCount+" / 28",caption);
            if(AvailableButton(!forgeShape.IsEmpty,x+width-115,y-3,115,31,"Probeschnitt")) TryBlade();
        }
        void ForgeKilnControls(float x,float y,float w)
        {
            bool factory=forgeShape.IsEmpty;
            float age=forgeSampleTime??(Time.unscaledTime-forgeCastTime);
            bool complete=forgeAcknowledged && (StillWax || factory || age>=1.8f);
            string source=forgeRejected?"NICHT GESPEICHERT":forgeWaiting?"GUSS WIRD GESICHERT":
                forgeAcknowledged?factory?"WERKSKLINGE":complete?"KLINGE EINGESETZT":"DIE SCHNEIDE KÜHLT AB":
                forgeAssisted?"AUTOMATISCHER GUSS":forgeHolding?"DEIN ABDRUCK":
                economy.LastCasting.Bits==forgeShape.Bits?"WERKSTATTABDRUCK":"DEIN ENTWURF";
            Write(x+2,y+97,w-4,24,source,caption);
            string hint=forgeRejected?"Der Ofen hat den Guss nicht bestätigt. Dein Entwurf ist noch da.":
                forgeWaiting?"Die Werkstatt prüft deine Form.":
                forgeAcknowledged?complete?factory?"Die Werksklinge sitzt wieder im Griff.":"Die Klinge sitzt im Griff. Probiere deine Schnittspur im Wachs.":
                "Die Auswerfer lösen die Klinge aus der Form.":
                forgeAssisted?"Der Tiegel fährt alle offenen Mulden ab. Du kannst jederzeit übernehmen.":
                crucible.FilledPockets>0?"Wechsle zur nächsten offenen Mulde und halte weiter gedrückt.":
                (gamepad.Active?"Halte A":"Halte die linke Maustaste")+" über einer Kerbe. "+(crucible.Pockets>1?"Fülle jede Mulde einzeln.":"Loslassen pausiert den Guss.");
            Write(x+2,y+128,w-4,68,hint,forgeCopy);
            bool showCooling=forgeAcknowledged && !complete;
            if(!factory)
            {
                Write(x+2,y+204,w-4,22,showCooling?"ABKÜHLEN":complete?"DEINE FORM":
                    crucible.Pockets==1?"FÜLLSTAND":"MULDEN   "+crucible.FilledPockets+" / "+crucible.Pockets,caption);
                float progress=showCooling?Mathf.InverseLerp(.99f,1.8f,age):complete?1:crucible.Fraction;
                Write(x,y+203,w-2,22,Mathf.FloorToInt(progress*100)+" %",rightValue);
                Meter(new Rect(x,y+229,w,16),progress);
            }
            if(forgeWaiting || showCooling) return;
            if(complete)
            {
                if(MenuButton(x,y+258,w,47,"Zurück zum Abbau","tool",true)) {SetPage(Page.Game);return;}
                if(!factory && Button(x,y+311,w,39,"Probeschnitt")) {TryBlade();return;}
                if(Button(x,y+357,w,38,"Neue Form")) ShapeAtKiln(true);
                return;
            }
            if(forgeRejected)
            {
                if(Button(x,y+258,w,45,"Noch einmal versuchen",true)) {PourForgeBlade(new BladeProfile(forgeOrder));return;}
            }
            else if(MenuButton(x,y+258,w,45,forgeAssisted?"Pausieren":crucible.Fraction>0?"Fertig gießen":"Automatisch füllen","fire",!forgeAssisted))
            {forgePourHeld=false;forgeAssisted=!forgeAssisted;}
            if(Button(x,y+311,w,39,crucible.Fraction>0?"Guss verwerfen und ändern":"Form bearbeiten"))
            {ShapeAtKiln();return;}
            if(MenuButton(x,y+357,w,38,"Zurück","back")) SetPage(Page.Game);
        }

        void ForgeCarveInput(Rect panel,Event evt)
        {
            if(evt.type==EventType.MouseUp || evt.type==EventType.MouseLeaveWindow) FinishStroke();
            if(evt.type==EventType.Layout || evt.type==EventType.Used || evt.type==EventType.Ignore) return;
            var frame=ForgeBed;
            if(!BedPosition(panel,evt.mousePosition,ForgeFrame.Face,out var local))
            {
                forgeStroke=-1;
                frame.Guide(-20,0,false,false,true);frame.RestStylus();return;
            }
            int x=Mathf.FloorToInt((local.x/ForgeFrame.Width+.5f)*BladeProfile.Columns);
            int row=Mathf.FloorToInt((local.z/ForgeFrame.Length+.5f)*BladeProfile.Rows);
            if(evt.type==EventType.MouseDown && (evt.button==0 || evt.button==1))
            {FinishStroke();forgeMouse=evt.button;}
            frame.Point(local,forgeMouse==0);
            frame.Guide(x,row,forgeMirror,forgeMouse==1,true);
            if((evt.type!=EventType.MouseDown && evt.type!=EventType.MouseDrag) || forgeMouse<0) return;
            // Even a long drag rebuilds each mesh at most once per input event.
            SetForgeCell(x,row,forgeMouse==0,forgeStroke);
            forgeStroke=row*BladeProfile.Columns+x;evt.Use();
        }
    }
}
