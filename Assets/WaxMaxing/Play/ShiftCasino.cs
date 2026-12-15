using System;
using System.Security.Cryptography;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        readonly WaxCasinoMachine[] casinoMachines=new WaxCasinoMachine[2];
        readonly float[] casinoReadyAt=new float[2];
        int casinoCabinet,casinoChoice;
        bool casinoViewing,casinoWasArmed,casinoHasFeedback;
        Transform casinoHand;
        Vector3 casinoEyeBefore;
        Quaternion casinoLookBefore;
        float casinoFovBefore,casinoRequested=-100,casinoRevealAt;
        string casinoMessage;
        GUIStyle casinoFine;

        void BindCasino()
        {
            if(Stage<6 || !site || economy==null) return;
            if(page==Page.Casino) SetPage(Page.Game);
            for(int i=0;i<casinoMachines.Length;i++)
            {
                if(!casinoMachines[i])
                {
                    var go=new GameObject(WaxCasinoMachine.Names[i]);go.transform.SetParent(site.transform,false);
                    casinoMachines[i]=go.AddComponent<WaxCasinoMachine>();
                    casinoMachines[i].Build(site,i);
                }
                var receipt=economy.CasinoLast(i);
                casinoMachines[i].Settle(receipt.Stake>0?receipt.Roll:(i==0?36:0));
                casinoReadyAt[i]=0;
            }
            casinoRequested=-100;casinoHasFeedback=false;
        }
        bool CasinoReach(Vector3 feet,int i)
        {
            var delta=feet+Vector3.up*.9f-(WaxCasinoMachine.Place(i)+new Vector3(0,.9f,.56f));
            return delta.sqrMagnitude<2.2f*2.2f && feet.z>WaxCasinoMachine.Place(i).z+.26f;
        }
        bool CasinoUse(Vector3 feet,bool use)
        {
            if(Stage<6 || economy==null || !casinoMachines[0] || page!=Page.Game) return false;
            int i=Mathf.Abs(feet.x-WaxCasinoMachine.Place(0).x)<Mathf.Abs(feet.x-WaxCasinoMachine.Place(1).x)?0:1;
            if(!CasinoReach(feet,i)) return false;
            context=WaxCasinoMachine.Names[i]+" bedienen";
            if(use)
            {
                casinoCabinet=i;casinoChoice=0;casinoRequested=-100;casinoHasFeedback=false;
                var eye=rig.Eye;casinoEyeBefore=eye.transform.localPosition;casinoLookBefore=eye.transform.localRotation;
                casinoFovBefore=eye.fieldOfView;casinoHand=eye.transform.Find("Werkzeughand");
                casinoWasArmed=casinoHand && casinoHand.gameObject.activeSelf;
                if(casinoHand) casinoHand.gameObject.SetActive(false);
                casinoViewing=true;SetPage(Page.Casino);PoseCasinoCamera();
            }
            return true;
        }
        void PoseCasinoCamera()
        {
            if(!casinoViewing || !rig || !rig.Eye) return;
            var eye=rig.Eye;var place=WaxCasinoMachine.Place(casinoCabinet);
            float side=.45f*Mathf.Clamp(eye.aspect,1.1f,2.4f);
            var look=place+new Vector3(side,1.36f,.24f);
            var position=place+new Vector3(side+.12f,1.69f,3.45f);
            eye.transform.SetPositionAndRotation(position,Quaternion.LookRotation(look-position,Vector3.up));
            eye.fieldOfView=48;
        }
        void LeaveCasino()
        {
            if(!casinoViewing) return;
            casinoViewing=false;
            if(rig && rig.Eye)
            {
                rig.Eye.transform.SetLocalPositionAndRotation(casinoEyeBefore,casinoLookBefore);rig.Eye.fieldOfView=casinoFovBefore;
            }
            if(casinoHand) casinoHand.gameObject.SetActive(casinoWasArmed);
        }
        static int DrawCasinoRoll(int machine)
        {
            var bytes=new byte[1];
            using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes[0]&(machine==0?63:7);
        }
        void CasinoCommand(string id,int arg,Vector3 feet)
        {
            if(Stage<6 || !owner || arg<0 || arg>=8 || economy==null || !economy.IsOnline(id)) return;
            int machine=arg/4,choice=arg%4;
            if(!CasinoReach(feet,machine) || Time.unscaledTime<casinoReadyAt[machine]) return;
            bool withdraw=choice==3;
            if(withdraw && (economy.CasinoVault(id)==0 || economy.Free(id)==0) ||
               !withdraw && economy.Get(id).Inventory==0) return;
            var prior=economy.Encode();
            int roll=withdraw?64:DrawCasinoRoll(machine);
            bool booked=withdraw?economy.WithdrawCasino(id)>0:economy.CasinoWager(id,machine,choice,roll);
            if(!booked) return;
            if(!Save()) {economy=Economy.Decode(prior);return;}
            SendState();BroadcastEvent(id,Act.Casino,machine*128+roll,WaxCasinoMachine.Place(machine)+Vector3.up*1.2f);
        }
        void CasinoEvent(string id,int amount,Vector3 at)
        {
            int machine=amount/128,roll=amount%128;
            if(amount<0 || machine>=casinoMachines.Length) return;
            bool local=id==net.LocalPlayerId;
            if(roll==64)
            {
                if(local) {casinoRequested=-100;casinoHasFeedback=true;casinoRevealAt=0;casinoMessage="Wachs aus dem Fach eingepackt.";if(!Application.isBatchMode) sound.Cue("coin");}
                return;
            }
            int multiplier=Economy.CasinoMultiplier(machine,roll);
            if(multiplier<0) return;
            var receipt=economy.CasinoLast(machine);
            float now=Time.unscaledTime;
            if(casinoMachines[machine]) casinoMachines[machine].StartSpin(roll,StillWax);
            casinoReadyAt[machine]=now+WaxCasinoMachine.Duration;
            if(page==Page.Casino && casinoCabinet==machine)
            {
                casinoHasFeedback=true;casinoRequested=-100;casinoRevealAt=now+2.03f;
                casinoMessage=(local?"":"Mitspieler · ")+(multiplier==0?"Leer ausgegangen":multiplier==1?"Einsatz zurück":
                    multiplier+"-facher Guss")+"  ·  "+CasinoWu((long)receipt.Stake*multiplier)+" WU";
            }
        }
        static string CasinoWu(long amount)=>((decimal)amount/Economy.Wu).ToString("#,0.###",WorkshopCulture);
        void RequestCasinoPlay(int choice)
        {
            if(page!=Page.Casino || casinoCabinet<0 || casinoCabinet>1 || choice<0 || choice>3 ||
                Time.unscaledTime<casinoReadyAt[casinoCabinet] || Time.unscaledTime-casinoRequested<1.3f) return;
            casinoRequested=Time.unscaledTime;
            Send(Act.Casino,casinoCabinet*4+choice);
        }
        void DrawCasino()
        {
            if(economy==null) return;
            if(casinoFine==null) casinoFine=new GUIStyle(small){wordWrap=true,alignment=TextAnchor.UpperLeft};
            float x=20,w=304,h=494,y=(canvasH-h)*.5f;
            int i=casinoCabinet;
            var player=economy.Get(net.LocalPlayerId);
            var reserve=economy.CasinoVault(net.LocalPlayerId);
            int wager=Economy.CasinoStake(player.Inventory,casinoChoice);
            bool active=Time.unscaledTime<casinoReadyAt[i],waiting=Time.unscaledTime-casinoRequested<1.3f;
            WaxInterface.Panel(new Rect(x,y,w,h),true);
            WaxInterface.Seal(new Rect(x+16,y+18,43,43),i==0?"wax":"gear");
            Write(x+67,y+12,w-84,24,"DIE GLÜCKSGIESSEREI",caption);
            Write(x+65,y+29,w-82,40,WaxCasinoMachine.Names[i],heading);
            WaxInterface.Rule(new Rect(x+16,y+79,w-32,2));
            Write(x+17,y+94,w-35,22,"DEIN RUCKSACK",caption);
            Write(x+17,y+114,w-35,29,CasinoWu(player.Inventory)+" WU Wachs",hudTitle);
            bool before=GUI.enabled;GUI.enabled=before && !active && !waiting;
            for(int k=0;k<3;k++)
            {
                if(Button(x+15+k*91,y+153,86,34,k==0?"Viertel":k==1?"Hälfte":"Alles",k==casinoChoice)) casinoChoice=k;
            }
            wager=Economy.CasinoStake(player.Inventory,casinoChoice);
            GUI.enabled=before && !active && !waiting && wager>0;
            bool play=MenuButton(x+15,y+194,w-30,48,active?"Maschine läuft":waiting?"Wird geprüft …":
                CasinoWu(wager)+" WU setzen",i==0?"pack":"gear",true);
            GUI.enabled=before;
            if(play) RequestCasinoPlay(casinoChoice);
            Write(x+17,y+256,w-35,21,"AUSZAHLUNG  /  INKL. EINSATZ",caption);
            Write(x+17,y+281,w-34,45,i==0?"3 gleiche → 7×  ·  Paar → 1×\n3 verschiedene → leer":
                "4 von 8 leer  ·  2 von 8 Einsatz zurück\nJe 1 von 8 doppelt oder vierfach",casinoFine);
            Write(x+17,y+329,w-34,36,i==0?"64 Kombinationen, davon 4 Drillinge, 36 Paare und 24 Nieten.":
                "Der feste rote Zeiger über dem Rad bestimmt die Auszahlung.",casinoFine);
            WaxInterface.Rule(new Rect(x+16,y+369,w-32,2));
            var receipt=economy.CasinoLast(i);
            string line=active && (!casinoHasFeedback || Time.unscaledTime<casinoRevealAt)?"Das Rastwerk dreht …":
                casinoHasFeedback?casinoMessage:receipt.Stake>0?"Letzte Runde · "+receipt.Multiplier+"× Auszahlung":"Überschuss bleibt im persönlichen Fach.";
            Write(x+17,y+378,w-34,34,line,casinoFine);
            GUI.enabled=before && !active && !waiting && reserve>0 && player.Inventory<player.Capacity;
            bool take=Button(x+15,y+415,w-30,32,"Fach abholen · "+CasinoWu(reserve)+" WU");GUI.enabled=before;
            if(take) RequestCasinoPlay(3);
            if(Button(x+15,y+453,w-30,29,"Zum Gießhof")) SetPage(Page.Game);
        }
    }
}
