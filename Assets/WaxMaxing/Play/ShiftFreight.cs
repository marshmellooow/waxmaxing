using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void TryDispatch(PlayerAccount account)
        {
            if(economy.Stamps<Economy.FreightStamps)
            { Say("Die Talpost öffnet nach dem fünften Stempel im Gussbuch."); return; }
            if(account.Inventory<account.Capacity/2)
            { Say("Fülle die Tasche für die Talpost mindestens zur Hälfte."); return; }
            if(account.Momentum<account.Postage)
            { Say("Die Talpost braucht "+account.Postage+" Schwung. Du kannst dein Wachs auch am Ofen abgeben."); return; }
            if(economy.DispatchAmount(account.Id)==0)
            { Say("Im Ofen ist zu wenig Platz. Deine Ladung und dein Schwung bleiben erhalten."); return; }
            rig.CancelWork(); toggled=false;
            Send(Act.Dispatch);
        }

        void DispatchFeedback(bool local,int amount,Vector3 at,bool press=false)
        {
            if(amount==0)
            {
                if(local) Say(press?"Das Pad konnte nicht geleert werden. Dein Schwung bleibt erhalten.":
                    "Die Talpost konnte die Ladung nicht übernehmen.");
                return;
            }
            if(local)
            {
                localBand=0;
                Record(press?"Padpost":"Talpost",amount); sound.Cue("post");
                Say((press?"Padpost":"Talpost")+"  ·  "+Wu(amount)+" WU im Ofen.");
            }
            if(!garden || Application.isBatchMode || StillWax) return;
            var forward=local?rig.transform.forward:(Workshop.Furnace-at).normalized;
            var from=press?at+Vector3.up*.99f:at+Vector3.up*1.35f+forward*1.81f-Vector3.Cross(Vector3.up,forward)*.57f;
            garden.SendPackage(from,Workshop.Furnace+Vector3.up*1.35f);
        }
    }

    // Visual delivery follows the host receipt. It cannot change a queue or reward.
    internal sealed class MailParcel
    {
        readonly Transform root,left,right;
        readonly Vector3 begin,end;
        readonly float time,span,height;
        public MailParcel(Transform parent,Vector3 from,Vector3 to)
        {
            root=WorkerToolModels.Scenery("ParcelShip",parent).transform;
            root.name="Expressfahrt";
            root.position=begin=from;
            end=to;
            var crate=WorkerToolModels.Scenery("OakChest",root).transform;
            crate.localPosition=new Vector3(.7f,-7.76f,0);
            crate.localScale=Vector3.one*3.71f;
            left=WorkerToolModels.Scenery("ParcelRotor",root).transform;
            right=WorkerToolModels.Scenery("ParcelRotor",root).transform;
            left.localPosition=new Vector3(-2.075f,-4.57f,-2.35f);
            right.localPosition=new Vector3(-2.075f,-4.57f,2.35f);
            time=Time.time;
            float distance=Vector3.Distance(from,to);
            span=Mathf.Clamp(1.34f+distance*.029f,1.53f,4.35f);
            height=Mathf.Clamp(distance*.57f,2.43f,13.2f);
            if(distance>.003f) root.right=(end-begin).normalized;
            Step();
        }
        public bool Step()
        {
            float age=Time.time-time,t=age/span;
            if(t>=1)
            {
                UnityEngine.Object.Destroy(root.gameObject);
                return false;
            }
            float q=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.155f)/.845f));
            var pos=Vector3.Lerp(begin,end,q);
            pos.y+=Mathf.Sin(Mathf.PI*q)*height+Mathf.Sin(Mathf.PI*t)*1.13f;
            root.position=pos;
            root.localScale=Vector3.one*(.049f*Mathf.SmoothStep(0,1,Mathf.Min(1,age*5))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(.82f,1,t)));
            left.localRotation=Quaternion.Euler(age*997,0,0);
            right.localRotation=Quaternion.Euler(age*-997,0,0);
            return true;
        }
    }
}
