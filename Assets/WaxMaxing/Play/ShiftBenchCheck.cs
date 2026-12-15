using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator BenchFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var a=economy.Get(id);
            if(a.Money!=0 || CollectOffers(ShopFilter.Next,false)!=2 ||
                CollectOffers(ShopFilter.Budget,false)!=0 || CollectOffers(ShopFilter.Next,true)!=2)
                throw new System.IO.InvalidDataException("Ausrüstung im neuen Revier");
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            rig.transform.position=Workshop.Terminal+new Vector3(0,-Workshop.Terminal.y,1.53f);
            rig.Eye.transform.LookAt(Workshop.Terminal);
            Interact(true);
            VerifyShift(page==Page.Shop,"Werkbank");
            yield return PadClick(974,180);
            VerifyShift(shopFilter==ShopFilter.Budget && NextPurchase()==null,"Nur Bezahlbares");
            yield return GalleryFrame(dir,"01-Sparen.png",report);
            a.Money=320*Economy.Coin;
            yield return GalleryFrame(dir,"02-Bezahlbar.png",report);
            yield return PadClick(262,269);
            VerifyShift(page==Page.SkillTree && skillSelected==UpgradeId.Scraper && a.Money==320*Economy.Coin,
                "Vorschau durch Zeilenbild");
            yield return PadClick(366,148);
            yield return PadClick(677,264);
            VerifyShift(skillSelected==UpgradeId.Bag2,"Wachstasche II");
            yield return PadClick(983,148);
            VerifyShift(buildGoal?.Id==UpgradeId.Bag2 && NextPurchase()?.Id==UpgradeId.Scraper,"Vorstufe");
            yield return GalleryFrame(dir,"03-Bauziel.png",report);
            yield return PadClick(1027,642);
            VerifyShift(page==Page.Shop && shopFilter==ShopFilter.Budget,"Rückkehr zur Liste");
            yield return PadClick(845,178);
            yield return GalleryFrame(dir,"04-Erreichbar.png",report);
            yield return PadClick(870,265);
            VerifyShift(a.ToolTier==1 && NextPurchase()?.Id==UpgradeId.Bag1,"Kauf der Vorstufe");
            yield return PadClick(941,630);
            cc.enabled=true; rig.ResetToDeck();
            Interact(false);
            gamepad.Clear();
            GoldFrame();
            yield return GalleryFrame(dir,"05-Auftrag.png",report);
            EndSession();
            yield return StartQuarryCheck();
            if(buildGoal?.Id!=UpgradeId.Bag2 || NextPurchase()?.Id!=UpgradeId.Bag1)
                throw new System.IO.InvalidDataException("Ziel nach Neustart");
            OpenSkillTree(Page.Game);
            VerifyShift(skillSelected==UpgradeId.Bag1,"Vorstufe im Baum");
            yield return PadClick(933,558);
            VerifyShift(economy.Has(id,UpgradeId.Bag1) && NextPurchase()?.Id==UpgradeId.Bag2,"Wachstasche I");
            yield return PadClick(877,148);
            VerifyShift(skillSelected==UpgradeId.Bag2,"Sprung zum Ziel");
            yield return PadClick(933,558);
            GoldFrame();
            VerifyShift(economy.Has(id,UpgradeId.Bag2) && buildGoal==null && !ShiftPrefs.HasKey(BuildGoalKey) &&
                economy.Get(id).Money==47*Economy.Coin,"Letzter Schritt und Kassensturz");
            CloseSkillTree();
            SetPage(Page.Shop);
            yield return PadClick(539,178);
            VerifyShift(commonShop,"Gemeinschaftsbereich");
            yield return GalleryFrame(dir,"06-Gemeinsam.png",report);
            int offers=0;
            foreach(bool shared in new[]{true,false})
            {
                commonShop=shared;
                offers+=CollectOffers(ShopFilter.All,shared);
                for(int row=0;row<CollectOffers(ShopFilter.All,shared);row+=4)
                {
                    catalogScroll.y=row*72;
                    yield return null;
                }
            }
            VerifyShift(offers==ShopCatalog.All.Length,"Vollständiger Katalog");
            SetPage(Page.Game); gamepad.Clear();
            report.AppendLine("Drei Ansichten, beide Geldbeutel und "+offers+" Pläne. Vorschau ohne Kauf. Bauziel Wachstasche II, Handschaber in der Werkbank, Neustart, beide Taschen per Fähigkeitenbaum. Testguthaben 320, Endstand 47 Münzen, Ziel entfernt.");
            yield return FurnaceFrames(dir,report);
            EndSession();
        }

        static void BenchWax(Economy book,string id,int amount,int material=0)
        {
            while(amount>0)
            {
                int load=System.Math.Min(book.Free(id),amount);
                VerifyShift(load>0,"Testtasche hat Platz");
                book.CreditWax(id,material,load);
                VerifyShift(book.Deposit(id)==load,"Testlieferung für die Werkstatt");
                book.Tick(500000);
                amount-=load;
            }
        }

        static void PrepareCrewFurnace(Economy book,string guest)
        {
            string buyer=book.HostId;
            BenchWax(book,buyer,1150*Economy.Wu);
            BenchWax(book,guest,1200*Economy.Wu);
            VerifyShift(book.Donate(buyer,278) && book.Donate(guest,278) &&
                book.Buy(buyer,UpgradeId.FurnaceSpeed1) && book.Buy(buyer,UpgradeId.FurnaceYield1) &&
                book.Buy(buyer,UpgradeId.FurnaceBuffer1) && book.Buy(buyer,UpgradeId.Pad1) &&
                book.WorkshopMoney==516*Economy.Coin,"Gemeinsamer Ofen und 516 Münzen");
        }

        // Run both roles through the same local command handler, with the
        // logged-in profile as guest first, then as host. No second player process.
        IEnumerator FurnaceFrames(string dir,StringBuilder report)
        {
            const UpgradeId second=UpgradeId.FurnaceSpeed2;
            var plan=ShopCatalog.Find(second);
            string id=net.LocalPlayerId;
            var first=ShopCatalog.Find(UpgradeId.FurnaceSpeed1);
            var low=new Economy(id,Stage);
            low.FundTestPurse(true,first.Price-1);
            BenchWax(low,id,4500);
            VerifyShift(low.PurchaseStatus(id,first.Id)==PurchaseState.Funds &&
                PurchaseHint(low,id,first,PurchaseState.Funds)=="Noch 1 Münze","Bruchteil einer Münze fehlt");
            foreach(bool host in new[]{false,true})
            {
                string buyer=host?id:"bench-host", guest=host?"bench-peer":id;
                var book=new Economy(buyer,Stage);
                VerifyShift(book.Join(guest),"Zweites Werkstattprofil");
                PrepareCrewFurnace(book,guest);
                economy=Economy.Decode(book.Encode());
                commonShop=true; shopFilter=ShopFilter.All;
                int row=System.Array.IndexOf(benchRows,plan,0,CollectOffers(ShopFilter.All,true));
                VerifyShift(row>=0,"Doppelschnecke in der Werkbank");
                catalogScroll=new Vector2(0,row*72);
                SetPage(Page.Shop);
                if(host) yield return GalleryFrame(dir,"09-Werkbank.png",report);
                yield return PadClick(262,269);
                VerifyShift(page==Page.SkillTree && skillSelected==second &&
                    PurchaseHint(economy,id,plan,economy.PurchaseStatus(id,second))=="Noch 2.050 WU abbauen",
                    "Gemeinsamer Abbau im Baum");
                yield return PadClick(933,558);
                VerifyShift(economy.Get(id).LastAction==0 && economy.WorkshopMoney==516*Economy.Coin &&
                    System.Array.IndexOf(benchRows,plan,0,CollectOffers(ShopFilter.Next,true))<0,
                    "Kein Kauf oder Vorschlag vor der Freigabe");
                if(!host) yield return GalleryFrame(dir,"07-Gemeinsamer-Abbau.png",report);
                BenchWax(economy,buyer,2050*Economy.Wu-1);
                VerifyShift(PurchaseHint(economy,id,plan,economy.PurchaseStatus(id,second))=="Noch 1 WU abbauen",
                    "Restsumme unter einer WU");
                economy.CreditWax(guest,0,1);
                VerifyShift(System.Array.IndexOf(benchRows,plan,0,CollectOffers(ShopFilter.Budget,true))>=0,
                    "Bezahlbar nach dem letzten Schnitt des Gasts");
                yield return GalleryFrame(dir,host?"10-Kaufen.png":"08-Vorschlagen.png",report);
                notice="";
                long purse=economy.WorkshopMoney;
                yield return PadClick(933,558);
                if(!host)
                {
                    VerifyShift(notice=="Dem Host vorgeschlagen · "+plan.Name && economy.WorkshopMoney==purse && !economy.Has(id,second),
                        "Vorschlag erreicht den Host ohne Abbuchung");
                }
                else
                {
                    yield return PadClick(933,558);
                    VerifyShift(economy.WorkshopMoney==purse-430*Economy.Coin && economy.FurnaceRate==8000 &&
                        economy.Has(guest,second) && economy.Has(id,second),"Ein Kauf für beide");
                    yield return GalleryFrame(dir,"11-Freigeschaltet.png",report);
                }
                CloseSkillTree();
            }
            SetPage(Page.Game); gamepad.Clear();
            report.AppendLine("Doppelschnecke mit zwei Profilen. Bei 2.350 WU und 516 Münzen gesperrt. Bei 4.400 WU Gastvorschlag ohne Abbuchung, Hostkauf einmalig 430 Münzen, beide 8 WU/s.");
        }
    }
}
