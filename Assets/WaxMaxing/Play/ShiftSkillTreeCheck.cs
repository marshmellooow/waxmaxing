using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator CheckScaledSkillMarks(string folder,StringBuilder report)
        {
            int previousWidth=Screen.width, previousHeight=Screen.height, previousBranch=skillBranch;
            var previousMode=Screen.fullScreenMode; var previousSkill=skillSelected;
            try
            {
                skillBranch=0; skillSelected=UpgradeId.Lighter;
                if(!SkillLedger.Has(net.LocalPlayerId,UpgradeId.Scraper))
                    throw new InvalidOperationException("Gelernter Handschaber für die Bildprüfung fehlt.");
                foreach(int width in new[]{1280,2560})
                {
                    int height=width*9/16;
                    if(Screen.width!=width || Screen.height!=height)
                        Screen.SetResolution(width,height,FullScreenMode.Windowed);
                    yield return WaitForSkillFrameSize(width,height);
                    yield return CaptureFrame(folder,"Skillbaum-Haken-"+width+"x"+height+".png",pixels=>{
                        float scale=Mathf.Min(width/1000f,height/720f);
                        var origin=new Vector2((width/scale-968)/2,(height/scale-646)/2);
                        var map=new Rect(origin.x+24,origin.y+161,570,400);
                        CheckMarkPixels(pixels,width,height,scale,origin+new Vector2(40,606),"Legende");
                        CheckMarkPixels(pixels,width,height,scale,PlanPoint(map,0)+Vector2.one*(60*.42f),"Handschaber");

                        // The inactive Tragen label is cream on brown. Checkmarks use opaque draft ink.
                        var tab=new Rect(origin.x+151,origin.y+90,120,42);
                        for(int y=Mathf.CeilToInt((tab.y+8)*scale);y<(tab.yMax-8)*scale;y++)
                        for(int x=Mathf.CeilToInt((tab.x+12)*scale);x<(tab.xMax-12)*scale;x++)
                            if(PixelDistance(pixels[(height-1-y)*width+x],(Color32)DraftInk)<=4)
                                throw new InvalidDataException("Versetzter Haken über Tragen bei "+width+" × "+height+".");
                    });
                }
            }
            finally
            {
                skillBranch=previousBranch; skillSelected=previousSkill;
                if(Screen.width!=previousWidth || Screen.height!=previousHeight || Screen.fullScreenMode!=previousMode)
                    Screen.SetResolution(previousWidth,previousHeight,previousMode);
            }
            yield return WaitForSkillFrameSize(previousWidth,previousHeight);
            report.AppendLine("Skillbaum bei 1280 × 720 und 2560 × 1440: Haken am Handschaber und in der Legende; Tragen frei.");
        }

        static IEnumerator WaitForSkillFrameSize(int width,int height)
        {
            float deadline=Time.realtimeSinceStartup+4;
            while((Screen.width!=width || Screen.height!=height) && Time.realtimeSinceStartup<deadline) yield return null;
            if(Screen.width!=width || Screen.height!=height)
                throw new InvalidOperationException("Bildprüfung braucht "+width+" × "+height+", verfügbar "+Screen.width+" × "+Screen.height+".");
        }

        static void CheckMarkPixels(Color32[] pixels,int width,int height,float scale,Vector2 center,string label)
        {
            int ink=0, wax=0;
            for(int y=Mathf.FloorToInt((center.y-5)*scale);y<(center.y+5)*scale;y++)
            for(int x=Mathf.FloorToInt((center.x-5)*scale);x<(center.x+5)*scale;x++)
            {
                var offset=new Vector2((x+.5f)/scale,(y+.5f)/scale)-center;
                if(offset.sqrMagnitude>25) continue; // Exclude the dark rim of the rivet.
                var color=pixels[(height-1-y)*width+x];
                if(PixelDistance(color,(Color32)DraftInk)<60) ink++;
                if(PixelDistance(color,(Color32)HotWax)<60) wax++;
            }
            if(ink<8*scale*scale || wax<25*scale*scale)
                throw new InvalidDataException("Haken bei "+label+" verschoben ("+width+" × "+height+", "+ink+" Tintenpixel, "+wax+" Wachspixel).");
        }

        IEnumerator PreviewSkillFrames(string folder,StringBuilder report,bool saved,long personal,long shared)
        {
            if(page!=Page.Title || playing || File.Exists(savePath)!=saved)
                throw new InvalidOperationException("Titelvorschau hat einen unerwarteten Ausgangszustand.");
            var written=File.GetLastWriteTimeUtc(savePath);
            var original=localLook;
            OpenWardrobe(Page.Title);
            var trial=new WorkerLook(original.Body^1,(original.Coat+1)%WorkerLook.Coats.Length,original.Skin,original.Hair);
            FitModel(trial);
            OpenSkillTree(Page.Wardrobe);
            string id=net.LocalPlayerId;
            if(page!=Page.SkillTree || skillPreview==null || economy!=null || playing || owner || lease!=null)
                throw new InvalidOperationException("Die Titelvorschau hat eine Schicht oder Werkstattsitzung eröffnet.");
            int known=0;
            foreach(var o in ShopCatalog.All) if(SkillLedger.Has(id,o.Id)) known++;
            if(known!=(saved?3:0) || SkillLedger.Has(id,UpgradeId.Edge1)!=saved ||
                SkillLedger.Has(id,UpgradeId.FurnaceSpeed1)!=saved || SkillLedger.Get(id).Money!=personal ||
                SkillLedger.WorkshopMoney!=shared)
                throw new InvalidOperationException("Titelvorschau zeigt falsche Freischaltungen oder Geldbeträge.");
            skillBranch=0; skillSelected=saved?UpgradeId.Edge1:UpgradeId.Scraper;
            string dir=Path.Combine(folder,"Faehigkeitenbaum");
            Directory.CreateDirectory(dir);
            yield return GalleryFrame(dir,saved?"07-Titelmenue-Spielstand.png":"00-Titelmenue-Neues-Profil.png",report);
            if(SkillLedger.PhaseLimit>0)
            {
                var before=skillPreview;
                OpenResearchGuide();
                yield return GalleryFrame(dir,saved?"08-Forschung-Spielstand.png":"01-Forschung-Vorschau.png",report);
                if(page!=Page.ResearchGuide || SkillLedger!=before || economy!=null || playing || lease!=null || waypoint.HasValue)
                    throw new InvalidOperationException("Vorschau der Forschung hat die Schicht geändert.");
                SetPage(researchReturn);
                if(page!=Page.SkillTree || skillPreview!=before) throw new InvalidOperationException("Forschungsrückweg.");
            }
            CloseSkillTree();
            yield return null;
            if(page!=Page.Wardrobe || !fitting.Equals(trial) || !localLook.Equals(original) || skillPreview!=null)
                throw new InvalidOperationException("Ungespeicherte Anprobe oder Rückweg aus der Titelvorschau ging verloren.");
            CloseWardrobe();
            if(page!=Page.Title || playing || lease!=null || File.Exists(savePath)!=saved || File.GetLastWriteTimeUtc(savePath)!=written)
                throw new InvalidOperationException("Der Besuch im Titelmenü hat den Spielstand verändert.");
            report.AppendLine(saved?"Titelvorschau nach der Schicht mit beiden Konten und drei Freischaltungen wiederhergestellt.":
                "Titelvorschau mit neuem Profil und unveränderter Anprobe geprüft; kein Spielstand angelegt.");
        }

        IEnumerator SkillTreeFrames(string folder,StringBuilder report)
        {
            if(!playing || !owner || networked || economy==null)
                throw new InvalidOperationException("Der Lauf braucht eine frische lokale Schicht.");
            SkillStyles();
            if(!planPaper || Array.Exists(skillPrints,sheet=>!sheet)) throw new InvalidOperationException("Fähigkeitsbilder fehlen.");
            var prints=new HashSet<(Texture2D,Rect)>();
            foreach(var offer in ShopCatalog.All)
            {
                if(!FindPrint(offer.Id,out int sheet,out Rect uv) || uv.xMin<0 || uv.yMin<0 || uv.xMax>1 || uv.yMax>1 ||
                    !prints.Add((skillPrints[sheet],uv))) throw new InvalidOperationException("Kein eigenes Bildfeld für "+offer.Name);
            }
            var all=new HashSet<UpgradeId>();
            foreach(var plan in SkillPlans)
            {
                foreach(var item in plan)
                {
                    if(item==UpgradeId.None) continue;
                    var o=ShopCatalog.Find(item);
                    if(o==null || o.Prerequisite!=UpgradeId.None && Array.IndexOf(plan,o.Prerequisite)<0)
                        throw new InvalidOperationException("Voraussetzung fehlt auf dem Plan für "+item);
                    all.Add(item);
                }
            }
            if(all.Count!=ShopCatalog.All.Length) throw new InvalidOperationException("Der Fähigkeitenbaum enthält nicht alle Angebote.");
            string id=net.LocalPlayerId;
            var account=economy.Get(id);
            if(economy.Has(id,UpgradeId.Scraper) || economy.Has(id,UpgradeId.Edge1))
                throw new InvalidOperationException("Der Bildtest benötigt einen unbelegten Werkzeugzweig.");
            rig.ResetToDeck();
            if(Near(rig.transform.position,Workshop.Terminal)) throw new InvalidOperationException("Fernkauf wird versehentlich an der Werkbank geprüft.");
            account.Money=600*Economy.Coin;
            long originalWorkshop=economy.WorkshopMoney;
            Send(Act.Learn,(int)UpgradeId.Edge1);
            if(economy.Has(id,UpgradeId.Edge1)||account.Money!=600*Economy.Coin)
                throw new InvalidOperationException("Werkzeug ohne Vorstufe gekauft.");
            Send(Act.Learn,(int)UpgradeId.Scraper);
            if(!economy.Has(id,UpgradeId.Scraper) || account.Money!=(600-65)*Economy.Coin)
                throw new InvalidOperationException("Persönlicher Fernkauf fehlgeschlagen.");
            string dir=Path.Combine(folder,"Faehigkeitenbaum");
            Directory.CreateDirectory(dir);
            OpenSkillTree(Page.Game);
            skillBranch=0; skillSelected=UpgradeId.Edge1; skillUnlock=UpgradeId.None;
            yield return GalleryFrame(dir,"01-Werkzeuge.png",report);
            Send(Act.Learn,(int)UpgradeId.Edge1);
            if(!economy.Has(id,UpgradeId.Edge1) || account.Money!=(600-65-80)*Economy.Coin ||
                economy.WorkshopMoney!=originalWorkshop || skillUnlock!=UpgradeId.Edge1)
                throw new InvalidOperationException("Bestätigte Freischaltung oder Münzbilanz fehlt.");
            try
            {
                yield return CaptureSequence(Path.Combine(dir,"Freischaltung"),25,
                    (frame,t)=>sampleUnlock=t*UnlockDuration);
            }
            finally { sampleUnlock=-1; }
            yield return GalleryFrame(dir,"02-Freigeschaltet.png",report);
            skillBranch=1; skillSelected=UpgradeId.Bag2;
            yield return GalleryFrame(dir,"03-Tragen.png",report);
            skillBranch=2; skillSelected=UpgradeId.Jet1;
            yield return GalleryFrame(dir,"04-Bewegung.png",report);
            skillBranch=3; skillSelected=UpgradeId.FurnaceSpeed1;
            Send(Act.Learn,(int)UpgradeId.FurnaceSpeed1);
            if(originalWorkshop==0 && economy.Has(id,UpgradeId.FurnaceSpeed1))
                throw new InvalidOperationException("Die persönliche Kasse hat einen Werkstattkauf bezahlt.");
            if(!economy.Donate(id,175)) throw new InvalidOperationException("Testspende für die Werkstatt fehlgeschlagen.");
            long personal=account.Money, shared=economy.WorkshopMoney;
            Send(Act.Learn,(int)UpgradeId.FurnaceSpeed1);
            if(!economy.Has(id,UpgradeId.FurnaceSpeed1)||shared-economy.WorkshopMoney!=150*Economy.Coin||account.Money!=personal)
                throw new InvalidOperationException("Werkstatt-Fernkauf oder Kassentrennung ungültig.");
            skillSelected=UpgradeId.FurnaceYield1;
            yield return GalleryFrame(dir,"05-Werkstatt.png",report);
            skillBranch=4; skillSelected=UpgradeId.Reach1;
            yield return GalleryFrame(dir,"06-Feinschliff.png",report);
            skillUnlock=UpgradeId.None;
            CloseSkillTree();
            report.AppendLine("Fähigkeitenbaum: "+all.Count+" Knoten in "+SkillPlans.Length+" Zweigen, "+prints.Count+" eigene Illustrationen und sämtliche Voraussetzungskanten geprüft. Persönliche Fernkäufe mit 65 und 80 Münzen, abgelehnter Kauf ohne Vorstufe, getrennte Werkstattzahlung mit 150 Münzen. Freischaltung in 25 Bildproben über "+UnlockDuration.ToString("0.00",WorkshopCulture)+" Sekunden.");
        }
    }
}
