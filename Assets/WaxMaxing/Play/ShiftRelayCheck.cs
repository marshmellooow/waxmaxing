using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.Network;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Opt-in check only. Four independent UGS identities, one game process and one scene.
        IEnumerator RelayCheck()
        {
            Application.targetFrameRate=30;
            var test=RunRelayCheck();
            while(!test.IsCompleted) yield return null;
            if(test.IsFaulted) Debug.LogException(test.Exception.GetBaseException());
            yield return new WaitForSecondsRealtime(.45f);
            Application.Quit(test.Status==TaskStatus.RanToCompletion?0:8);
        }

        static async Task AwaitRelay(Func<bool> done,string operation,WireGuest guest=null,int timeout=35)
        {
            double limit=Time.realtimeSinceStartupAsDouble+timeout;
            while(!done())
            {
                if(guest?.Error!=null) throw guest.Error;
                if(Time.realtimeSinceStartupAsDouble>=limit) throw new TimeoutException(operation);
                await Task.Yield();
            }
            if(guest?.Error!=null) throw guest.Error;
        }

        // Send the eight real 17-byte appearance frames through the same
        // four seats twice. Unreliable updates may be lost, so repeat until
        // the host and both other guests have seen each change of outfit.
        async Task CheckCrewStyles(WireGuest[] guests)
        {
            var original=localLook;
            var looks=new WorkerLook[4];
            var equipment=new int[4];
            try
            {
                for(int pass=0;pass<2;pass++)
                {
                    for(int i=0;i<4;i++)
                    {
                        int n=pass*4+i;
                        looks[i]=WorkerLook.Original(n,n);
                        equipment[i]=i==0?selected:(i+pass)%2==0?3:0;
                    }
                    localLook=looks[0];
                    double next=0;
                    await AwaitRelay(()=>
                    {
                        double clock=Time.realtimeSinceStartupAsDouble;
                        if(clock>=next)
                        {
                            next=clock+.145;
                            nextLookPresence=0;
                            net.SendPresence(PoseBytes());
                            for(int j=0;j<3;j++) guests[j].ShowLook(looks[j+1],equipment[j+1]);
                        }
                        for(int i=0;i<3;i++)
                        {
                            var g=guests[i];
                            if(g.Error!=null) throw g.Error;
                            if(!peers.TryGetValue(g.Id,out var v) || !v.Model || !v.Look.Equals(looks[i+1]) ||
                                v.Stride.Hands.Pose!=equipment[i+1] ||
                                !g.Sees(net.LocalPlayerId,looks[0],equipment[0])) return false;
                            for(int j=0;j<3;j++)
                                if(j!=i && !g.Sees(guests[j].Id,looks[j+1],equipment[j+1])) return false;
                        }
                        return true;
                    },"Figur und Griff an allen Plätzen "+pass,null,12);
                }
            }
            finally {localLook=original;nextLookPresence=0;}
        }

        async Task CheckFurnacePurchase(WireGuest guest)
        {
            string host=net.LocalPlayerId;
            const UpgradeId second=UpgradeId.FurnaceSpeed2;
            VerifyShift(economy.TotalExtracted==4400*Economy.Wu && economy.Phase==1 &&
                economy.PurchaseStatus(host,second)==PurchaseState.Ready &&
                guest.Book.PurchaseStatus(guest.Id,second)==PurchaseState.Suggest,"Freigabe beim letzten Schnitt");
            long before=economy.WorkshopMoney;
            guest.Issue(Act.Learn,Workshop.Furnace,0,true,(int)second);
            await AwaitRelay(()=>economy.Get(guest.Id).LastAction==guest.CommandNo,"Werkstattrechte",guest);
            guest.Issue(Act.Suggest,Workshop.Furnace,0,true,(int)second);
            await AwaitRelay(()=>guest.Suggested==second,"Vorschlag nach der Freigabe",guest);
            VerifyShift(economy.WorkshopMoney==before && !economy.Has(host,second),"Gastvorschlag ist kein Kauf");
            var buy=CommandBytes(Act.Learn,(int)second,++sequence);
            HandleCommand(host,buy); HandleCommand(host,buy);
            await AwaitRelay(()=>guest.Book.Has(guest.Id,second),"Gemeinsamer Kauf",guest);
            VerifyShift(economy.WorkshopMoney==before-430*Economy.Coin &&
                guest.Book.WorkshopMoney==economy.WorkshopMoney && guest.Book.FurnaceRate==8000 &&
                economy.FurnaceRate==8000 && GameSave.Load(savePath).Game.Has(host,second),
                "Gemeinsame Zahlung und gespeichertes Ofentempo");
            Debug.Log("WAX_RELAY_FURNACE players=2 blocked=2050 ready=4400 suggested=True paid=430 rate=8000");

            // Continue the same session through research 3 for the fleet test.
            // Leave the host's first cut in the bag for late joins and reconnect.
            BenchWax(economy,guest.Id,380*Economy.Wu,1);
            BenchWax(economy,guest.Id,14220*Economy.Wu,2);
            VerifyShift(economy.Phase==3 && economy.Buy(host,UpgradeId.Lighter) &&
                economy.Buy(host,UpgradeId.HotTool) && economy.Buy(host,UpgradeId.Flame),"Ausbau für den Fuhrpark");
            SendState();
        }

        async Task CheckRelayWick(WireGuest[] crew)
        {
            // Start the two test visitors standing at the fork. The real commands
            // still travel over Relay, including their packed eye angles and IDs.
            const int siteIndex=0;
            var path=wickBeds[siteIndex];
            path.Settle();
            VerifyShift(economy.RevealWick(siteIndex) && economy.LightWick(economy.HostId,siteIndex),"Testdocht für die Gruppe");
            var standing=path.Knot+Vector3.up*.03f;
            for(int j=0;j<2;j++)
            {
                var visitor=peers[crew[j].Id];
                visitor.Feet=crew[j].Feet=standing;
                visitor.GroundHeight=visitor.CoastY=standing.y;
                visitor.AirSince=visitor.FallSpeed=0; visitor.LastGroundAt=Time.unscaledTime;
            }
            SendState();
            await AwaitRelay(()=>crew.All(g=>g.Book.Wick(siteIndex).Phase==WickPhase.Fork),"Gemeinsame Dochtgabel",crew[0]);
            var first=crew[0];var second=crew[1];
            first.Issue(Act.Wick,WickRing(path,true),0,true,3*Economy.WickCount+siteIndex);
            await AwaitRelay(()=>crew.All(g=>g.Book.Wick(siteIndex).Long),"Gast wählt den Doppelring",first);
            second.Issue(Act.Wick,WickRing(path,false),0,true,2*Economy.WickCount+siteIndex);
            await AwaitRelay(()=>economy.Get(second.Id).LastAction==second.CommandNo,"Späte Wahl am Docht",second);
            VerifyShift(economy.Wick(siteIndex).Long,"Späte Wahl hat das Ziel überschrieben");
            TickWicks(Economy.LongWickTime);
            SendState();
            await AwaitRelay(()=>crew.All(g=>g.Book.Wick(siteIndex).Honey==Economy.LongWickYield),"Gleicher Honigwachsertrag",first);
            for(int j=0;j<2;j++)
            {
                var person=crew[j];
                person.Issue(Act.Recall,Workshop.Furnace,0);
                await AwaitRelay(()=>economy.Get(person.Id).LastAction==person.CommandNo,"Vom Docht zurück zur Werkstatt",person);
            }
            Debug.Log("WAX_RELAY_WICK players=4 guestChoice=18 lateChoiceIgnored=True sameYield=True");
        }

        async Task CheckRelayJump(WireGuest guest,bool onShift=false)
        {
            var visitor=peers[guest.Id];
            long before=economy.Plan.Output;
            int corrections=guest.Corrections;
            float peak=0,velocity=Mathf.Sqrt(2*WorkerRig.Gravity*economy.Get(guest.Id).JumpHeight);
            double start=Time.realtimeSinceStartupAsDouble,sendAt=0;
            int sent=0;
            while(true)
            {
                if(guest.Error!=null) throw guest.Error;
                float t=(float)(Time.realtimeSinceStartupAsDouble-start);
                if(t>2.2f) break;
                if(t>=sendAt)
                {
                    float h=Mathf.Max(0,t*velocity-.5f*WorkerRig.Gravity*t*t);
                    // Walking helpers look along the direction of travel. A
                    // vertical jump keeps the player's view level, not at ±90°.
                    guest.Feet=Workshop.Spawn+Vector3.up*h;
                    guest.ShowLook(guest.Look,0);
                    sendAt=t+.045f; sent++;
                }
                peak=Mathf.Max(peak,visitor.Feet.y-Workshop.Spawn.y);
                await Task.Yield();
            }
            await AwaitRelay(()=>visitor.Model && (visitor.Feet-Workshop.Spawn).sqrMagnitude<.002f,"Landung des Gasts",guest);
            VerifyShift(peak>.72f && corrections==guest.Corrections,"Relay-Sprung · Höhe "+peak+
                " m, gesendet "+sent+", letzte Pose "+visitor.PoseNumber+", Korrekturen "+(guest.Corrections-corrections));
            if(onShift)
            {
                await AwaitRelay(()=>guest.Book.Plan.Output>before,"Abbau während des Sprungs",guest);
                VerifyShift(net.PlayerIds.Count==4 && economy.Plan.Status==PlanStatus.Working,"Vier aktive Plätze beim Sprung");
            }
            Debug.Log("WAX_RELAY_JUMP samples="+sent+" peakCm="+Mathf.RoundToInt(peak*100)+" corrections=0 players="+
                net.PlayerIds.Count+" mining="+onShift);
        }

        async Task RunRelayCheck()
        {
            WireGuest guest=null;
            var extra=new WireGuest[2];
            try
            {
                VerifyShift(!string.IsNullOrEmpty(Application.cloudProjectId),"Kein Cloud-Projekt im Build");
                VerifyShift(CoopSession.NormalizeCode(" ab-c 123\n")=="ABC123"
                    && CoopSession.NormalizeCode("https://test.invalid")=="" && CoopSession.NormalizeCode("")=="","Codeeingabe");
                net.UseRelayTestProfile("WaxTestHost",false);
                Connect(true,true);
                await AwaitRelay(()=>!connectionStarting,"Hoststart",null,60);
                VerifyShift(playing && owner && net.IsHost && net.RelayBound && page==Page.Pause,
                    "Relay-Host nicht bereit. "+notice);
                string code=net.JoinCode;
                VerifyShift(CoopSession.NormalizeCode(code)==code && code.Length>=5,"Kein gültiger Code");
                Debug.Log("WAX_RELAY_HOST dtls=bound codeLength="+code.Length);
                VerifyShift(economy.IssueTestTool(UpgradeId.Shovel),"Werkzeug für Relay-Prüfung");
                guest=new WireGuest(1,profile);
                var peer=guest.Link;
                peer.UseRelayTestProfile("WaxTestGuest",true);
                VerifyShift(await peer.JoinRelayAsync(" "+code.ToLowerInvariant()+" "),"Beitritt. "+guest.Status);
                await AwaitRelay(()=>guest.Snaps==1 && peer.IsConnected && net.PlayerIds.Count==2,"Erstübertragung",guest);
                VerifyShift(peer.RelayBound && peer.HostPlayerId==net.LocalPlayerId && peer.LocalPlayerId!=net.LocalPlayerId
                    && guest.World.Capture().SequenceEqual(field.Capture()),"Revier nach Erstbeitritt");
                Debug.Log("WAX_RELAY_JOIN dtls=bound players="+peer.PlayerIds.Count+" worldBytes="+field.Capture().Length);
                guest.Issue(Act.Recall,Workshop.Furnace,0,true);
                await AwaitRelay(()=>economy.Get(guest.Id).LastAction==guest.CommandNo,"Gastbefehl",guest);
                await CheckRelayJump(guest);
                PrepareCrewFurnace(economy,guest.Id);
                SendState();
                await AwaitRelay(()=>guest.Book.Has(guest.Id,UpgradeId.FurnaceSpeed1),"Ofentempo I beim Gast",guest);
                var plan=ShopCatalog.Find(UpgradeId.FurnaceSpeed2);
                VerifyShift(guest.Book.WorkshopMoney==516*Economy.Coin && guest.Book.MissingBlueprintWu(plan)==2050 &&
                    guest.Book.PurchaseStatus(guest.Id,plan.Id)==PurchaseState.Blueprint &&
                    economy.PurchaseStatus(net.LocalPlayerId,plan.Id)==PurchaseState.Blueprint,
                    "Gemeinsame Sperre vor der Freigabe");
                rig.Eye.transform.LookAt(new Vector3(3f,0,.65f));
                Equip(0);
                var command=CommandBytes(Act.Cut,0,++sequence);
                // This profile has Feinschliff I. Its fractional cut budget
                // alternates with the ticket number, even for the hand blade.
                int handWax=economy.Get(net.LocalPlayerId).EdgeBudget(0,sequence);
                BenchWax(economy,guest.Id,2050*Economy.Wu-handWax);
                HandleCommand(net.LocalPlayerId,command);
                HandleCommand(net.LocalPlayerId,command);
                VerifyShift(handWax>0 && field.Revision==1 && economy.Get(net.LocalPlayerId).Inventory==handWax,
                    "Lokaler Schnitt wurde nicht genau einmal gebucht");
                SendState();
                await AwaitRelay(()=>guest.World.Revision==1 && guest.Book.Get(net.LocalPlayerId).Inventory==handWax &&
                    guest.Book.Get(guest.Id).LastAction==guest.CommandNo,"Wachsschnitt und Konten",guest);
                VerifyShift(guest.World.Capture().SequenceEqual(field.Capture()) && field.Revision==1,"Schnitt doppelt angewandt");
                Debug.Log("WAX_RELAY_SYNC revision=1 duplicateSafe=True hostInventory="+handWax);
                await CheckFurnacePurchase(guest);
                // Add data-only guests one at a time. Exercise late join and the four-seat limit
                // without creating more windows, simulations or graphics devices.
                for(int i=0;i<extra.Length;i++)
                {
                    var late=extra[i]=new WireGuest(i+2,profile);
                    late.Link.UseRelayTestProfile("WaxTestLate"+i,true);
                    VerifyShift(await late.Link.JoinRelayAsync(code),"Spätbeitritt. "+late.Status);
                    await AwaitRelay(()=>late.Snaps==1 && late.Link.IsConnected && late.Link.PlayerIds.Count==i+3,
                        "Nachgeladener Spielstand",late);
                    VerifyShift(late.Link.RelayBound && late.World.Capture().SequenceEqual(field.Capture()),
                        "Spielstand beim Spätbeitritt");
                    late.Issue(Act.Recall,Workshop.Furnace,0,true);
                    await AwaitRelay(()=>economy.Get(late.Id).LastAction==late.CommandNo,"Gastaktion",late);
                }
                SendState();
                await AwaitRelay(()=>peer.PlayerIds.Count==4 && extra.All(g=>g.Link.PlayerIds.Count==4 &&
                    g.Book.Get(net.LocalPlayerId).Inventory==handWax && g.Book.Get(g.Id).LastAction==g.CommandNo),
                    "Vier Konten",guest);
                VerifyShift(net.PlayerIds.Distinct().Count()==4,"Doppelte Identität");
                Debug.Log("WAX_RELAY_FOUR players=4 dtls=4 lateJoin=2");
                await CheckCrewStyles(new[]{guest,extra[0],extra[1]});
                Debug.Log("WAX_RELAY_CAST players=4 looks=8 grips=True");
                await CheckRelayWick(new[]{guest,extra[0],extra[1]});
                guest.Motor(MotorCommand.Make(MotorAction.Commission));
                await AwaitRelay(()=>guest.Book.MotorPool,"Aktivierung der gemeinsamen Flotte",guest);
                guest.Motor(MotorCommand.Make(MotorAction.TakeWheel));
                await AwaitRelay(()=>guest.Book.Driving(guest.Id)==0,"Fahrzeugübernahme",guest);
                guest.Motor(MotorCommand.Make(MotorAction.GoldLine,0,1));
                await AwaitRelay(()=>economy.Motor(0).GateMs>0 && guest.Book.Motor(0).GateMs>0 &&
                    extra.All(g=>g.Book.Motor(0).GateMs>0 && g.Book.Motor(0).GateX==economy.Motor(0).GateX &&
                        g.Book.Motor(0).GateZ==economy.Motor(0).GateZ),"Goldspur des Gasts",guest);
                guest.Motor(MotorCommand.Stick(0,100,10,false,false));
                await AwaitRelay(()=>guest.Book.MotorWax>0 && extra.All(g=>g.Book.MotorWax>0),"Fahrspur über Relay",guest);
                guest.Motor(MotorCommand.Make(MotorAction.LetGo));
                await AwaitRelay(()=>economy.Driving(guest.Id)<0 && guest.World.Revision==field.Revision &&
                    extra.All(g=>g.World.Revision==field.Revision && g.Book.MotorWax==economy.MotorWax),"Flottenabgleich",guest);
                VerifyShift(guest.World.Capture().SequenceEqual(field.Capture()) &&
                    extra.All(g=>g.World.Capture().SequenceEqual(field.Capture())),"Abweichende Fahrspur im Online-Koop");
                Debug.Log("WAX_RELAY_MOTOR players=4 equal=True goldLine=True wax="+economy.MotorWax);
                MotorSend(MotorAction.Plan,0,ExtractionPlan.Order(ExtractionPlan.LaunchSite,7));
                await AwaitRelay(()=>guest.Book.Plan.Output>0 && extra.All(g=>g.Book.Plan.Output>0),
                    "Gemeinsamer Abbauplan",guest);
                long withdrawn=guest.Motor(MotorCommand.Make(MotorAction.Plan));
                await AwaitRelay(()=>economy.Get(guest.Id).LastAction==withdrawn,"Fremder Planstopp",guest);
                VerifyShift(economy.Plan.Status==PlanStatus.Working,"Gast darf den Plan nicht abbrechen");
                await CheckRelayJump(extra[0],true);
                long checkpoint=economy.Plan.Output;
                peer.Close();
                await AwaitRelay(()=>!peer.IsBusy && net.PlayerIds.Count==3 && !economy.IsOnline(guest.Id),"Abmeldung",guest);
                await Task.Delay(2300);
                VerifyShift(await peer.JoinRelayAsync(code),"Erneuter Beitritt. "+guest.Status);
                await AwaitRelay(()=>peer.IsConnected && guest.Snaps==2 && net.PlayerIds.Count==4,"Wiedereintritt",guest);
                await AwaitRelay(()=>guest.Book.Plan.Output>checkpoint && guest.Book.Plan.Assigned(0) && guest.Book.Plan.Assigned(1),
                    "Arbeitsfortschritt beim Wiedereintritt",guest);
                MotorSend(MotorAction.PlanPause,0,1);
                await AwaitRelay(()=>economy.Plan.Status==PlanStatus.Paused && guest.Book.Plan.Status==PlanStatus.Paused &&
                    guest.World.Revision==field.Revision && guest.Book.Plan.Output==economy.Plan.Output &&
                    extra.All(g=>g.World.Revision==field.Revision && g.Book.Plan.Output==economy.Plan.Output),
                    "Auftragsstand nach der Pause",guest);
                VerifyShift(guest.World.Capture().SequenceEqual(field.Capture()) &&
                    guest.Book.Get(net.LocalPlayerId).Inventory==handWax && guest.Book.MotorWax==economy.MotorWax &&
                    guest.Book.MotorWax>0 && Save(),"Stand nach Wiedereintritt");
                var saved=GameSave.Load(savePath);
                VerifyShift(saved.World.SequenceEqual(field.Capture()) && saved.Game.Plan.Status==PlanStatus.Paused &&
                    saved.Game.Has(guest.Id,UpgradeId.FurnaceSpeed2) && guest.Book.Has(guest.Id,UpgradeId.FurnaceSpeed2) &&
                    extra.All(g=>g.Book.Has(g.Id,UpgradeId.FurnaceSpeed2)) &&
                    saved.Game.Plan.WithSalvage && saved.Game.Plan.Includes(2) && guest.Book.Plan.WithSalvage &&
                    extra.All(g=>g.Book.Plan.WithSalvage && g.Book.Plan.Includes(2)) &&
                    saved.Game.Plan.Output==economy.Plan.Output && saved.Game.Plan.Output>checkpoint &&
                    extra.All(g=>g.World.Capture().SequenceEqual(saved.World)),"Lokale Sicherung");
                VerifyShift(field.LayoutSeed!=0 && saved.Game.ExpeditionSeed==field.LayoutSeed &&
                    guest.Book.Landing.Equals(digSite.Landing) && guest.World.LayoutSeed==field.LayoutSeed &&
                    extra.All(g=>g.Book.Landing.Equals(digSite.Landing) && g.World.LayoutSeed==field.LayoutSeed),
                    "Ein gemeinsamer Fundort nach dem Wiedereinstieg");
                Debug.Log("WAX_RELAY_BAY players=4 seed="+field.LayoutSeed+" x="+economy.Landing.Left+" z="+economy.Landing.Near);
                Debug.Log("WAX_RELAY_PLAN players=4 hostOnly=True rejoined=True saved=True site=True wax="+saved.Game.Plan.Output);
                VerifyShift(net.PayloadBytesSaved>0,"Komprimierte Werkstattdaten über Relay");
                Debug.Log("WAX_RELAY_PACK savedPayloadBytes="+net.PayloadBytesSaved);
                long sent=net.BytesSent,received=net.BytesReceived;
                EndSession();
                await AwaitRelay(()=>!peer.IsBusy && !net.IsBusy && extra.All(g=>!g.Link.IsBusy),"Host beendet Sitzung",guest,45);
                VerifyShift(net.JoinCode==null && peer.JoinCode==null && !networked,"Code nach Ende");
                Debug.Log("WAX_RELAY_CLOSED guests=3");

                // Reverse roles to cover Shift.Connect(false,true), the actual guest world
                // restore, a command from this player, and the isolated host save.
                var remoteWorld=WaxField.Restore(saved.World);
                var reverseBook=new Economy(peer.LocalPlayerId,Stage,remoteWorld.LayoutSeed);
                bool heard=false;
                peer.PlayerJoined+=id=>reverseBook.Join(id);
                peer.Configure(profile,()=>EncodeSnapshot(remoteWorld,reverseBook,Array.Empty<string>(),
                    new GoldCurl[curls.Length]),null,null,(id,packet)=>{
                    if(id==net.LocalPlayerId && packet.Length==28 && packet[0]==(byte)Act.Recall) heard=true;
                });
                VerifyShift(await peer.HostRelayAsync(),"Rollenwechsel. "+guest.Status);
                address=peer.JoinCode;
                SetPage(Page.Lobby);
                Connect(false,true);
                await AwaitRelay(()=>playing || page==Page.Lobby,"Gast lädt",null,55);
                VerifyShift(playing && !owner && net.RelayBound && net.IsConnected &&
                    field.Capture().SequenceEqual(saved.World),"Gast-Revier. "+notice);
                Send(Act.Recall);
                await AwaitRelay(()=>heard,"Gastbefehl nach Rollenwechsel",null,10);
                EndSession();
                await AwaitRelay(()=>!net.IsBusy && peer.PlayerIds.Count==1,"Gast verlässt Schicht");
                peer.Close();
                await AwaitRelay(()=>!peer.IsBusy,"Zweiter Host beendet Schicht");
                VerifyShift(GameSave.Load(savePath).Game.HostId==net.LocalPlayerId,"Gaststand überschreibt Host");
                Debug.Log("WAX_RELAY_REVERSE guestFlow=True localSaveIntact=True");
                await Task.Delay(2000);
                address=code;
                SetPage(Page.Lobby);
                Connect(false,true);
                await AwaitRelay(()=>!connectionStarting && (playing || page==Page.Lobby),"Abgelaufener Code",null,55);
                VerifyShift(!playing && !networked && page==Page.Lobby && !net.IsBusy &&
                    !string.IsNullOrEmpty(notice),"Abgelaufener Code blockiert Rückkehr ins Menü.");
                Debug.Log("WAX_RELAY_EXPIRED returnedToLobby=True");
                VerifyShift(net.HostDirect(TestPort(),true),"LAN nach Relay");
                await AwaitRelay(()=>net.IsConnected,"LAN-Neustart",null,8);
                VerifyShift(!net.RelayBound,"LAN nutzt noch Relay");
                net.Close();
                Debug.Log("WAX_RELAY_PASS reconnect=True saved=True hostClosed=True lanAfterRelay=True sent="+sent+" received="+received);
            }
            finally
            {
                foreach(var g in extra) if(g!=null && g.Link) { g.Link.Close(); Destroy(g.Link.gameObject); }
                if(guest!=null && guest.Link) { guest.Link.Close(); Destroy(guest.Link.gameObject); }
                if(playing || networked) EndSession(); else net.Close();
            }
        }
    }
}
