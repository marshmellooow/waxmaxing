using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        string ArcadeReceipt(string player)
        {
            var result=economy.CasinoLast(0);
            return result.Stake+"/"+result.Roll+"/"+result.Multiplier+"/"+economy.Get(player).Inventory+"/"+economy.CasinoVault(player);
        }

        IEnumerator ArcadePair(bool leader)
        {
            const int stake=12*Economy.Wu;
            if(leader)
            {
                string guest=peers.Keys.Single();
                int ownCargo=economy.Get(net.LocalPlayerId).Inventory;
                // A combined run can reach the arcade carrying the wax from the
                // preceding cast-blade test. Top up only the remainder of the stake.
                int missing=stake-economy.Get(guest).Inventory;
                if(missing<0) throw new InvalidDataException("Vorlast überschreitet den Einsatz.");
                if(missing>0) economy.CreditWax(guest,1,missing);
                SendState();
                yield return CrewWait(()=>CrewMark("casino-away"),"Gast versucht Ferneinsatz");
                long ticket=long.Parse(File.ReadAllText(Path.Combine(crewDirectory,"casino-away")));
                yield return CrewWait(()=>economy.Get(guest).LastAction>=ticket,"Ferndreh am Host");
                if(economy.Get(guest).Inventory!=stake || economy.CasinoLast(0).Stake!=0)
                    throw new InvalidDataException("Ferneinsatz angenommen.");
                CrewWrite("casino-near","ok");
                yield return CrewWait(()=>CrewMark("casino-spin"),"Einsatz an der Honigwalze");
                if(economy.Get(net.LocalPlayerId).Inventory!=ownCargo || economy.CasinoLast(0).Stake!=stake ||
                    ArcadeReceipt(guest)!=File.ReadAllText(Path.Combine(crewDirectory,"casino-spin")))
                    throw new InvalidDataException("Abweichende Abrechnung am Host.");
                var host=net.LocalPlayerId;
                var body=rig.GetComponent<CharacterController>();
                var startFeet=rig.transform.position;
                body.enabled=false;
                try
                {
                    RefreshFindSites();
                    rig.transform.position=findSites[2]+new Vector3(0,.1f,-.48f);
                    Send(Act.PocketPick,Token(2)); Send(Act.PocketUse);
                    if(economy.FindEffect(host)!=PocketWax.Bell || economy.FindRemaining(host)!=3)
                        throw new IOException("Glockenwachs beim Host nicht aktiviert.");
                    var seam=wickBeds[0]; seam.Settle();
                    rig.transform.position=seam.Root+new Vector3(0,.09f,-.32f);
                    // Install an exposed tuft as in a world where a previous worker cut it.
                    if(!economy.RevealWick(0)) throw new IOException("Prüfdocht ließ sich nicht freilegen.");
                    Send(Act.Wick,0);
                    if(economy.Wick(0).Phase!=WickPhase.Fork) throw new IOException("Docht wurde nicht entzündet.");
                }
                finally {rig.transform.position=startFeet;body.enabled=true;}
                if(!Save()) throw new IOException("Casino-Spielstand fehlgeschlagen.");
                CrewWrite("casino-saved",ArcadeReceipt(guest));
            }
            else
            {
                string guest=net.LocalPlayerId;
                yield return CrewWait(()=>economy.Get(guest).Inventory==stake,"Wachseinsatz");
                Send(Act.Casino,2);
                CrewWrite("casino-away",sequence.ToString());
                yield return CrewWait(()=>CrewMark("casino-near"),"Ferneinsatz abgewiesen");
                // The front edge of the deck keeps the trip clear of both loaded rail carts.
                yield return CrewWalk(new Vector3(21,.08f,-.80f));
                yield return CrewWalk(new Vector3(21,.08f,-4.38f));
                Send(Act.Casino,2);
                long ticket=sequence;
                yield return CrewWait(()=>economy.CasinoLast(0).Stake==stake,"Gastdreh abgerechnet");
                var before=ArcadeReceipt(guest);
                yield return new WaitForSecondsRealtime(WaxCasinoMachine.Duration+.2f);
                net.SendCommand(CommandBytes(Act.Casino,2,ticket));
                yield return new WaitForSecondsRealtime(.6f);
                if(ArcadeReceipt(guest)!=before) throw new IOException("Wachseinsatz doppelt abgebucht.");
                CrewWrite("casino-spin",before);
                yield return CrewWait(()=>CrewMark("casino-saved"),"Spielbank gespeichert");
                yield return CrewWait(()=>ArcadeCrewFinds(),"gemeinsamer brennender Docht und persönliche Pastille");
            }
        }
        bool ArcadeCrewFinds()
        {
            return economy.Wick(0).Phase>=WickPhase.Fork && economy.FindEffect(economy.HostId)==PocketWax.Bell &&
                economy.FindRemaining(economy.HostId)==3 && economy.FindEffect(net.LocalPlayerId)==PocketWax.Empty;
        }
    }
}
