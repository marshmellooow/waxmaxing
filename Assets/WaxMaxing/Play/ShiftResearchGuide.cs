using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Page researchReturn;
        int guideStage;
        Offer guideOffer;
        Texture2D seamMarks;
        GUIStyle guideBalance,guideName,guideCount,guideSmall;
        static readonly string[] WorkshopDiscoveries={
            "",
            "Honigdachs und Werkpost im Fuhrpark",
            "Mehr Antrieb · Autopilot nach 600 WU im Fahrzeug",
            "Walzenbär, Autopilot und Kaufplan",
            "Tiefenkrabbe und Serienaufträge",
            "Mit dem Hochtemperaturkern zum Startplatz"
        };

        // Zero follows the next incomplete step, even while a crew keeps working.
        void OpenResearchGuide(Offer goal=null,int stage=0)
        {
            if(SkillLedger==null || SkillLedger.PhaseLimit==0) return;
            researchReturn=page;
            guideStage=Mathf.Clamp(stage,0,SkillLedger.PhaseLimit);
            guideOffer=goal;
            SetPage(Page.ResearchGuide);
        }

        void GuidePrint(UpgradeId id)
        {
            ShowPlan(id);
            if(researchReturn==Page.SkillTree) SetPage(Page.SkillTree);
            else OpenSkillTree(researchReturn);
        }

        static string ResearchRemainder(Economy.ResearchPlan p)
        {
            if(p.Done) return "Stufe "+p.Stage+" erreicht";
            if(p.MissingSampleWu>0)
                return "Noch "+p.MissingSampleWu.ToString("N0",WorkshopCulture)+" WU "+StrataNames[p.Sample];
            if(p.MissingWu>0) return "Noch "+p.MissingWu.ToString("N0",WorkshopCulture)+" WU abbauen";
            return "Vorherige Stufe abschließen";
        }

        void MaterialMark(Rect r,int layer)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var tint=layer<0?Gold:(Color)LayerInk[layer];
            CastFace(r,tint,r.width*.5f);
            CastFace(Inset(r,1.5f),layer==2?(Color)JadeInk:Dark,r.width*.5f);
            if(!seamMarks) seamMarks=Resources.Load<Texture2D>("WaxInterface/Wachsarten");
            var inner=Inset(r,r.width*.16f);
            if(layer<0 || !seamMarks) { Glyph(inner,Sign.Layers,tint); return; }
            var old=GUI.color;
            GUI.color=old*tint;
            GUI.DrawTextureWithTexCoords(inner,seamMarks,new Rect(.25f*layer,0,.25f,1));
            GUI.color=old;
        }

        static void StudyBar(Rect r,long amount,int goal,Color active)
        {
            CastFace(r,new Color32(52,30,29,235),r.height*.5f);
            float ratio=Mathf.Clamp01((float)amount/(goal*Economy.Wu));
            if(ratio<=0) return;
            r.width=Mathf.Max(2,ratio*r.width);
            CastFace(r,amount>=(long)goal*Economy.Wu?(Color)Mint:active,r.height*.5f);
        }

        void CardResearch(float x,float y,Economy.ResearchPlan p,int required)
        {
            Write(x,y+5,166,23,p.Stage==required?"ABBAU FÜR STUFE "+p.Stage:"ZUERST STUFE "+p.Stage+" / "+required,caption);
            Write(x,y+28,164,22,Gathered(p.Gathered,p.Goal),signValue);
            StudyBar(new Rect(x,y+54,152,7),p.Gathered,p.Goal,HotWax);
            if(p.Required==0)
            {
                Write(x,y+69,164,23,"Jede Wachsart zählt",planState);
                Write(x,y+92,162,22,"direkt beim Abbau.",planText);
                return;
            }
            MaterialMark(new Rect(x,y+68,22,22),p.Sample);
            Write(x+27,y+67,140,24,"Davon "+StrataNames[p.Sample],planText);
            Write(x,y+89,163,22,Gathered(p.Tested,p.Required),signValue);
            StudyBar(new Rect(x,y+114,152,7),p.Tested,p.Required,LayerInk[p.Sample]);
        }

        bool ResearchKey(Rect r,Economy.ResearchPlan p)
        {
            SignStyles();
            bool pressed=PadPointer.Button(r);
            KeySoundAt(r,pressed);
            bool hover=r.Contains(PadPointer.Position);
            CastFace(r,hover?HotCore:BronzeRim,8);
            CastFace(Inset(r,1.3f),hover?new Color32(110,68,53,255):new Color32(72,44,41,255),7);
            Glyph(r.x+11,r.center.y-11,22,Sign.Layers,HotWax);
            Write(r.x+40,r.y+1,r.width-68,22,ResearchRemainder(p),r.width<300?guideSmall:signValue);
            Write(r.x+40,r.y+20,r.width-68,21,"Fundort und Anleitung",signFoot);
            Glyph(r.xMax-29,r.center.y-10,20,Sign.Arrow,HotWax);
            return pressed;
        }

        void ChapterTab(Rect r,Economy.ResearchPlan p,bool selected,bool next)
        {
            bool pressed=PadPointer.Button(r);
            KeySoundAt(r,pressed);
            bool over=r.Contains(PadPointer.Position);
            if(pressed) guideStage=next?0:p.Stage;
            CastFace(r,selected?HotCore:over?(Color)Brass:BronzeRim,9);
            CastFace(Inset(r,selected?2:1),selected?Brass:over?new Color32(112,69,55,255):new Color32(61,38,38,255),8);
            var col=selected?Dark:p.Done?(Color)SeaGlass:HotWax;
            Write(r.x+12,r.y+3,r.width-48,27,"Stufe "+p.Stage,selected?signDark:signLabel);
            Glyph(r.xMax-32,r.y+7,20,p.Done?Sign.Check:next?Sign.Arrow:Sign.Layers,col);
            Write(r.x+12,r.y+29,r.width-24,23,StageNames[p.Stage],selected?guideName:signValue);
            StudyBar(new Rect(r.x+11,r.y+56,r.width-22,5),p.Gathered,p.Goal,selected?(Color)JadeInk:HotWax);
            if(p.Required>0) StudyBar(new Rect(r.x+11,r.y+64,r.width-22,5),p.Tested,p.Required,LayerInk[p.Sample]);
        }

        void StudyReceipt(float x,float y,float width,Economy.ResearchPlan p,bool sample)
        {
            int layer=sample?p.Sample:-1;
            long amount=sample?p.Tested:p.Gathered;
            int goal=sample?p.Required:p.Goal;
            long left=sample?p.MissingSampleWu:p.MissingWu;
            MaterialMark(new Rect(x,y+6,41,41),layer);
            x+=53; width-=53;
            Write(x,y,width,23,sample?"Davon "+StrataNames[layer]:"Gesamter Abbau",paperBody);
            Write(x,y+23,width,25,Gathered(amount,goal),guideCount);
            Write(x+175,y+22,width-175,25,left==0?"Erfüllt":"Noch "+left.ToString("N0",WorkshopCulture)+" WU",guideBalance);
            StudyBar(new Rect(x,y+52,width,10),amount,goal,sample?(Color)LayerInk[layer]:HotWax);
        }

        string ExtractionTip(int layer)
        {
            if(layer==0) return "Oben auf den Dünen mit der Handklinge schaben. Das Wachs zählt schon vor dem Gang zum Ofen.";
            if(layer==1) return "Mit dem Feuerzeug anwärmen, dann innerhalb von 18 s mit der Schaufel abbauen.";
            if(layer==2) return "Bis zur grünen Schicht graben. Die Heißklinge schneidet das Salbeiwachs direkt.";
            return "Den Hochtemperaturkern freischalten und die violette Schicht am Startplatz abtragen.";
        }

        void StudySheet(Rect r,Economy.ResearchPlan p,Economy.ResearchPlan next)
        {
            float x=r.x+21,y=r.y,w=r.width-42;
            if(planPaper) GUI.DrawTexture(r,planPaper);
            else CastFace(r,new Color32(225,205,163,255),7);
            Write(x,y+11,w,34,p.Done?"Stufe "+p.Stage+" erreicht":"So erreichst du Stufe "+p.Stage,paperHead);
            StudyReceipt(x,y+51,w,p,false);
            if(p.Required>0) StudyReceipt(x,y+127,w,p,true);
            else
            {
                MaterialMark(new Rect(x,y+135,41,41),0);
                Write(x+53,y+126,w-53,27,"Jede Wachsart zählt.",paperBody);
                Write(x+53,y+153,w-53,26,"Es wird kein Wachs verbraucht.",guideName);
            }
            CastFace(new Rect(x,y+203,w,1),DraftInk,.5f);
            int layer=p.Sample;
            Write(x,y+209,w,28,StrataNames[layer]+"   ·   Schicht "+(layer+1),paperBody);
            Write(x,y+238,w,54,ExtractionTip(layer),guideName);
            if(!p.Done && p.Stage>next.Stage)
            {
                if(IconKey(new Rect(x,y+302,w,44),Sign.Back,"Zuerst Stufe "+next.Stage+" erreichen",true))
                    guideStage=0;
                return;
            }
            bool canLocate=playing && GoldEnabled && skillPreview==null && !trial;
            float toolWidth=layer==0?0:161;
            if(canLocate)
            {
                if(IconKey(new Rect(x,y+302,w-toolWidth,44),Sign.Map,"Fundort auf Karte",true))
                {
                    FindLayer(layer);
                    if(probeValid) FollowBore(true);
                    else Say("Hier wurde kein "+StrataNames[layer]+" mehr gefunden.");
                }
            }
            else Write(x,y+302,w-toolWidth,44,"Karte im Spiel verfügbar",guideName);
            if(layer>0 && IconKey(new Rect(x+w-toolWidth+8,y+302,toolWidth-8,44),Sign.Tools,layer==1?"Feuerzeug":"Heißklinge"))
                GuidePrint(layer==1?UpgradeId.Lighter:UpgradeId.HotTool);
        }

        static readonly Offer[] StudyPrints=SortedStudyPrints();
        static Offer[] SortedStudyPrints()
        {
            var list=(Offer[])ShopCatalog.All.Clone();
            Array.Sort(list,(a,b)=>a.BlueprintWu!=b.BlueprintWu?a.BlueprintWu.CompareTo(b.BlueprintWu):a.Id.CompareTo(b.Id));
            return list;
        }

        string PlanCondition(Economy book,Offer item)
        {
            int earliest=book.PlanPhase(item);
            return "Stufe "+earliest+(earliest<item.RequiredPhase?" + "+item.BlueprintWu.ToString("N0",WorkshopCulture)+" WU":"");
        }

        void ChapterPrints(Rect r,Economy book,int stage)
        {
            Write(r.x,r.y,r.width,36,"Baupläne",hudTitle);
            Write(r.x+149,r.y+4,r.width-151,29,"Im Fähigkeitenbaum öffnen",rightValue);
            int count=0;
            foreach(var item in StudyPrints)
                if(item.RequiredPhase==stage && item.MinimumStage<=book.BuildStage) count++;
            float step=Mathf.Min(63,254/Mathf.Max(1,(count+1)/2));
            int i=0;
            foreach(var item in StudyPrints)
            {
                if(item.RequiredPhase!=stage || item.MinimumStage>book.BuildStage) continue;
                float w=(r.width-8)*.5f;
                var cell=new Rect(r.x+i%2*(w+8),r.y+43+(i/2)*step,w,step-5);
                i++;
                bool pressed=PadPointer.Button(cell);
                KeySoundAt(cell,pressed);
                bool highlight=item==guideOffer || cell.Contains(PadPointer.Position);
                CastFace(cell,highlight?(Color)Brass:ColdPipe,8);
                CastFace(Inset(cell,highlight?2:1),highlight?new Color32(101,65,47,255):DarkGlass,7);
                float side=cell.height-8;
                Print(new Rect(cell.x+27-side*.5f,cell.y+4,side,side),item.Id,Color.white);
                string condition=book.Has(net.LocalPlayerId,item.Id)?"Erlernt":book.Researched(item)?"Bauplan bereit":PlanCondition(book,item);
                Write(cell.x+55,cell.center.y-24,w-58,24,item.Name,LineSize(item.Name,signValue)>w-58?guideSmall:signValue);
                Write(cell.x+58,cell.center.y-2,w-62,23,condition,book.Researched(item)?signMint:signFoot);
                if(pressed) { GuidePrint(item.Id); return; }
            }
            WaxInterface.Rule(new Rect(r.x,r.y+303,r.width,1));
            Glyph(r.x+1,r.y+319,26,stage==5?Sign.Rocket:Sign.Motor,HotWax);
            Write(r.x+37,r.y+313,r.width-39,39,WorkshopDiscoveries[stage],signValue);
        }

        void DrawResearchGuide()
        {
            PrepareGoldInk(); SkillStyles(); SignStyles();
            if(guideBalance==null)
            {
                guideBalance=Label(text.font,15,DraftInk,true,TextAnchor.MiddleRight);
                guideName=Label(text.font,15,DraftInk,true);
                guideName.wordWrap=true;
                guideCount=Label(text.font,18,DraftInk,true);
            }
            var book=SkillLedger;
            var next=book.Study();
            var shown=guideStage==0?next:book.Study(guideStage);
            const float width=968,height=646;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(31,21,28,119));
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            MaterialMark(new Rect(x+28,y+28,49,49),-1);
            Write(x+92,y+18,423,45,"Forschung",heading);
            Write(x+94,y+62,820,25,"Jeder Abbau zählt sofort für alle. Auch Pads und Fahrzeuge bringen euch weiter.",signValue);
            Write(x+645,y+24,292,33,"Stufe "+book.Phase+" / "+book.PhaseLimit+(next.Done?"   ·   Abgeschlossen":""),rightValue);
            float slot=(width-44)/book.PhaseLimit;
            for(int i=1;i<=book.PhaseLimit;i++)
                ChapterTab(new Rect(x+26+(i-1)*slot,y+100,slot-8,78),book.Study(i),shown.Stage==i,!next.Done && i==next.Stage);
            StudySheet(new Rect(x+25,y+194,432,366),shown,next);
            if(page!=Page.ResearchGuide) return;
            ChapterPrints(new Rect(x+477,y+196,464,364),book,shown.Stage);
            if(page!=Page.ResearchGuide) return;
            WaxInterface.Rule(new Rect(x+25,y+572,918,2));
            if(guideOffer!=null)
            {
                Print(new Rect(x+29,y+584,44,44),guideOffer.Id,Color.white);
                Write(x+83,y+582,641,24,guideOffer.Name+"   ·   "+PlanCondition(book,guideOffer),signLabel);
                var state=book.PurchaseStatus(net.LocalPlayerId,guideOffer.Id);
                Write(x+83,y+605,641,23,state==PurchaseState.Research?"Nächster Schritt   ·   "+ResearchRemainder(next):
                    state==PurchaseState.Blueprint?PurchaseHint(book,net.LocalPlayerId,guideOffer,state):"Forschungsziel erreicht",signFoot);
            }
            else
            {
                Glyph(x+33,y+592,25,Sign.Book,Brass);
                Write(x+73,y+585,667,42,shown.Done?"Erreichte Stufen und Baupläne bleiben im Revier erhalten.":
                    shown.Stage>next.Stage?"Schließe zuerst Stufe "+next.Stage+" ab. Der bisherige Abbau zählt weiter.":
                    "Die Stufe steigt automatisch, sobald alle Balken voll sind.",signValue);
            }
            if(IconKey(new Rect(x+765,y+584,176,43),Sign.Back,"Zurück")) SetPage(researchReturn);
        }
    }
}
