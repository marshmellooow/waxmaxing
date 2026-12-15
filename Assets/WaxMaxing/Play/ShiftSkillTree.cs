using System;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;
using U = WaxMaxing.Domain.UpgradeId;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // These arrays only position the plates on the printed plan. The catalog owns all rules and edges.
        static readonly U[][] SkillPlans = {
            new[]{U.Scraper,U.Edge1,U.Shovel, U.Flame,U.HotTool,U.Lighter, U.FinalHeat,U.WideFlame,U.TwinRoller},
            new[]{U.Scraper,U.Bag1,U.Bag2, U.Bag5,U.Bag4,U.Bag3, U.Bag6,U.HoneyRack,U.MailSpool},
            new[]{U.Scraper,U.Run1,U.Run2,U.Run3, U.Jump2,U.Jump1,U.None,U.Updraft, U.None,U.Jet1,U.Jet2,U.Jet3},
            new[]{U.FurnaceSpeed1,U.FurnaceSpeed2,U.FurnaceSpeed3,U.Pad1,
                U.FurnaceYield1,U.FurnaceYield2,U.FurnaceYield3,U.Pad2,
                U.FurnaceBuffer1,U.FurnaceBuffer2,U.FreightHook,U.Pad4},
            new[]{U.Scraper,U.Edge1,U.Edge2, U.None,U.GoldCore,U.Edge3, U.Reach1,U.Reach2,U.Reach3},
            new[]{U.PowerGrip,U.Flywheel,U.MasterDrive,U.CargoFrame,U.KilnLine,U.DeepMill}
        };
        static readonly string[] PlanNames={"Werkzeuge","Tragen","Bewegung","Werkstatt","Feinschliff","Meister"};
        const int ExpertBranch=5;
        static int BranchStep => Stage>=6?105:126;
        // Each sheet has three rows. Entries follow the painted cells from the upper left.
        static readonly U[][] PrintSheets={
            new[]{U.Scraper,U.Shovel,U.HotTool,U.Lighter, U.Flame,U.Bag1,U.Run1,U.Jet1,
                U.Pad1,U.FurnaceSpeed1,U.FurnaceBuffer1,U.FurnaceYield1},
            new[]{U.None,U.WideFlame,U.FinalHeat,U.Bag2, U.Bag3,U.Bag4,U.Bag5,U.Bag6,
                U.Run2,U.Run3,U.Jump1,U.Jump2},
            new[]{U.Jet2,U.Jet3,U.FurnaceSpeed2, U.FurnaceSpeed3,U.FurnaceBuffer2,U.Pad2,
                U.Pad4,U.FurnaceYield2,U.FurnaceYield3},
            new[]{U.Edge1,U.Reach1,U.Edge2,U.Reach2,U.Edge3,U.Reach3},
            new[]{U.HoneyRack,U.Updraft,U.MailSpool,U.FreightHook,U.GoldCore,U.TwinRoller},
            new[]{U.PowerGrip,U.Flywheel,U.MasterDrive,U.CargoFrame,U.KilnLine,U.DeepMill}
        };
        static readonly Color DraftInk=new Color32(71,46,35,255);
        static readonly Color ColdPipe=new Color32(143,115,86,255);
        static readonly Color BronzeRim=new Color32(160,109,68,255);
        static readonly Color HotWax=new Color32(255,191,70,255);
        static readonly Color HotCore=new Color32(255,241,167,255);
        const float UnlockDuration=1.2f;
        Texture2D[] skillPrints;
        Texture2D planPaper;
        GUIStyle planLabel, planText, planHeadline, planState, planEffect, planNumber, planLink;
        GUIStyle expertTitle,expertRate,expertCost;
        int skillBranch;
        U skillSelected=U.Scraper, skillUnlock;
        float skillUnlockAt, sampleUnlock=-1;
        Page skillReturn;
        Economy skillPreview;
        Economy SkillLedger => skillPreview ?? economy;

        void OpenSkillTree(Page returnTo)
        {
            if(Stage<3 || playing && economy==null) return;
            if(GuidedTutorialActive && tutorialStep==TutorialStep.Buy) ShowPlan(U.Scraper);
            else if(returnTo==Page.Game && buildGoal!=null && NextPurchase() is Offer step)
                ShowPlan(step.Id);
            if(!playing)
            {
                string id=net.LocalPlayerId;
                var preview=new Economy(id,Stage);
                if(File.Exists(savePath) || File.Exists(savePath+".bak"))
                {
                    try
                    {
                        var saved=GameSave.Load(savePath);
                        if(saved.Game.HostId!=id) throw new InvalidDataException("Der Spielstand gehört einem anderen Profil.");
                        preview=saved.Game;
                        preview.AdvanceBuild(Stage);
                    }
                    catch(Exception ex) when(ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
                    { Say("Fortschritt konnte nicht angezeigt werden. "+ex.Message); }
                }
                skillPreview=preview;
                skillUnlock=U.None;
            }
            skillReturn=returnTo;
            SetPage(Page.SkillTree);
        }

        void CloseSkillTree() { SetPage(skillReturn); }

        void StampSkillUnlock(U id)
        {
            if(ShopCatalog.Find(id)==null) return;
            skillUnlock=id;
            skillUnlockAt=Time.unscaledTime;
        }

        float UnlockAge => sampleUnlock>=0 ? sampleUnlock : Time.unscaledTime-skillUnlockAt;

        float CastingPhase(U id)
        {
            return id==skillUnlock && !StillWax ? Mathf.Clamp01(UnlockAge/UnlockDuration) : 1;
        }

        static string MakerMark(Offer offer) => offer.Shared?"gear":OfferIcon(offer.Id);

        void SkillStyles()
        {
            if(planLabel!=null) return;
            skillPrints=new[]{Resources.Load<Texture2D>("WaxPrint/SkillPrints"),
                Resources.Load<Texture2D>("WaxPrint/SkillFittings"),Resources.Load<Texture2D>("WaxPrint/SkillMachinery"),
                Resources.Load<Texture2D>("WaxPrint/SkillBench"),Resources.Load<Texture2D>("WaxPrint/SkillMaster"),
                Resources.Load<Texture2D>("WaxPrint/SkillExpert")};
            planPaper=Resources.Load<Texture2D>("WaxInterface/SkillPlan");
            planLabel=Label(text.font,13,DraftInk,true,TextAnchor.UpperCenter);
            planLabel.wordWrap=true;
            expertTitle=Label(text.font,17,DraftInk,true);
            expertRate=Label(text.font,15,DraftInk,true,TextAnchor.MiddleRight);
            expertCost=Label(text.font,14,DraftInk,false,TextAnchor.MiddleCenter);
            planText=Label(text.font,14,Muted);
            planState=Label(text.font,14,Gold,true);
            planEffect=Label(text.font,17,Paper);
            planEffect.wordWrap=true;
            planEffect.alignment=TextAnchor.UpperLeft;
            planNumber=Label(text.font,12,Dark,true,TextAnchor.MiddleCenter);
            planLink=Label(text.font,15,Gold,true,TextAnchor.MiddleRight);
        }

        static bool FindPrint(U id,out int sheet,out Rect uv)
        {
            for(sheet=0;sheet<PrintSheets.Length;sheet++)
            {
                var entries=PrintSheets[sheet];
                int cell=Array.IndexOf(entries,id);
                if(cell<0) continue;
                if(id>=U.PowerGrip && id<=U.DeepMill)
                {
                    int row=cell/2;
                    float top=row==0?0:row==1?492:974;
                    float bottom=row==0?492:row==1?974:1490;
                    uv=new Rect(cell%2*.5f+.002f,1-bottom/1536,.496f,(bottom-top)/1536);
                    return true;
                }
                if(id>=U.HoneyRack)
                {
                    int row=cell/2;
                    float top=row==0?0:row==1?507:982;
                    float bottom=row==0?502:row==1?980:1497;
                    float middle=row==2?500:512;
                    uv=new Rect(cell%2==0?0:middle/1024,1-bottom/1536,
                        (cell%2==0?middle:1024-middle)/1024,(bottom-top)/1536);
                    return true;
                }
                int columns=entries.Length/3;
                float w=1f/columns,h=1f/3;
                uv=new Rect(cell%columns*w+.001f,(2-cell/columns)*h+.001f,w-.002f,h-.002f);
                return true;
            }
            uv=default;
            return false;
        }

        static Rect Square(Vector2 center,float side)
        { return new Rect(center.x-side*.5f,center.y-side*.5f,side,side); }

        static void CastFace(Rect rect,Color color,float radius)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        void Print(Rect r,U id,Color tint)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!FindPrint(id,out int sheet,out var uv) || !skillPrints[sheet])
            { WaxInterface.Seal(r,OfferIcon(id)); return; }
            var previous=GUI.color;
            GUI.color=previous*tint;
            GUI.DrawTextureWithTexCoords(r,skillPrints[sheet],uv);
            GUI.color=previous;
        }

        Vector2 PlanPoint(Rect map,int index)
        {
            if(skillBranch==ExpertBranch)
                return new Vector2(map.x+93+(map.width-186)*(index%3)/2,map.y+87+166*(index/3));
            int cols=SkillPlans[skillBranch].Length/3;
            return new Vector2(map.x+73+(map.width-146)*(index%cols)/(cols-1),
                map.y+66+(map.height-153)*(index/cols)/2);
        }

        static void Pipe(Vector2 a,Vector2 b,float width,Color c)
        {
            if(Mathf.Abs(a.x-b.x)>.01f && Mathf.Abs(a.y-b.y)>.01f)
            {
                var previous=GUI.matrix;
                WaxInterface.RotateAbout(a,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                CastFace(new Rect(a.x,a.y-width/2,(b-a).magnitude,width),c,width/2);
                GUI.matrix=previous;
                return;
            }
            if(Mathf.Abs(a.y-b.y)<.01f)
                CastFace(new Rect(Mathf.Min(a.x,b.x),a.y-width/2,Mathf.Abs(a.x-b.x),width),c,width/2);
            else
                CastFace(new Rect(a.x-width/2,Mathf.Min(a.y,b.y),width,Mathf.Abs(a.y-b.y)),c,width/2);
        }

        void DrawLeads(Rect map)
        {
            var layout=SkillPlans[skillBranch];
            foreach(var id in layout)
            {
                var offer=ShopCatalog.Find(id);
                if(offer==null || offer.MinimumStage>Stage || offer.Prerequisite==U.None) continue;
                int parent=Array.IndexOf(layout,offer.Prerequisite);
                if(parent<0) continue;
                var a=PlanPoint(map,parent);
                var b=PlanPoint(map,Array.IndexOf(layout,id));
                var dir=(b-a).normalized;
                a+=dir*30; b-=dir*30;
                bool learned=SkillLedger.Has(net.LocalPlayerId,id);
                float phase=CastingPhase(id);
                bool flowing=phase<.30f;
                Pipe(a,b,7,DraftInk);
                Pipe(a,b,4,learned&&!flowing?HotWax:ColdPipe);
                if(!flowing) continue;
                var end=Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,phase/.30f));
                Pipe(a,end,5,HotWax);
                var trail=Vector2.Lerp(a,end,.77f);
                Pipe(trail,end,2,HotCore);
                CastFace(Square(end,8),HotCore,4);
            }
        }

        void StateRivet(Vector2 pos,bool owned,bool ready)
        {
            CastFace(Square(pos,18),DraftInk,9);
            CastFace(Square(pos,14),owned||ready?HotWax:ColdPipe,7);
            if(owned)
            {
                if(Event.current.type!=EventType.Repaint) return;
                var matrix=GUI.matrix;
                WaxInterface.RotateAbout(pos,-45);
                CastFace(new Rect(pos.x-4,pos.y-3,2,6),DraftInk,.7f);
                CastFace(new Rect(pos.x-4,pos.y+1,9,2),DraftInk,.7f);
                GUI.matrix=matrix;
            }
            else if(ready) Write(pos.x-8,pos.y-9,16,18,"+",planNumber);
            else
            {
                CastFace(new Rect(pos.x-3,pos.y-4,6,7),DraftInk,3);
                CastFace(new Rect(pos.x-1.5f,pos.y-2.5f,3,4),ColdPipe,2);
                CastFace(new Rect(pos.x-4,pos.y,8,5),DraftInk,1);
            }
        }

        void DrawPlate(Rect map,int index)
        {
            U id=SkillPlans[skillBranch][index];
            var offer=ShopCatalog.Find(id);
            if(offer==null || offer.MinimumStage>Stage) return;
            Vector2 center=PlanPoint(map,index);
            var state=SkillLedger.PurchaseStatus(net.LocalPlayerId,id);
            bool owned=state==PurchaseState.Owned;
            bool reached=Reached(state);
            bool selected=id==skillSelected;
            var hit=new Rect(center.x-58,center.y-35,116,97);
            bool hovered=hit.Contains(PadPointer.Position);
            if(PadPointer.Button(hit)) skillSelected=id;
            if(Event.current.type!=EventType.Repaint) return;
            float phase=CastingPhase(id);
            float impact=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.47f,.64f,phase));
            float side=selected?67:60;
            side+=impact*4;
            CastFace(Square(center+new Vector2(0,3),side+6),DraftInk,13);
            CastFace(Square(center,side+5),selected||hovered?HotWax:owned?BronzeRim:ColdPipe,12);
            CastFace(Square(center,side),DraftInk,10);
            Print(Square(center,side-8),id,reached||owned||selected?Color.white:new Color(.72f,.68f,.63f,1));
            var rivet=center+new Vector2(side*.42f,side*.42f);
            StateRivet(rivet,owned,reached);
            if(owned && id==skillUnlock && phase<1)
            {
                float shrink=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.88f,1,phase));
                var color=GUI.color;
                GUI.color=new Color(color.r,color.g,color.b,color.a*(1-shrink));
                WaxInterface.Impression(Square(rivet,Mathf.Lerp(34,18,shrink)),MakerMark(offer),phase);
                GUI.color=color;
            }
            float labelWidth=SkillPlans[skillBranch].Length==12?138:151;
            var label=new Rect(center.x-labelWidth/2,center.y+39,labelWidth,32);
            // A strip of paper knocks out the stovepipe behind labels on vertical runs.
            var nameplate=new GUIContent(id==U.FurnaceYield3?"Wärme-\nrückgewinnung":offer.Name);
            var labelSize=planLabel.CalcSize(nameplate);
            float underlayWidth=Mathf.Min(label.width,labelSize.x+9);
            CastFace(new Rect(center.x-underlayWidth/2,label.y,underlayWidth,planLabel.CalcHeight(nameplate,label.width)),
                new Color32(226,207,164,255),3);
            GUI.Label(label,nameplate,planLabel);
            if(offer.Expert)
                Write(center.x-84,center.y+56,168,24,owned?"Erlernt":offer.Price.ToString("N0",WorkshopCulture)+" Münzen",expertCost);
        }

        void ExpertSheet(Rect r)
        {
            var book=SkillLedger;
            string id=net.LocalPlayerId;
            var p=book.Get(id);
            int tool=p.ToolTier==3?2:p.ToolTier;
            int rank=p.HandRank;
            int preview=skillSelected>=U.PowerGrip && skillSelected<=U.MasterDrive?
                Mathf.Max(rank,1+(int)skillSelected-(int)U.PowerGrip):rank;
            string rate=ToolNames[tool]+"   ·   "+SpeedLabel(p.ToolRate(tool)*.001f);
            if(preview>rank) rate+="   →   "+SpeedLabel(p.ToolRateAt(tool,preview)*.001f);
            Write(r.x+24,r.y+13,165,31,"Handarbeit",expertTitle);
            Write(r.x+174,r.y+14,r.width-198,30,rate,expertRate);
            CastFace(new Rect(r.x+22,r.y+172,r.width-44,2),new Color32(172,141,96,189),1);
            Write(r.x+24,r.y+181,220,28,"Tasche und Werkstatt",expertTitle);
            Write(r.x+243,r.y+181,r.width-267,28,Weight(p.Capacity)+"   ·   Ofen "+SpeedLabel(book.FurnaceRate*.001f),expertRate);
            if(skillPreview==null && book.MotorPool && book.Phase>=3 && !trial)
            {
                bool auto=book.AutoSatchel(id);
                bool on=auto && book.FreightOn;
                Write(r.x+25,r.y+341,278,34,on?"Werkpost holt ab 75 % ab":!book.FreightOn?"Werkpost im Fuhrpark aus":"Tasche selbst leeren",expertTitle);
                GUI.enabled=book.FreightOn;
                if(Button(r.xMax-254,r.y+337,230,41,auto?"Abholung ausschalten":"Tasche abholen lassen",!auto))
                    MotorSend(MotorAction.Satchel,0,auto?0:1);
                GUI.enabled=true;
            }
            else Write(r.x+24,r.y+341,r.width-48,34,"Automatische Abholung ab Stufe 3 im Fuhrpark",expertCost);
        }

        void DrawSkillTree()
        {
            SkillStyles();
            const float width=968,height=646;
            float x=(canvasW-width)/2,y=(canvasH-height)/2;
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            WaxInterface.Seal(new Rect(x+26,y+26,47,47),"tool");
            Write(x+87,y+22,355,52,"Fähigkeitenbaum",heading);
            int known=0,total=0;
            foreach(var o in ShopCatalog.All)
                if(o.MinimumStage<=Stage) { total++; if(SkillLedger.Has(net.LocalPlayerId,o.Id)) known++; }
            if(SkillLedger.PhaseLimit>0 &&
                IconKey(new Rect(x+421,y+24,227,46),Sign.Layers,"Forschung   "+SkillLedger.Phase+" / "+SkillLedger.PhaseLimit))
            { OpenResearchGuide(); return; }
            Write(x+676,y+25,263,30,known+" / "+total+" freigeschaltet",rightValue);
            if(skillPreview!=null) Write(x+648,y+96,289,28,"Vorschau · Lokaler Fortschritt",rightValue);
            else if(GoldEnabled && !trial && !developerTest) GoalSwitch(x+665,y+90);
            float navX=x+25;
            for(int i=0;i<(Stage>=6?PlanNames.Length:ExpertBranch);i++)
            {
                if(Button(navX+i*BranchStep,y+90,BranchStep-5,42,PlanNames[i],skillBranch==i) && i!=skillBranch)
                {
                    skillBranch=i;
                    skillSelected=i==0?U.Scraper:i==1?U.Bag1:i==2?U.Run1:i==3?U.FurnaceSpeed1:i==4?U.Reach1:
                        SkillPlans[ExpertBranch][Mathf.Min(2,SkillLedger.Get(net.LocalPlayerId).HandRank)];
                }
            }
            WaxInterface.Rule(new Rect(x+25,y+145,width-50,2));
            Rect map=new Rect(x+24,y+161,570,400);
            if(planPaper) GUI.DrawTexture(map,planPaper);
            else CastFace(map,new Color32(225,205,163,255),7);
            if(skillBranch==ExpertBranch) ExpertSheet(map);
            DrawLeads(map);
            for(int i=0;i<SkillPlans[skillBranch].Length;i++) DrawPlate(map,i);
            DetailCard(new Rect(x+611,y+160,332,402));
            WaxInterface.Rule(new Rect(x+25,y+574,width-50,2));
            StateRivet(new Vector2(x+40,y+606),true,true);
            Write(x+55,y+591,108,30,"Erlernt",planText);
            StateRivet(new Vector2(x+145,y+606),false,true);
            Write(x+160,y+591,135,30,"Erreichbar",planText);
            StateRivet(new Vector2(x+289,y+606),false,false);
            Write(x+304,y+591,143,30,"Gesperrt",planText);
            if(PlanAvailable) PlanButton(x+425,y+587);
            else if(skillBranch==4) Write(x+408,y+591,356,30,"Gilt auch für alle später gekauften Werkzeuge.",small);
            if(Button(x+width-186,y+588,162,38,"Zurück")) CloseSkillTree();
        }

        void DetailCard(Rect r)
        {
            var o=ShopCatalog.Find(skillSelected);
            if(o==null) return;
            string id=net.LocalPlayerId;
            var book=SkillLedger;
            var state=book.PurchaseStatus(id,o.Id);
            bool learned=state==PurchaseState.Owned;
            bool team=book.OnlineCount>1;
            long balance=o.Shared?book.WorkshopMoney:book.Get(id).Money;
            var prints=new Rect(r.x+11,r.y+10,r.width-22,131);
            WaxInterface.Well(r);
            CastFace(prints,new Color32(67,43,34,255),7);
            Print(new Rect(prints.x+4,prints.y+5,121,121),o.Id,Color.white);
            float column=prints.x+138;
            bool universal=o.Id==U.Edge1 || o.Id>=U.Edge2 && o.Id<=U.Reach3 || o.Id>=U.PowerGrip && o.Id<=U.MasterDrive;
            bool needsStudy=state==PurchaseState.Research && book.PhaseLimit>0 && o.MinimumStage<=book.BuildStage;
            if(!needsStudy)
                Write(column,prints.y+11,160,22,universal?"ALLE WERKZEUGE":o.Shared?"WERKSTATTAUSBAU":"EIGENE AUSRÜSTUNG",caption);
            if(needsStudy)
            {
                SignStyles();
                CardResearch(column,prints.y,book.Study(),book.PlanPhase(o));
            }
            else if(book.PlanPhase(o)<o.RequiredPhase && book.Phase<o.RequiredPhase)
            {
                bool complete=state!=PurchaseState.Research && state!=PurchaseState.Blueprint;
                Write(column,prints.y+36,162,25,Gathered(book.TotalExtracted,o.BlueprintWu),planState);
                var bar=new Rect(column,prints.y+68,148,8);
                CastFace(bar,new Color32(38,23,23,255),4);
                bar.width*=Mathf.Clamp01((float)book.TotalExtracted/(o.BlueprintWu*Economy.Wu));
                if(bar.width>0) CastFace(bar,complete?Mint:HotWax,4);
                Write(column,prints.y+82,162,27,learned?"Erlernt":complete?"Bauplan bereit":team?"Gemeinsam abgebaut":"Wachs abgebaut",planText);
            }
            else
            {
                Write(column,prints.y+40,162,25,o.RequiredPhase==0?"Grundausbau":"Forschung "+o.RequiredPhase,planText);
                WaxInterface.Rule(new Rect(column,prints.y+72,146,1));
                Write(column,prints.y+80,163,29,learned?"Erlernt":Reached(state)?"Bauplan bereit":"Noch offen",planState);
            }
            Write(r.x+17,r.y+148,r.width-34,35,o.Name,planHeadline);
            Write(r.x+18,r.y+184,r.width-35,54,o.Id==U.Lighter?LighterGuide():o.Effect,planEffect);
            WaxInterface.Rule(new Rect(r.x+18,r.y+234,r.width-36,1));
            string required=o.Prerequisite==U.None?"Keine nötig":ShopCatalog.Find(o.Prerequisite).Name;
            bool previous=o.Prerequisite==U.None || book.Has(id,o.Prerequisite);
            StateRivet(new Vector2(r.x+26,r.y+256),previous,false);
            Write(r.x+42,r.y+243,88,27,"Vorstufe",small);
            if(o.Prerequisite!=U.None && PadPointer.Link(new Rect(r.x+129,r.y+241,r.width-146,30),previous?required:"← "+required,planLink))
            {
                ShowPlan(o.Prerequisite);
            }
            if(o.Prerequisite==U.None) Write(r.x+129,r.y+242,r.width-147,27,required,rightValue);
            if(!learned) StateRivet(new Vector2(r.x+26,r.y+286),balance>=o.Price*Economy.Coin,false);
            Write(r.x+42,r.y+275,118,23,o.Shared?"Werkstattkasse":"Eigene Münzen",small);
            Write(r.x+160,r.y+273,r.width-178,26,Money(balance)+" Münzen",rightValue);
            if(learned)
            {
                var card=new Rect(r.x+14,r.y+306,r.width-28,82);
                WaxInterface.Panel(card);
                float phase=CastingPhase(o.Id);
                WaxInterface.Impression(new Rect(card.x+18,card.y+31,47,47),MakerMark(o),phase);
                Write(card.x+81,card.y+13,202,23,o.Shared?"WERKSTATT":"AUSRÜSTUNG",caption);
                Write(card.x+81,card.y+34,210,38,phase<1?"Frisch gegossen":"Freigeschaltet",hudTitle);
            }
            else
            {
                bool suggest=state==PurchaseState.Suggest;
                bool available=state==PurchaseState.Ready || suggest;
                string cost=o.Price.ToString("N0",WorkshopCulture)+" Münzen";
                if(skillPreview==null && available)
                {
                    if(o.Shared && team) Write(r.x+18,r.y+301,r.width-36,28,
                        suggest?"Der Host kauft für alle.":"Du kaufst für alle.",small);
                    if(Button(r.x+15,r.y+340,r.width-30,43,(suggest?"Vorschlagen":o.Shared?"Kaufen":"Lernen")+" · "+cost,true))
                        Send(suggest?Act.Suggest:Act.Learn,(int)o.Id);
                }
                else
                {
                    Write(r.x+42,r.y+301,133,28,o.Shared && team?"Kauf durch Host":"Preis",small);
                    Write(r.x+175,r.y+301,r.width-193,28,cost,rightValue);
                    if(needsStudy)
                    {
                        if(ResearchKey(new Rect(r.x+15,r.y+338,r.width-30,47),book.Study())) OpenResearchGuide(o);
                        return;
                    }
                    CastFace(new Rect(r.x+15,r.y+340,r.width-30,43),new Color32(45,28,29,255),7);
                    StateRivet(new Vector2(r.x+34,r.y+361),false,available);
                    Write(r.x+52,r.y+340,r.width-73,42,available?"In der Schicht freischalten":PurchaseHint(book,id,o,state),planState);
                }
            }
        }

        void DrawSkillUnlockToast()
        {
            if(skillUnlock==U.None || !playing || page!=Page.Shop && page!=Page.Game || UnlockAge>2.25f) return;
            SkillStyles();
            var o=ShopCatalog.Find(skillUnlock);
            float age=UnlockAge;
            var old=GUI.color;
            float fade=StillWax?1:Mathf.Clamp01((2.25f-age)*5);
            GUI.color=new Color(old.r,old.g,old.b,old.a*fade);
            float width=Mathf.Max(304,hudTitle.CalcSize(new GUIContent(o.Name)).x+146);
            float roll=StillWax?0:10*(1-Mathf.SmoothStep(0,1,age/.18f));
            // In play this replaces the objective for the duration of the unlock.
            float x=page==Page.Game?20:(canvasW-width)/2, y=page==Page.Game?20:canvasH-71;
            y-=roll;
            ReserveSongSpace(new Rect(x,y,width,64));
            WaxInterface.Panel(new Rect(x,y,width,64),true);
            Print(new Rect(x+10,y+9,46,46),o.Id,Color.white);
            Write(x+69,y+9,width-131,20,"FREIGESCHALTET",caption);
            Write(x+69,y+28,width-131,29,o.Name,hudTitle);
            WaxInterface.Impression(new Rect(x+width-52,y+25,32,32),MakerMark(o),CastingPhase(o.Id));
            GUI.color=old;
        }
    }
}
