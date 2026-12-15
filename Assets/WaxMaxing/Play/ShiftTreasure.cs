using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const float LastReel=2.16f;
        static readonly string[] ReelMarks={"wax","coin","fire","gear","tool","pack"};
        int lockerId, lockerPrize;
        bool lockerStopped, lockerMine;
        float lockerStarted, requestedSpin;
        float? sampleReels;
        Texture2D lockerCase,lockerLever;
        GUIStyle lockerTitle,lockerLabel;

        void ReadSurveyStake(Vector3 feet,bool use)
        {
            foreach(var find in digSite.Finds)
            {
                if(find.Kind!=FindKind.Treasure || economy.Found(find.Id) || digSite.FindExposed(find.Id)) continue;
                var p=digSite.SurveyStake(find);
                if(!Near(feet,new Vector3(p.X,p.Y+.45f,p.Z)) || !digSite.StakeSupported(p)) continue;
                if(markedLocker==find && plumbRead) return;
                context="Grabtiefe messen";
                if(use)
                {
                    MarkLocker(find,true);
                    context="";
                    Say(WaxDepth+"   ·   "+ActionHint("Work")+"   In der türkisfarbenen Raute graben");
                }
                return;
            }
        }

        void OpenTreasure(DigFind find)
        {
            if(find==null || find.Kind!=FindKind.Treasure || economy.Found(find.Id)) return;
            lockerId=find.Id; lockerStopped=false; requestedSpin=-100; lockerMine=false;
            SetPage(Page.Treasure);
        }

        void PullLockerLever()
        {
            if(page!=Page.Treasure || lockerStopped || Time.unscaledTime-requestedSpin<2) return;
            requestedSpin=Time.unscaledTime;
            Send(Act.Spin,lockerId);
        }

        void SpinAt(string who,int id,Vector3 eye,Vector3 feet)
        {
            if(Stage<6 || !field.Dunes) return;
            var find=digSite.Find(id);
            if(find==null || find.Kind!=FindKind.Treasure || economy.Found(id) || !digSite.FindExposed(id)) return;
            var p=digSite.TreasureRest(find);
            if(!Reachable(eye,new Vector3(p.X,p.Y,p.Z))) return;
            // Persist the prize and spent chest together before publishing the outcome to the crew.
            var before=economy.Encode();
            var purse=economy.Get(net.LocalPlayerId).Money/Economy.Coin;
            if(!economy.SpinTreasure(who,id,field.Seed)) return;
            if(!Save()) {economy=Economy.Decode(before); return;}
            CoinReceipt(economy.Get(net.LocalPlayerId).Money/Economy.Coin-purse);
            SendState(); BroadcastEvent(who,Act.Spin,id,feet);
        }

        void TreasureEvent(string who,int id)
        {
            if(!economy.TryTreasureResult(id,out int prize)) return;
            if(markedLocker!=null && markedLocker.Id==id) UpdatePlumb();
            if(!Application.isBatchMode) digView.ShowFind(id);
            bool local=who==net.LocalPlayerId;
            if(local) Record("Schatzfund",0,PrizeName(prize));
            if(page==Page.Treasure && lockerId==id)
            {
                lockerMine=local; lockerPrize=prize; lockerStopped=true; lockerStarted=Time.unscaledTime;
                sound.Cue(StillWax?"find":"reels");
            }
            else Say((local?"Geborgen":"Fund aus der Gruppe")+" · "+PrizeName(prize));
        }

        static string PrizeName(int result)
        {
            if(result>0) return ShopCatalog.Find((UpgradeId)result).Name;
            if(result==Economy.FullPurse) return Economy.LargeTreasureCoins+" Münzen";
            if(result==Economy.LooseChange) return Economy.SmallTreasureCoins+" Münzen";
            return result==Economy.HeatCell?"Eine Schmelzladung":"Wertlose Schlacke";
        }

        void DrawTreasure()
        {
            if(!lockerCase)
            {
                lockerCase=Resources.Load<Texture2D>("WaxInterface/AssayCase");
                lockerLever=Resources.Load<Texture2D>("WaxInterface/AssayLever");
                lockerTitle=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter};
                lockerLabel=new GUIStyle(hudTitle){alignment=TextAnchor.MiddleCenter};
            }
            float x=(canvasW-608)*.5f,y=(canvasH-426)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.065f,.054f,.071f,.57f));
            GUI.BeginGroup(new Rect(x,y,608,426));
            PadPointer.Group(new Rect(x,y,608,426));
            GUI.DrawTexture(new Rect(0,0,608,426),lockerCase);
            Write(104,30,392,42,"Das Prägewerk",lockerTitle);
            Write(119,72,362,20,"LOSKASSETTE   /   "+(lockerId-Economy.FirstTreasure+1).ToString("00"),keycap);
            // A reconnect can deliver a newer ledger even if the one-shot presentation has passed.
            if(!lockerStopped && economy.TryTreasureResult(lockerId,out int savedPrize))
            {lockerPrize=savedPrize; lockerStopped=true; lockerStarted=Time.unscaledTime-LastReel;}
            float age=lockerStopped?(sampleReels??(Time.unscaledTime-lockerStarted)):0;
            if(StillWax && lockerStopped) age=LastReel;
            bool reveal=lockerStopped && age>=LastReel;
            for(int n=0;n<3;n++) DrawReel(n,age);
            float pull=lockerStopped?Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.45f)):0;
            if(StillWax) pull=0;
            float knob=140+72*pull;
            Fill(new Rect(531,knob,7,235-knob),new Color32(234,182,100,255));
            GUI.DrawTexture(new Rect(513,knob-15,44,48),lockerLever);
            if(!lockerStopped && PadPointer.Button(new Rect(509,119,52,143))) PullLockerLever();
            Write(50,276,502,39,reveal?PrizeName(lockerPrize):lockerStopped?"Die Walzen laufen":"Ein Fund. Ein freier Dreh.",lockerLabel);
            string detail=reveal?(lockerPrize==Economy.Slag?"Diese Kassette ist leer.":
                lockerPrize==Economy.HeatCell?"Die Ladung liegt im gemeinsamen Ofenvorrat.":
                lockerMine?(lockerPrize>0?"Für deine Figur freigeschaltet.":"Deinem Münzbeutel gutgeschrieben."):"Von einer anderen Fachkraft geborgen."):
                "Messingmarken, Schmelzladungen oder Ausrüstung";
            Write(38,322,524,27,detail,quiet);
            if(reveal)
            {
                if(MenuButton(143,350,315,43,"Zurück zum Abbau","back",true)) SetPage(Page.Game);
            }
            else if(!lockerStopped)
            {
                if(Button(71,350,154,43,"Zurück")) SetPage(Page.Game);
                bool waiting=Time.unscaledTime-requestedSpin<2;
                string action=waiting?"Wird geprüft …":"Hebel ziehen";
                if(MenuButton(241,350,277,43,action,"gear",true) && !waiting) PullLockerLever();
            }
            GUI.EndGroup();
            PadPointer.EndGroup();
        }

        void DrawReel(int reel,float age)
        {
            int initial=reel*2;
            int final=4;
            if(lockerPrize==Economy.Slag) final=reel==0?0:reel==1?3:5;
            else if(lockerPrize==Economy.LooseChange) final=reel==2?0:1;
            else if(lockerPrize==Economy.FullPurse) final=1;
            else if(lockerPrize==Economy.HeatCell) final=2;
            float t=lockerStopped?Mathf.Clamp01(age/(1.18f+.49f*reel)):0;
            float eased=1-Mathf.Pow(1-t,2.5f);
            float position=Mathf.Lerp(initial,final+(2+reel)*ReelMarks.Length,eased);
            int row=Mathf.FloorToInt(position);
            GUI.BeginGroup(new Rect(74+142*reel,126,118,116));
            for(int delta=-1;delta<=1;delta++)
            {
                int index=(row+delta+ReelMarks.Length)%ReelMarks.Length;
                string mark=index==4 && lockerStopped && lockerPrize>0?OfferIcon((UpgradeId)lockerPrize):ReelMarks[index];
                float center=58+(delta-(position-row))*84;
                float size=76-12*Mathf.Min(1,Mathf.Abs(center-58)/84);
                WaxInterface.Seal(new Rect((118-size)/2,center-size/2,size,size),mark);
            }
            GUI.EndGroup();
        }
    }
}
