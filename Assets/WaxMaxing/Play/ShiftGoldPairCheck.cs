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
        IEnumerator GoldPair(bool leader)
        {
            if(!GoldEnabled) throw new InvalidDataException("Koop-Wachssenke fehlt.");
            string local=net.LocalPlayerId;
            if(leader)
            {
                string guest=peers.Keys.Single();
                long ours=economy.Get(local).Money, theirs=economy.Get(guest).Money;
                CrewWrite("gold-open","1");
                yield return CrewWait(()=>economy.Sweeps==1,"Fächerschnitt des Gasts");
                if(economy.Picked(0)!=7 || economy.Stamps!=2 || economy.Get(local).Money-ours!=4*Economy.Coin ||
                    economy.Get(guest).Money-theirs!=4*Economy.Coin)
                    throw new InvalidDataException("Geteilter Auftragspreis für den Gastfächer.");
                yield return CrewWait(()=>economy.Get(guest).Die==MakerDie.Flywheel,"Gastprägung");
                // Set up the last three stamp thresholds and a half-full parcel.
                // The guest must build the remaining momentum using real cuts.
                foreach(int i in new[]{1,2,3,4,5}) economy.PickBlossoms(local,i,7);
                economy.CreditWax(guest,0,12000-economy.Get(guest).Inventory);
                SendState();
                yield return CrewWait(()=>CrewMark("gold-sent"),"Talpost vom Gast");
                int amount=int.Parse(File.ReadAllText(Path.Combine(crewDirectory,"gold-sent")));
                yield return CrewWait(()=>economy.Delivered==amount,"Talpostbeleg beim Host");
                if(economy.Get(guest).Inventory!=0 || economy.Get(guest).Momentum!=0)
                    throw new InvalidDataException("Fracht doppelt vorhanden.");
                CrewWrite("gold-received",economy.Delivered.ToString());
            }
            else
            {
                yield return CrewWait(()=>CrewMark("gold-open"),"Fächerstart");
                yield return CrewWalk(new Vector3(5,0,-.43f));
                yield return ChargeGuest(5);
                rig.Eye.transform.LookAt(flowers[1]); Send(Act.Fan,0);
                yield return CrewWait(()=>economy.Sweeps>0 && economy.Picked(0)==7,"Blütenreihe beim Gast");
                Send(Act.Die,(int)MakerDie.Flywheel);
                yield return CrewWait(()=>economy.Stamps>=5 && economy.Get(local).Inventory>=12000 &&
                    economy.Get(local).Die==MakerDie.Flywheel,"Gussbuch des Gasts");
                yield return CrewWalk(new Vector3(8.7f,0,-.43f));
                yield return ChargeGuest(8.7f);
                int bag=economy.Get(local).Inventory;
                Send(Act.Dispatch); long first=sequence;
                yield return CrewWait(()=>economy.Delivered==bag && economy.Get(local).Inventory==0 &&
                    economy.Get(local).Momentum==0,"Talpost des Gasts");
                net.SendCommand(CommandBytes(Act.Dispatch,0,first));
                yield return new WaitForSecondsRealtime(.42f);
                if(economy.Delivered!=bag) throw new InvalidDataException("Doppelversand beim Gast.");
                CrewWrite("gold-sent",bag.ToString());
                yield return CrewWait(()=>CrewMark("gold-received"),"Lieferschein");
            }
        }

        IEnumerator ChargeGuest(float x)
        {
            string local=net.LocalPlayerId;
            for(int i=0;i<60 && economy.Get(local).Momentum<100;i++)
            {
                var point=new Vector3(x+Mathf.Sin(i*.72f)*1.02f,-.02f,.27f+i*.006f);
                rig.Eye.transform.LookAt(point); Send(Act.Cut,0);
                yield return new WaitForSecondsRealtime(.139f);
            }
            if(economy.Get(local).Momentum<100)
                throw new InvalidDataException("Schwung des Koop-Gasts unvollständig. "+economy.Get(local).Momentum);
        }
    }
}
