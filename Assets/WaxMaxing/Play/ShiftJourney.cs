using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // The log reads the actual shared research and the excavated cells.
    // No extra story flags to lose when a crew resumes an older save.
    public sealed partial class Shift
    {
        static readonly string[] JourneySteps={
            "Den Gießhof wecken","Die Honigadern","Ein Signal im Salbei","Unter der Kruste","Der letzte Eintrag"
        };
        static readonly string[] JourneyTitles={
            "Ein Klopfen unter dem Wachs","Der Takt der Honigadern","Eine Spur im Salbei","Signal geortet",
            "Die letzte Wachsschicht","Hitze für den Gussboden","Die Quelle freilegen",
            "Ein Schiff unter dem Wachs","Bereit zum Abheben","Der Himmel über dem Tal"
        };
        static readonly string[] JourneyNotes={
            "Unter den Dünen klopft es dreimal. Dann ist es still. Baue Wachs ab, um die erste Forschungsstufe zu erreichen.",
            "Aus jeder Honigader kommt der gleiche Takt. Wärme das orange Wachs mit dem Feuerzeug an und schaufle es ab. Auch der Honigdachs kann es lösen.",
            "Grünes Wachs dämpft das Signal. Schneide mit der Heißklinge ins Salbeiwachs, um die Quelle zu orten.",
            "Deine Karte hat das Signal erfasst. Wähle „Signal orten“ und folge der Markierung. Für die nächste Stufe brauchst du Salbeiwachs.",
            "Im Rauschen ist eine Startkennung zu hören. Für die violette Schicht brauchst du den Hochtemperaturkern aus Stufe 5.",
            "Der Bauplan liegt vor. Kaufe den Hochtemperaturkern oder plane ihn im Fähigkeitenbaum ein. Ein Kern für die Gruppe genügt für die Tiefenkrabbe.",
            "Am Signal liegt Metall in etwa elf Metern Tiefe. Lege es mit dem Hochtemperaturkern frei oder starte mit der Tiefenkrabbe die Bergung.",
            "Lege den Einstieg, die Wachstanks und den Startschacht frei. Die Tanks versorgen das Schiff beim Start automatisch.",
            "Die Tanks sind angeschlossen. Du entscheidest, wann das Schiff startet. Im Koop müssen alle anwesenden Personen bereit sein.",
            "Das Schiff ist gestartet. Der Gießhof bleibt euch erhalten. Ihr könnt weiterbauen, Funde suchen und gemeinsam neue Aufträge angehen."
        };
        static readonly Sign[] JourneyIcons={Sign.Fire,Sign.Drop,Sign.Layers,Sign.Locate,Sign.Star};
        bool tracingSignal;
        int signalRevision=-1,signalZone=-1;

        int JourneyChapter
        {
            get
            {
                if(economy.Completed) return 9;
                if(!economy.FinaleUnlocked) return economy.Phase;
                return finalSurvey==null || !finalSurvey.Revealed?6:finalSurvey.Ready?8:7;
            }
        }
        int NextZone()
        {
            if(finalSurvey!=null && finalSurvey.Revealed)
                for(int i=0;i<finalSurvey.ZonePercent.Length;i++) if(finalSurvey.ZonePercent[i]<100) return i;
            return -1;
        }
        WaxPoint SignalTarget()
        {
            int zone=NextZone();
            return zone>=0?finalSurvey.ZoneTargets[zone]:digSite.RevealTarget;
        }
        string SignalRegion
        {
            get
            {
                var point=digSite.RevealTarget;
                if(point.Z>40) return point.X<33?"Nordwesten":point.X>67?"Nordosten":"Norden";
                if(point.Z<20) return point.X<33?"Südwesten":point.X>67?"Südosten":"Süden";
                return point.X<33?"Westen":point.X>67?"Osten":"Mitte";
            }
        }
        Vector3 BuriedSignal
        {
            get { var p=SignalTarget();return new Vector3(p.X,p.Y,p.Z); }
        }
        string SignalInstruction()
        {
            if(!economy.FinaleUnlocked) return "Kern ab Stufe 5 nötig";
            int zone=NextZone();
            return zone>=0?finalSurvey.ZoneNames[zone]:"Zum Metall   ·   "+SignalRegion;
        }
        void UpdateSignalRoute()
        {
            if(economy.Completed || finalSurvey!=null && finalSurvey.Ready) { ClearDestination(); return; }
            int zone=NextZone();
            if(signalRevision==field.Revision && signalZone==zone) return;
            signalRevision=field.Revision; signalZone=zone;
            var target=SignalTarget();
            waypoint=new Vector3(target.X,FindGround(target.X,target.Z)+.1f,target.Z);
            destinationSign=zone<0?Sign.Locate:Sign.Rocket;
            destinationLabel=zone<0?"Funksignal":zone==0?"Einstieg":zone==1?"Wachstanks":"Startschacht";
        }
        void FollowSignal()
        {
            ClearDestination();
            tracingSignal=true;
            UpdateSignalRoute();
            if(waypoint.HasValue) OpenWaypointMap();
        }

        string JourneyFooter()
        {
            int step=JourneyChapter;
            if(step==9) return "Freie Schicht   ·   "+economy.Stamps+" Stempel   ·   "+LightsInValley+" / 6 Tallichter";
            if(step==8) return "Zurück ins Revier und mit "+ActionHint("Ready")+" die eigene Bereitschaft umschalten.";
            if(step>=6) return "Die Markierung wechselt zum nächsten offenen Abschnitt.";
            if(step==3 || step==4) return "Funksignal   ·   "+SignalRegion+"   ·   Das Metall liegt rund 11 m unter dem Gießhof.";
            if(step==5) return "Die Tiefenkrabbe im Fuhrpark kann den Startplatz automatisch räumen.";
            return "Stufe "+economy.Phase+" / "+economy.PhaseLimit+"   ·   Jeder Abbau zählt sofort, auch im Koop.";
        }

        void JourneyTimeline(float x,float y,int chapter)
        {
            GUI.DrawTexture(new Rect(x,y,385,410),planPaper);
            Write(x+22,y+14,337,36,"Die Spur im Wachs",paperHead);
            int focus=chapter<=2?chapter:chapter<7?3:chapter<9?4:5;
            for(int i=0;i<5;i++)
            {
                float top=y+63+i*65;
                bool done=i<focus,here=i==focus;
                if(here) CastFace(new Rect(x+16,top-5,351,57),new Color32(255,191,70,181),8);
                if(i<4) CastFace(new Rect(x+46,top+41,3,33),done?(Color)JadeInk:ColdPipe,2);
                var seal=new Rect(x+27,top+3,41,41);
                CastFace(seal,done?JadeInk:here?PressInk:new Color32(144,113,80,255),21);
                Glyph(Inset(seal,8),done?Sign.Check:JourneyIcons[i],done?Mint:here?Brass:Silk);
                Write(x+83,top,269,26,i==4 && chapter>=7?"Das Schiff bergen":JourneySteps[i],paperBody);
                string hint=done?"Erledigt":here?"Dein nächstes Ziel":i==1?"Ab Stufe 1":i==2?"Ab Stufe 2":i==3?"Ab Stufe 3":"Nach der Entdeckung";
                Write(x+83,top+23,263,23,hint,planLabelLeft);
            }
        }

        GUIStyle planLabelLeft;
        void DrawJourney(float x,float y)
        {
            if(planLabelLeft==null) planLabelLeft=Label(text.font,14,DraftInk);
            int chapter=JourneyChapter;
            JourneyTimeline(x,y,chapter);
            x+=408;
            const float width=472;
            Write(x,y,width,29,chapter==9?"HAUPTZIEL ERREICHT":chapter>=7?"BERGUNG":"FORSCHUNGSSTUFE "+economy.Phase,caption);
            Write(x,y+30,width,39,JourneyTitles[chapter],planHeadline);
            Write(x,y+80,width,101,JourneyNotes[chapter],planEffect);
            WaxInterface.Rule(new Rect(x,y+186,width,1));
            if(chapter<5)
            {
                var p=economy.Study();
                MaterialMark(new Rect(x,y+213,41,41),p.MissingSampleWu>0?p.Sample:-1);
                Write(x+54,y+203,width-56,32,"Für Stufe "+p.Stage,hudTitle);
                Write(x+54,y+236,width-56,25,ResearchRemainder(p),signValue);
                Write(x,y+262,width,24,Gathered(p.Gathered,p.Goal)+" insgesamt",signHint);
                StudyBar(new Rect(x,y+287,width,8),p.Gathered,p.Goal,HotWax);
                if(p.Required>0)
                {
                    Write(x,y+299,width,24,"Davon "+Gathered(p.Tested,p.Required)+" "+StrataNames[p.Sample],signHint);
                    StudyBar(new Rect(x,y+324,width,8),p.Tested,p.Required,LayerInk[p.Sample]);
                }
            }
            else if(chapter==5)
            {
                var core=ShopCatalog.Find(UpgradeId.FinalHeat);
                Print(new Rect(x,y+207,109,109),core.Id,Color.white);
                Write(x+128,y+215,width-128,34,core.Name,hudTitle);
                Write(x+128,y+257,width-128,32,core.Price.ToString("N0",WorkshopCulture)+" Münzen",signValue);
                Write(x+128,y+294,width-128,31,"Vorstufe   ·   "+ShopCatalog.Find(core.Prerequisite).Name,signHint);
            }
            else if(chapter==6)
            {
                Glyph(x,y+215,41,Sign.Locate,Mint);
                Write(x+60,y+211,width-60,32,"Funksignal   ·   "+SignalRegion,hudTitle);
                Write(x+60,y+250,width-60,28,TargetBearing(digSite.RevealTarget),signValue);
                Write(x,y+298,width,34,"Die Außenhülle wird sichtbar, sobald das Wachs weicht.",signHint);
            }
            else if(chapter==7 || chapter==8)
            {
                for(int i=0;i<3;i++)
                {
                    int n=finalSurvey.ZonePercent[i];
                    float top=y+201+i*47;
                    Write(x,top,350,27,finalSurvey.ZoneNames[i],signValue);
                    Write(x+354,top,117,27,n+" %",signRight);
                    StudyBar(new Rect(x,top+30,width,7),n*Economy.Wu,100,HotWax);
                }
            }
            else
            {
                Glyph(x,y+216,53,Sign.Rocket,HotWax);
                Write(x+73,y+212,width-73,36,"Start geglückt",hudTitle);
                Write(x+73,y+253,width-73,33,Weight(economy.TotalExtracted)+" gemeinsam abgebaut",signValue);
            }
            var primary=new Rect(x,y+353,260,50);
            var secondary=new Rect(x+270,y+353,202,50);
            if(chapter<5)
            {
                if(IconKey(primary,Sign.Layers,"Zur Forschung",true)) { OpenResearchGuide();return; }
                if(chapter>=3)
                {
                    if(IconKey(secondary,Sign.Map,"Signal orten")) FollowSignal();
                }
                else if(IconKey(secondary,Sign.Map,"Wachs finden"))
                {
                    var p=economy.Study();
                    FindLayer(p.MissingSampleWu>0?p.Sample:0);
                    if(probeValid) FollowBore(true);
                    else Say("Hier gibt es keine passende Schicht mehr.");
                }
            }
            else if(chapter==5)
            {
                if(IconKey(primary,Sign.Skills,"Zum Kern",true))
                { ShowPlan(UpgradeId.FinalHeat);OpenSkillTree(Page.Orders);return; }
                if(IconKey(secondary,Sign.Map,"Signal orten")) FollowSignal();
            }
            else if(chapter<=7)
            {
                if(IconKey(primary,Sign.Map,"Ziel auf der Karte",true)) { FollowSignal();return; }
                if(IconKey(secondary,Sign.Motor,"Tiefenkrabbe")) { OpenGarage(); PickMachine(2);garageJob=MotorJob.Salvage; }
            }
            else if(IconKey(new Rect(x,y+353,width,50),Sign.Back,chapter==9?"Weiter im Revier":"Zurück zur Startfreigabe",true))
                SetPage(Page.Game);
        }
    }
}
