using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        enum Errand { Approach,Work,Kiln,Cooling,Counter }

        // A rendered, paced first purchase. The driver supplies walking, look
        // direction, triggers and X. No positioning, wax or money shortcuts.
        IEnumerator FirstPurchaseFrames(string dir,StringBuilder report,bool simple)
        {
            UnityEngine.Random.InitState(80241);
            showFps=false;
            yield return StartQuarryCheck();
            surface.Flush();
            string id=net.LocalPlayerId;
            var account=economy.Get(id);
            if(account.Inventory!=0 || account.Money!=0 || field.Revision!=0)
                throw new InvalidDataException("Für den Einstieg fehlt eine leere Schicht.");
            ChooseTutorial(true);
            EndInductionFilm();
            int trips=0,rolls=0;
            float seconds=0,since=0,nextFan=0,workSeconds=0,travel=0,firstTime=0;
            int price=ShopCatalog.Find(UpgradeId.Scraper).Price;
            long targetMoney=price*Economy.Coin;
            var task=Errand.Approach;
            var eye=rig.Eye.transform;
            int prevSweep=0;
            while(page==Page.Game)
            {
                ReturnToEye();
                float dt=Time.unscaledDeltaTime;
                CountTime(dt);
                seconds+=dt;
                since+=dt;
                AdvanceLesson(); UpdateTutorialRoute();
                tickCarry+=dt*1000f;
                int ms=(int)tickCarry; tickCarry-=ms;
                TickWorkshop(ms);
                site.FurnaceActivity(economy.Queued>0,(float)economy.Queued/economy.BufferCapacity,false,false,false);
                sound.SetFurnace(economy.Queued>0);
                if(seconds>221 || since>(task==Errand.Work?69:task==Errand.Cooling?30:12))
                    throw new InvalidDataException("Erste Schicht stockt bei "+task+" nach "+seconds+" s, Fuß "+rig.transform.position+
                        ", Blick "+eye.eulerAngles+", Geld "+Money(account.Money)+", Beutel "+account.Inventory+", "+notice);
                if(task==Errand.Work && TutorialAtKiln)
                { task=Errand.Kiln; since=0; }
                if(tutorialStep==TutorialStep.Smelt)
                {
                    if(task!=Errand.Cooling)
                    {
                        task=Errand.Cooling; since=0;
                        yield return GalleryFrame(dir,"Auszahlung.png",report);
                    }
                    gamepad.Sample(default,false,false);
                    yield return null;
                    continue;
                }
                if(task==Errand.Cooling) { task=Errand.Approach;since=0; }
                if(account.Money>=targetMoney && task!=Errand.Counter && tutorialStep==TutorialStep.Buy)
                { task=Errand.Counter; since=0; }
                var foot=rig.transform.position;
                float aisle=3.12f+trips%6*1.82f;
                var point=new Vector3(aisle,0,-.52f);
                if(task==Errand.Kiln) point=Workshop.Furnace+Vector3.forward*1.85f;
                if(task==Errand.Counter) point=Workshop.Terminal+Vector3.forward*1.7f;
                Vector3 to=Vector3.ProjectOnPlane(point-foot,Vector3.up);
                if(task==Errand.Approach && to.magnitude<.21f)
                { task=Errand.Work; since=0; }
                var control=new WorkerRig.Motion();
                bool work=task==Errand.Work;
                bool use=(task==Errand.Kiln || task==Errand.Counter) && to.magnitude<.25f && !rig.Pouring;
                bool fan=work && !simple && account.Momentum>=100 && seconds>=nextFan;
                if(fan) nextFan=seconds+.77f;
                if(work)
                {
                    workSeconds+=dt;
                    float dx=Mathf.PingPong((simple?.89f:2.61f)*since+.75f,1.93f)-.965f;
                    float z=.59f+.15f*Mathf.PingPong(since,6.2f);
                    float ground=FindGround(aisle+dx,z);
                    var cut=new Vector3(aisle+dx,Mathf.Max(-1.11f,ground-.04f),z);
                    control.Look=FaceDirection(eye,cut-eye.position,dt,166);
                }
                else
                {
                    var aim=task==Errand.Kiln?Workshop.Furnace:task==Errand.Counter?Workshop.Terminal:point+Vector3.forward*1.21f;
                    control.Look=FaceDirection(eye,aim-eye.position,dt,214);
                    if(!use)
                    {
                        var local=rig.transform.InverseTransformDirection(to.normalized);
                        control.Move=new Vector2(local.x,local.z)*Mathf.Clamp01(to.magnitude*1.67f);
                    }
                }
                rig.Navigate(control,account.TravelSpeed,true,account.JumpHeight,account.JetSeconds,false);
                travel+=Vector3.Distance(foot,rig.transform.position);
                RefreshDig(); WickFrame(); FindFrame(); GoldFrame();
                var input=new WorkshopPad.State {
                    Buttons=use?(ushort)WorkshopPad.Key.X:(ushort)0,
                    R=work?(byte)226:(byte)0,L=fan?(byte)231:(byte)0
                };
                gamepad.Sample(input,false,false);
                int bag=account.Inventory;
                Interact(gamepad.Action("Use"));
                ReadWorkKeys();
                if(task==Errand.Kiln && bag>0 && account.Inventory<bag)
                {
                    trips++; since=0; task=Errand.Approach;
                    if(trips==1) firstTime=seconds;
                    if(trips<=2)
                        yield return GalleryFrame(dir,"Abgabe-"+trips+".png",report);
                }
                if(prevSweep!=economy.Sweeps)
                {
                    if(rollClock-releasedAt<.2f) rolls++;
                    prevSweep=economy.Sweeps;
                    if(prevSweep==3) yield return GalleryFrame(dir,"Dritte-Bahn.png",report);
                }
                yield return null;
            }
            if(page!=Page.Shop || tutorialStep!=TutorialStep.Buy || account.Money<targetMoney || trips==0 ||
                simple && economy.Sweeps!=0 || !simple && (economy.Sweeps<2 || rolls==0))
                throw new InvalidDataException("Einkauf verfehlt. "+page+" / "+tutorialStep+" / "+Money(account.Money)+" / "+trips+" / "+rolls);
            yield return GalleryFrame(dir,"Erstes-Angebot.png",report);
            long previous=account.Money;
            yield return PadClick(canvasW*.5f+120,canvasH*.5f+114);
            if(account.ToolTier!=1 || account.Money!=previous-targetMoney)
                throw new InvalidDataException("Einkauf nicht bestätigt.");
            ExpectTutorial(TutorialStep.Wheel,Page.Game);
            if(page!=Page.Game || selected!=1 || !Save()) throw new InvalidDataException("Ausrüstung oder Speichern.");
            yield return new WaitForSeconds(.46f);
            yield return GalleryFrame(dir,"Erster-Kauf.png",report);
            if(economy.Extracted(0)!=economy.Delivered+account.Inventory ||
               !GameSave.Load(savePath).Game.Has(id,UpgradeId.Scraper)) throw new InvalidDataException("Einkaufsbilanz.");
            report.AppendLine("Einstieg ohne Intro- und Lesepausen, mit Figurenkollision, Laufweg, Handkontakten, Schmelzzeit und Kauf an der Werkbank.");
            report.AppendLine("Zum ersten Einwurf "+firstTime.ToString("0.00",WorkshopCulture)+" s, bis zum Angebot "+
                seconds.ToString("0.00",WorkshopCulture)+" s. Davon am Wachs "+workSeconds.ToString("0.00",WorkshopCulture)+" s, "+
                travel.ToString("0.0",WorkshopCulture)+" m, "+trips+" Lieferungen, "+economy.Sweeps+" Fächer, davon "+rolls+" Rollschnitte.");
            report.AppendLine(economy.Extracted(0)+" mWU abgebaut, "+economy.Delivered+" mWU geliefert. Handschaber für "+price+" gekauft und im Spielstand bestätigt.");
            long total=handWax;
            int minute=CollectBars(out var peak);
            if(total!=economy.Extracted(0) || handFans!=economy.Sweeps || handRolls!=rolls ||
                minute<=0 || minute>total || seconds<59 && minute!=total || peak<=0)
                throw new InvalidDataException("Schichtzettel abweichend: "+total+", "+minute+", "+handFans+", "+handRolls);
            SetPage(Page.Pause);
            double snapshot=savedAt;
            CountTime(61);
            if(CollectBars(out _)!=minute || System.Math.Abs(activeSeconds-seconds)>.1)
                throw new InvalidDataException("Schichtzettel zählt im Menü weiter.");
            yield return PadClick(canvasW-Mathf.Clamp(canvasW*.045f,36,88)-110,(canvasH-604)*.5f+574);
            if(page!=Page.Pause || savedAt<=snapshot || saveError || !GameSave.Load(savePath).Game.Has(id,UpgradeId.Scraper))
                throw new InvalidDataException("Speichern im Menü nicht bestätigt.");
            yield return GalleryFrame(dir,"Schichtzettel.png",report);
            SetPage(Page.Game); CountTime(61);
            if(CollectBars(out _)!=0 || handWax!=total) throw new InvalidDataException("Schichtstatistik läuft falsch weiter.");
            report.AppendLine("Schichtzettel mit "+handHits+" bestätigten Schnitten und "+minute+" mWU in der letzten Minute, Pause, manuelles Speichern und Ablaufen der Grafik geprüft.");
            gamepad.Clear();
            BeginToolWheel(true);AimToolWheel(ToolVector(1));ReleaseToolWheel(.51f);
            ExpectTutorial(TutorialStep.TryTool,Page.Game);
            report.AppendLine("Werkzeugrad nach dem Kauf geöffnet und Handschaber mit dem rechten Stick ausgewählt.");
        }
    }
}
