using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Color32 Cocoa=new Color32(42,27,34,220),ClearBrown=new Color32(53,34,39,204),
            KeyFace=new Color32(16,18,24,148),FineGold=new Color32(249,183,101,110);
        GUIStyle shortGoal,briefDetail,briefCentre,briefRight,briefKey;
        readonly GUIContent sizeProbe=new GUIContent();
        float padPickedAt=-20;
        bool ShowingNotice=>!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil;
        bool ShowingUnlock=>skillUnlock!=UpgradeId.None && UnlockAge<2.25f;
        void CompactStyles()
        {
            SignStyles();
            if(shortGoal!=null) return;
            shortGoal=Label(text.font,18,Silk,true);
            briefDetail=Label(text.font,14,new Color32(249,218,170,255));
            briefCentre=Label(text.font,14,Silk,true,TextAnchor.MiddleCenter);
            briefRight=Label(text.font,14,Silk,true,TextAnchor.MiddleRight);
            briefKey=Label(text.font,14,Brass,true,TextAnchor.MiddleCenter);
        }

        void HudPlate(Rect r,bool rim=false)
        {
            ReserveSongSpace(r);
            CastFace(new Rect(r.x,r.y+2,r.width,r.height),new Color32(30,18,28,65),16);
            CastFace(r,rim?FineGold:new Color32(244,213,167,48),16);
            CastFace(Inset(r,1),Cocoa,15);
        }
        static void TrackLine(Rect r,float ratio,Color color)
        {
            CastFace(r,KeyFace,r.height*.5f);
            if(ratio<=0) return;
            float w=Mathf.Clamp((r.width-2)*ratio,1,r.width-2);
            CastFace(new Rect(r.x+1,r.y+1,w,r.height-2),color,r.height*.5f);
        }
        float LineSize(string label,GUIStyle font)
        {
            sizeProbe.text=label;
            return Mathf.Ceil(font.CalcSize(sizeProbe).x);
        }
        float KeyWidth(string code)=>Mathf.Max(29,LineSize(code,briefKey)+15);
        float HintCap(float x,float y,string value)
        {
            float width=KeyWidth(value);
            CastFace(new Rect(x,y,width,25),KeyFace,7);
            Write(x,y,width,25,value,briefKey);
            return x+width+7;
        }

        void GoalBadge(PlayerAccount account,string goal,string detail,bool guiding,bool tutorial,string mark)
        {
            if(ShowingNotice || ShowingUnlock) return;
            if(GoldEnabled && !Racing && !RaceRecap && !FollowingRoute && !guiding && !economy.Completed &&
                finalSurvey!=null && finalSurvey.Ready && buildGoal==null) return;
            bool full=account.Inventory>=account.Capacity || FirstLoadDue(account);
            bool looking=FollowingRoute && markedLocker==null && surveyLayer<0;
            bool machine=economy.MotorPool && (economy.Plan.Active || economy.Motor(2).Job==MotorJob.Salvage);
            Sign icon=guiding?
                mark=="pack"?Sign.Bag:mark=="fire"?Sign.Fire:mark=="gear"?Sign.Settings:mark=="pad"?Sign.Pad:
                mark=="mark"?Sign.Map:mark=="coin"?Sign.Coins:Sign.Tools:
                Racing?Sign.Clock:looking?destinationSign:markedLocker!=null?Sign.Chest:
                surveyLayer>=0?Sign.Layers:full?Sign.Fire:buildGoal!=null?Sign.Skills:machine?Sign.Motor:Sign.Flag;
            if(looking)
            {
                goal=DestinationName();
                detail=DistanceInk(Vector3.Distance(rig.transform.position,waypoint.Value))+"   ·   "+ActionHint("Chart")+"   Karte";
                if(tracingSignal) detail=economy.FinaleUnlocked?TargetBearing(SignalTarget()):
                    SignalInstruction()+"   ·   "+DistanceInk(Vector3.Distance(rig.transform.position,waypoint.Value));
                if(padMarker>=0) { icon=Sign.Pad;detail=PressInfo(padMarker,false); }
            }
            if(Racing && sprint.Active && !full && sprint.Combo==0) detail="";
            if(developerTest && !guiding && !looking && !Racing && string.IsNullOrEmpty(detail))
                detail="F8   Testschicht";
            float maxWidth=Mathf.Min(canvasW-378,552);
            float width=Mathf.Clamp(Mathf.Max(LineSize(goal,shortGoal),LineSize(detail,briefDetail))+82,204,maxWidth);
            float inside=width-72;
            float height=LineSize(goal,shortGoal)>inside?44:26;
            float extra=string.IsNullOrEmpty(detail)?0:LineSize(detail,briefDetail)>inside?37:21;
            float h=Mathf.Max(52,19+height+extra);
            if(tutorial) h+=8;
            var card=new Rect(20,19,width,h);
            if(tutorial && !StillWax) card.y-=7*(1-Mathf.SmoothStep(0,1,(Time.unscaledTime-tutorialChangedAt)/.32f));
            HudPlate(card);
            if(tutorial)
            {
                int step=TutorialNumber;
                float bar=(width-40)/6;
                for(int n=0;n<6;n++)
                    CastFace(new Rect(card.x+22+n*bar,card.yMax-10,bar-4,3),n<step-1?SeaGlass:n==step-1?Gold:KeyFace,1.5f);
                card.height-=8;
            }
            var color=looking?SeaGlass:Brass;
            var centre=new Vector2(49,card.center.y);
            CastFace(Square(centre,35),KeyFace,18);
            if(looking && pocketTarget>=0) DrawFindSeal(Square(centre,36),Economy.WaxAt(pocketTarget,pocketTurn));
            else Glyph(Square(centre,22),icon,color);
            shortGoal.wordWrap=height>26;
            briefDetail.wordWrap=extra>21;
            Write(76,card.center.y-(height+extra)*.5f,inside,height,goal,shortGoal);
            if(extra>0) Write(76,card.center.y+(height-extra)*.5f,inside,extra,detail,briefDetail);
            shortGoal.wordWrap=briefDetail.wordWrap=false;
        }

        const float SatchelLeft=20, SatchelWidth=338;
        float SatchelTop=>canvasH-108;
        Rect SatchelGauge=>new Rect(SatchelLeft+14,SatchelTop+64,SatchelWidth-28,13);

        void DrawSatchel(PlayerAccount account)
        {
            float y=SatchelTop;
            const float x=SatchelLeft,w=SatchelWidth;
            bool belt=GoldEnabled && !trial;
            HudPlate(new Rect(x,y-(belt?38:0),w,belt?126:88),true);
            if(belt)
            {
                DrawToolBelt(x,y-38,account);
                DrawToolIcon(new Vector2(x+26,y+24),selected,33,Color.white);
            }
            else Glyph(x+14,y+13,23,selected==3 || selected==5?Sign.Fire:Sign.Tools,Gold);
            Write(x+47,y+9,171,31,ToolNames[selected],signLabel);
            DrawPurse(y,account.Money);
            Glyph(x+14,y+43,21,Sign.Bag,Silk);
            Write(x+46,y+37,189,28,Wu(account.Inventory)+" / "+Wu(account.Capacity)+" WU",signValue);
            float cargo=account.Inventory/(float)Math.Max(1,account.Capacity);
            if(!cargoKnown || StillWax) {cargoKnown=true; displayedCargo=cargo;}
            else if(Event.current.type==EventType.Repaint)
                displayedCargo=Mathf.MoveTowards(displayedCargo,cargo,Time.unscaledDeltaTime*1.6f);
            Meter(SatchelGauge,displayedCargo);
            if(!GoldEnabled) return;
            float now=Time.unscaledTime;
            if(showReceipts && gainBlooms>0 && now-gainAt<1.12f)
            {
                Glyph(x+w-82,y+43,19,Sign.Bloom,Gold);
                Write(x+w-59,y+39,41,28,"+"+gainBlooms,signHot);
            }
            else if(account.GoldenCuts>0 || economy.GoldThreads>0 && showOrderMeter && !GuidedTutorialActive)
            {
                bool full=account.GoldenCuts>0;
                Glyph(x+w-88,y+43,18,full?Sign.Sun:Sign.Star,full?Mint:Gold);
                Write(x+w-64,y+39,46,28,full?"× "+account.GoldenCuts:economy.GoldThreads+" / 3",signHot);
            }
        }

        void Hotkeys(float right,float y)
        {
            if(!showShortcuts || context.Length!=0) return;
            // Fixed on-screen grouping keeps keyboard remaps and pad chords legible.
            bool motors=economy.FleetAvailable;
            var chart=ActionHint("Chart"); var book=ActionHint("Orders");
            var skills=ActionHint("Skills");var garage=motors?ActionHint("Garage"):"";
            float ItemWidth(string key)=>Mathf.Max(57,LineSize(key,briefKey)+43);
            float width=ItemWidth(chart)+ItemWidth(book)+ItemWidth(skills)+(motors?ItemWidth(garage):0)+14;
            if(width>336 && motors) {width-=ItemWidth(garage);motors=false;}
            if(width>336) {width-=ItemWidth(skills);skills=null;}
            float x=right-width;
            bool first=true;
            HudPlate(new Rect(x,y,width,42));
            x+=11;
            void Item(Sign icon,string key)
            {
                if(!first) Fill(new Rect(x-7,y+11,1,20),new Color32(249,183,101,70));
                first=false;
                Glyph(x,y+11,20,icon,Silk);
                float unit=ItemWidth(key);
                Write(x+21,y+5,unit-31,32,key,briefKey);
                x+=unit;
            }
            Item(Sign.Map,chart);Item(Sign.Book,book);
            if(skills!=null) Item(Sign.Skills,skills);
            if(motors) Item(Sign.Motor,garage);
        }

        void WorkStatus(PlayerAccount a)
        {
            float right=canvasW-20,y=RightHudTop;
            if(Racing || RaceRecap) { DrawRaceTracker();return; }
            if(finalSurvey!=null && finalSurvey.Revealed && !economy.Completed) {FinalePanel();return;}
            if(GuidedTutorialActive) return;
            float age=Time.unscaledTime-goldAt;
            if(age<3.75f)
            {
                float w=Mathf.Clamp(LineSize(orderNotice,signValue)+73,236,344);
                HudPlate(new Rect(right-w,y,w,58),true);
                WaxInterface.Impression(new Rect(right-w+11,y+11,36,36),"flag",StillWax?1:Mathf.Clamp01(age/.62f));
                Write(right-w+56,y+5,w-63,24,economy.Stamps+" Stempel",signFoot);
                Write(right-w+56,y+25,w-64,28,orderNotice,signValue);
                return;
            }
            if(economy.BoostRemainingMs>0)
            {
                int remaining=economy.BoostRemainingMs;
                if(remaining>lastBoostMs) boostScale=Math.Max(20000,remaining);
                HudPlate(new Rect(right-242,y,242,55));
                Glyph(right-225,y+13,21,Sign.Fire,Gold);
                Write(right-195,y+7,146,29,economy.Queued==0?"Ofen leer":"Schmelzboost",signLabel);
                Write(right-73,y+7,57,29,Mathf.CeilToInt(remaining/1000f)+" s",signRight);
                TrackLine(new Rect(right-225,y+37,207,7),remaining/(float)boostScale,Gold);
                return;
            }
            if(!showOrderMeter || trackedOrder<0 && (economy.Queued<=0 || Near(rig.transform.position,Workshop.Furnace)))
            { Hotkeys(right,y);return; }
            var line=(OrderLine)Mathf.Max(0,trackedOrder);
            if(trackedOrder>=0 && economy.Reward(line)>0)
            {
                const float w=319;
                HudPlate(new Rect(right-w,y,w,58));
                Glyph(right-w+14,y+13,22,trackedOrder==0?Sign.Fire:trackedOrder==1?Sign.Tools:Sign.Bloom,Gold);
                Write(right-w+46,y+9,154,29,OrderTitles[trackedOrder],signValue);
                Write(right-154,y+9,138,29,OrderProgress(line),briefRight);
                TrackLine(new Rect(right-w+15,y+40,w-30,7),(float)economy.Progress(line)/economy.Target(line),Mint);
                return;
            }
            if(economy.Queued>0)
            {
                HudPlate(new Rect(right-199,y,199,46));
                Glyph(right-186,y+11,23,Sign.Fire,Brass);
                Write(right-156,y+7,121,32,Wu(economy.Queued)+" WU",signValue);
                float fraction=economy.Queued/(float)economy.BufferCapacity;
                TrackLine(new Rect(right-73,y+19,58,8),fraction,Brass);
                return;
            }
            Hotkeys(right,y);
        }

        void RightEquipment(PlayerAccount a,bool nearKiln)
        {
            if(nearKiln)
            {
                FurnacePrompt(a);
                return;
            }
            if(HasFinds)
            {
                bool pocket=economy.Pocket(a.Id)!=PocketWax.Empty || economy.FindEffect(a.Id)!=PocketWax.Empty;
                if(pocket && (Time.unscaledTime-pocketShownAt<5 || !pirateTuning && Time.unscaledTime-padPickedAt>3))
                { DrawFindHud();return; }
                if(pirateTuning) { ReceiverBearing();return; }
            }
            if(GuidedTutorialActive || Racing || ShowingUnlock) return;
            if(economy.PadLimit>0 && (Time.unscaledTime-padPickedAt<3 || padMarker==padSlot ||
                economy.Pads[padSlot].Stored>=economy.PadCapacity || !economy.Pads[padSlot].Placed))
            {
                var pad=economy.Pads[padSlot];
                float x=canvasW-288,y=canvasH-91;
                HudPlate(new Rect(x,y,268,71));
                Glyph(x+14,y+14,21,Sign.Pad,Gold);
                Write(x+44,y+8,137,28,"Pad "+(padSlot+1),signLabel);
                if(economy.PadLimit>1) Write(x+147,y+10,100,25,ActionHint("NextPad")+"   Weiter",signHot);
                Write(x+16,y+33,236,25,PressInfo(padSlot,false),briefDetail);
                if(pad.Placed) TrackLine(new Rect(x+16,y+58,236,6),(float)pad.Stored/Math.Max(1,economy.PadCapacity),Mint);
                return;
            }
            if(Stage>=6 && context.Length==0) DrawForgeHint();
        }

        void ReceiverBearing()
        {
            var d=findSites[PirateSlot]-rig.transform.position;
            float distance=d.magnitude;
            float angle=Vector3.SignedAngle(rig.transform.forward,new Vector3(d.x,0,d.z),Vector3.up);
            float x=canvasW-271,y=canvasH-89;
            HudPlate(new Rect(x,y,251,69));
            string lead=distance<2.8f?"Direkt unter dir":Mathf.Abs(angle)<18?"Geradeaus":angle<0?"Links suchen":"Rechts suchen";
            Write(x+16,y+8,210,23,"108 MHz",signFoot);
            Write(x+16,y+31,161,26,lead,signLabel);
            var matrix=GUI.matrix; var pos=new Vector2(x+212,y+35);
            WaxInterface.RotateAbout(pos,angle);
            Glyph(Square(pos,27),Sign.Pointer,SeaGlass);
            GUI.matrix=matrix;
        }
        void DrawFindHud()
        {
            string id=net.LocalPlayerId;
            PocketWax active=economy.FindEffect(id),bag=economy.Pocket(id);
            bool stored=bag!=PocketWax.Empty,live=active!=PocketWax.Empty;
            if(!live && !stored) return;
            var shown=stored?bag:active;
            bool both=stored && live, fresh=Time.unscaledTime-pocketShownAt<5.4f;
            float keys=KeyWidth(ActionHint("PocketInfo"))+(!live?KeyWidth(ActionHint("Pocket")):48);
            float w=Mathf.Max(gamepad.Active?315:292,keys+226);
            float x=canvasW-20-w,h=both?101:fresh?92:72,y=canvasH-20-h;
            HudPlate(new Rect(x,y,w,h),fresh);
            DrawFindSeal(new Rect(x+12,y+11,48,48),shown);
            Write(x+69,y+7,176,26,PocketNames[(int)shown],signLabel);
            if(live)
            {
                int left=economy.FindRemaining(id);
                bool glide=active==PocketWax.Glide;
                string unit=glide?" s":left==1?" Ladung":" Ladungen";
                if(both)
                {
                    DrawFindSeal(new Rect(x+17,y+64,27,27),active);
                    Write(x+51,y+64,w-65,25,PocketNames[(int)active]+"   ·   "+left+unit,signMint);
                }
                else Write(x+w-125,y+9,110,24,glide?left+" s":left+" / 3",signHot);
                TrackLine(new Rect(x+17,y+h-11,w-34,6),left/(glide?30f:3),Mint);
            }
            if(fresh && !both)
            {
                string hint=shown==PocketWax.Glide?live?(gamepad.Active?"Stick zurück bremst":ActionHint("Back")+"   Bremsen"):"30 s auf Kufen":
                    shown==PocketWax.Split?live?"Zwei Rinnen nebeneinander":"3 Wachsplatten lösen":live?"Türkis zeigt den Fund":"3 Suchringe bis 24 m";
                Write(x+69,y+30,w-78,21,hint,briefDetail);
            }
            float row=y+(fresh && !both?53:33);
            if(!stored && looseWax!=PocketWax.Empty)
            { Write(x+69,row,w-84,25,"Aktiv",signMint);return; }
            float leftEdge=HintCap(x+68,row,ActionHint("PocketInfo"));
            Glyph(leftEdge,row+3,19,Sign.Film,Silk);
            Write(leftEdge+23,row,39,25,"Film",briefCentre);
            if(!live)
            {
                float e=HintCap(leftEdge+73,row,ActionHint("Pocket"));
                Write(e,row,Mathf.Max(67,x+w-e-11),25,"Nutzen",signValue);
            }
            else if(both) Write(leftEdge+70,row,w-(leftEdge-x)-84,25,"In der Dose",briefDetail);
            else if(!fresh) Write(leftEdge+71,row,w-(leftEdge-x)-80,25,"Aktiv",signMint);
        }

        void PocketPrompt(float sightY)
        {
            // Leave the physical crest in full view, even on a narrow field of view.
            float y=Mathf.Clamp(sightY+Mathf.Max(102,canvasH*.148f),154,canvasH-176);
            bool free=economy.Pocket(net.LocalPlayerId)==PocketWax.Empty;
            string use=ActionHint("Use"),film=ActionHint("PocketInfo");
            float take=LineSize(context,signValue);
            float w=56+take+(free?KeyWidth(use)+KeyWidth(film)+96:5);
            float x=(canvasW-w)*.5f;
            HudPlate(new Rect(x,y,w,42));
            DrawFindSeal(new Rect(x+6,y+3,36,36),looseWax);
            float after=free?HintCap(x+46,y+9,use):x+47;
            Write(after,y,take+4,42,context,signValue);
            if(!free) return;
            float next=HintCap(after+take+17,y+9,film);
            Glyph(next,y+11,20,Sign.Film,Brass);
            Write(next+24,y,40,42,"Film",signValue);
        }

        void DrawJetMeter(PlayerAccount account)
        {
            if(account.JetSeconds<=0 || rig.JetFuel>=account.JetSeconds-.01f && Time.unscaledTime-regainedAt>=1.17f) return;
            float y=SatchelTop-(GoldEnabled && !trial?74:35);
            bool recovered=Time.unscaledTime-regainedAt<1.17f;
            HudPlate(new Rect(20,y,recovered?224:167,32));
            Glyph(32,y+6,19,Sign.Rocket,SeaGlass);
            TrackLine(new Rect(60,y+12,110,8),rig.JetFuel/account.JetSeconds,Mint);
            if(recovered) Write(176,y+3,59,25,"+"+recoveredFuel.ToString("0.#",WorkshopCulture)+" s",briefRight);
        }
    }
}
