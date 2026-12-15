using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // Workshop staff have no collision or network identities. Advice, camera
    // and destination are private to the person speaking to them.
    public sealed partial class Shift
    {
        sealed class Colleague
        {
            public int Pilot;
            public Transform Body;
            public WorkerStride Pose;
            public bool Nearby;
            public float Welcome=-10,LastWave=-20;
            public Vector3 Face=>Body.position+Vector3.up*(Pilot==1?1.56f:1.59f);
        }

        Colleague[] friends;
        Colleague talking;
        bool talkLens,talkStory,greeting;
        float talkAt,talkFov;
        Quaternion talkAim;
        Vector3 talkEye;
        Offer suggestion;
        DigFind nextParcel;
        GUIStyle dialogue;
        string talkLine,tipLine;

        void OpenYard()
        {
            friends=new Colleague[2];
            for(int i=1;i<=2;i++)
            {
                var body=new GameObject(RivalNames[i]).transform;
                body.SetParent(garden.transform,false);
                body.SetPositionAndRotation(i==1?new Vector3(11.9f,.015f,-4.674f):new Vector3(8.15f,.015f,-5.12f),
                    Quaternion.Euler(0,i==1?-33:-28,0));
                WorkerToolModels.BuildAvatar(site,body,StaffLooks[i],StaffModel(i));
                var pose=body.GetComponent<WorkerStride>();
                pose.Talk(0,0);
                friends[i-1]=new Colleague{Pilot=i,Body=body,Pose=pose};
            }
        }

        static float Murmur(float t,float onset,float duration)
        {
            float u=(t-onset)/duration;
            return u>0 && u<1?Mathf.Sin(u*Mathf.PI):0;
        }

        void YardFrame()
        {
            if(!rig || !rig.Eye) return;
            if(talking!=null) FrameTalk();
            var eye=rig.Eye.transform;
            foreach(var friend in friends)
            {
                var body=friend.Body;
                bool focus=talking==friend;
                Vector3 toEye=eye.position-friend.Face;
                float sq=toEye.sqrMagnitude;
                bool visible=focus || talking==null && playing && !LaunchPlaying && page!=Page.Finished && page!=Page.Fleet && page!=Page.Studio &&
                    sq<42*42 && sq>(body.gameObject.activeSelf?.49f:.66f);
                if(body.gameObject.activeSelf!=visible) body.gameObject.SetActive(visible);
                if(!visible) continue;
                bool nearby=focus || page==Page.Game && sq<24;
                float time=Time.unscaledTime;
                if(nearby && !friend.Nearby && time-friend.LastWave>12 && !StillWax)
                    friend.Welcome=friend.LastWave=time;
                friend.Nearby=nearby;
                var forward=Vector3.ProjectOnPlane(toEye,Vector3.up);
                float turn=nearby?Mathf.Clamp(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,-86,86):
                    friend.Pilot==1?-33:-28;
                body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.Euler(0,turn,0),
                    Time.unscaledDeltaTime*182);
                if(nearby) friend.Pose.LookDirection(toEye);
                else friend.Pose.ClearLookDirection();
                float since=time-friend.Welcome;
                float hand=since>0 && since<1.46f?Mathf.SmoothStep(0,1,since/.29f)*
                    (1-Mathf.SmoothStep(0,1,(since-.93f)/.53f)):0;
                float mouth=0;
                if(focus)
                {
                    float t=time-talkAt;
                    mouth=friend.Pilot==1?Murmur(t,.04f,.16f)+Murmur(t,.20f,.164f)*.76f+Murmur(t,.396f,.313f):
                        Murmur(t,.052f,.253f)*.9f+Murmur(t,.385f,.317f);
                }
                friend.Pose.Talk(mouth,hand);
            }
        }

        bool Greet(Vector3 feet,bool use)
        {
            if(page!=Page.Game || rig.Pouring) return false;
            var eye=rig.Eye.transform;
            foreach(var friend in friends)
            {
                if(!Near(feet,friend.Body.position+Vector3.up*.92f)) continue;
                var aim=friend.Face-eye.position;
                if(Vector3.Dot(aim.normalized,eye.forward)<.64f) continue;
                greeting=true;
                context="Mit "+RivalNames[friend.Pilot]+" sprechen";
                if(use)
                {
                    SetPage(Page.Colleague);
                    talking=friend;
                    Speak(false);
                    rig.ShowHands(false);
                }
                return true;
            }
            return false;
        }

        void SaveYardLens()
        {
            var eye=rig.Eye;
            if(!talkLens)
            {
                talkEye=eye.transform.localPosition; talkAim=eye.transform.localRotation;
                talkFov=eye.fieldOfView; talkLens=true;
            }
        }
        void FrameTalk()
        {
            SaveYardLens();
            var eye=rig.Eye;
            var facing=Quaternion.Euler(0,talking.Pilot==1?162:196,0);
            var position=talking.Body.position+facing*new Vector3(.405f,1.42f,-1.89f);
            eye.transform.SetPositionAndRotation(position,facing*Quaternion.Euler(3,0,0));
            eye.fieldOfView=38;
        }

        // Match the shoulder boom. Never send the dialogue camera to peers
        // or use it for the next field probe.
        void ReturnFromTalk()
        {
            if(!talkLens) return;
            talkLens=false;
            if(!rig || !rig.Eye) return;
            rig.Eye.transform.SetLocalPositionAndRotation(talkEye,talkAim);
            rig.Eye.fieldOfView=talkFov;
        }

        void EndTalk()
        {
            ReturnFromTalk();
            if(talking!=null && rig) rig.ShowHands(true);
            talking=null; suggestion=null; nextParcel=null;
        }

        DigFind NearestParcel()
        {
            DigFind next=null;
            float best=float.MaxValue;
            var pos=rig.transform.position;
            foreach(var f in digSite.Finds)
            {
                if(f.Kind!=FindKind.Treasure || economy.Found(f.Id)) continue;
                float dx=pos.x-f.Position.X,dz=pos.z-f.Position.Z;
                float cost=dx*dx+dz*dz;
                if(cost>=best) continue;
                best=cost; next=f;
            }
            return next;
        }

        Offer Advice()
        {
            var id=net.LocalPlayerId;
            var account=economy.Get(id);
            Offer best=null;
            long rank=long.MaxValue;
            foreach(var plan in ShopCatalog.All)
            {
                if(plan.MinimumStage>Stage || plan.Shared && !owner || !economy.Researched(plan) ||
                    economy.Has(id,plan.Id) || plan.Prerequisite!=UpgradeId.None && !economy.Has(id,plan.Prerequisite)) continue;
                long funds=plan.Shared?economy.WorkshopMoney:account.Money;
                long left=Math.Max(0,plan.Price*Economy.Coin-funds);
                long score=left*3/Economy.Coin+plan.Price;
                // Prefer tools unlocking a new stratum over minor conveniences.
                if(plan.Id==UpgradeId.Scraper) score=-1;
                if(plan.Id==UpgradeId.Lighter || plan.Id==UpgradeId.HotTool || plan.Id==UpgradeId.Flame)
                    score=score*2/5;
                if(score>=rank) continue;
                rank=score; best=plan;
            }
            return best;
        }

        void Speak(bool story)
        {
            bool leni=talking.Pilot==1;
            talkAt=Time.unscaledTime; talkStory=story;
            sound.Cue(leni?story?"lenipost":"leni":story?"brunowerk":"bruno");
            if(story)
            {
                talkLine=YardStory(leni);
                tipLine=TrackStory(talking.Pilot);
                return;
            }
            if(leni)
            {
                nextParcel=NearestParcel();
                talkLine=nextParcel==null?
                    "Meine Liste ist leer! Jede einzelne Fundkassette hat den Weg zurück in den Gießhof gefunden.":
                    "Die letzte Fuhre ist im Wachs versunken. Ich kenne die Stelle. Geh ans Lot und hör genau hin. Je höher der Ton, desto näher bist du dran.";
                tipLine=nextParcel==null?"Gefundene Bernsteinblüten   ·   "+economy.Blossoms+" / 72":
                    "Nächste Kassette   ·   "+nextParcel.Label;
            }
            else
            {
                suggestion=Advice();
                if(suggestion==null)
                {
                    talkLine=economy.Phase<5?"Meine Werkbank wartet auf die nächste Probe. Schau im Gussbuch nach, welche Wachsschicht wir noch untersuchen müssen.":
                        "Mehr passt wirklich nicht in die Werkzeugkiste. Aber ich wette, du schaffst noch eine längere Serie auf meiner Glutspur.";
                    tipLine=economy.Phase<5?"Gussbuch   ·   Forschung":"Zeitrennen   ·   Glutspur";
                    return;
                }
                long funds=suggestion.Shared?economy.WorkshopMoney:economy.Get(net.LocalPlayerId).Money;
                long left=Math.Max(0,suggestion.Price*Economy.Coin-funds);
                talkLine=suggestion.Id==UpgradeId.Scraper?
                    "Die erste Klinge reißt dir kleine Stücke raus. Mit dem Handschaber ziehst du lange Bahnen. Den würde ich als Erstes holen.":
                    "Zeit für „"+suggestion.Name+"“. "+suggestion.Effect+(suggestion.Shared?" Davon hat die ganze Werkstatt etwas.":"");
                tipLine=suggestion.Name+"   ·   "+(left==0?"jetzt bezahlbar":"noch "+
                    ((left+Economy.Coin-1)/Economy.Coin).ToString("N0",WorkshopCulture)+" Münzen");
            }
        }

        string TrackStory(int pilot)
        {
            int track=pilot==1?1:2;
            ReadOpponents();
            var rival=staff[pilot-1,track];
            if(rival==null) return "Zeitrennen   ·   "+Trails[track].Name;
            var best=TrialEcho.Load(TrialPath(track),track,Trails[track].Seed);
            return best!=null && best.Score>=rival.Score?
                Trails[track].Name+"   ·   Dein Rekord liegt bei "+Points(best.Score):
                Trails[track].Name+"   ·   Mein Rekord liegt bei "+Points(rival.Score);
        }

        string YardStory(bool leni)
        {
            if(economy.Completed) return leni?
                "Als ihr abgehoben seid, wurden auf einmal alle Gondeln still. Jetzt kommen die ersten Briefe von oben. Sogar einer für Melli.":
                "Ich hab mich beim Start an der Werkbank festgehalten. Der Schraubstock hat immer noch den Abdruck von meinem Daumen.";
            if(economy.Phase>=3) return leni?
                "Unten im Salbeiwachs hört man die Glocke der Talpost kaum. Darum trägt Melli die gelbe Brille. Der Blitz in der Tiefe, das ist sie.":
                "Vor dem ersten schweren Guss haben wir einen Tropfen Tiefenwachs in die Werksglocke gesetzt. Die klingt heute noch eine ganze Straße weit.";
            return leni?"Bei meiner ersten Fahrt zur Mühle war ich langsamer als die Gondel. Dann hat Melli mir gezeigt, wo der warme Luftstrom aufsteigt.":
                "Die erste Rennstrecke haben Leni und ich mit leeren Gusseimern abgesteckt. Beim ersten Versuch bin ich mit beiden Füßen im Ziel gelandet. Im selben Eimer.";
        }

        void DrawColleague()
        {
            if(talking==null) return;
            if(dialogue==null) dialogue=new GUIStyle(text){wordWrap=true,alignment=TextAnchor.UpperLeft};
            bool leni=talking.Pilot==1;
            float x=canvasW*.5f+6,y=(canvasH-456)*.5f;
            WaxInterface.Panel(new Rect(x,y,466,456),true);
            WaxInterface.Seal(new Rect(x+27,y+26,61,61),leni?"mark":"gear");
            Write(x+102,y+19,329,25,leni?"TALPOST   /   KURIERIN":"GIESSHOF   /   MEISTER",caption);
            Write(x+100,y+40,338,44,RivalNames[talking.Pilot],heading);
            WaxInterface.Rule(new Rect(x+26,y+100,414,2));
            Write(x+29,y+119,412,120,talkLine,dialogue);
            WaxInterface.Well(new Rect(x+26,y+235,414,44));
            Write(x+35,y+237,396,40,tipLine,quiet);
            float left=x+26,top=y+291;
            if(talkStory)
            {
                if(Button(left,top,414,45,leni?"Zurück zur Talpost":"Zurück zur Werkbank",true)) Speak(false);
            }
            else if(leni)
            {
                if(nextParcel!=null && Button(left,top,414,45,"Fundkassette markieren",true))
                {
                    if(economy.Found(nextParcel.Id)) { Speak(false); return; }
                    MarkLocker(nextParcel,false);
                    SetPage(Page.Game); return;
                }
                if(economy.Blossoms<72 && Button(left,top+(nextParcel==null?0:50),414,45,"Nächste Blüte markieren",nextParcel==null))
                { MarkBloom(rig.transform.position); SetPage(Page.Game); return; }
            }
            else if(suggestion!=null)
            {
                if(Button(left,top,414,45,suggestion==buildGoal?"Bauziel ansehen":buildGoal!=null?"Bauziel ändern":"Als Bauziel setzen",true))
                {
                    if(economy.Has(net.LocalPlayerId,suggestion.Id)) { Speak(false); return; }
                    bool inspect=buildGoal==suggestion;
                    var plan=suggestion;
                    SetBuildGoal(plan);
                    sound.Cue("die");
                    SetPage(Page.Game);
                    if(inspect) { OpenSkillTree(Page.Game); ShowPlan(plan.Id); }
                    else Say(plan.Name+" als Bauziel angeheftet.");
                    return;
                }
                if(Button(left,top+50,414,45,"Im Fähigkeitenbaum ansehen"))
                { var id=suggestion.Id; SetPage(Page.Game); OpenSkillTree(Page.Game); ShowPlan(id); return; }
            }
            else if(Button(left,top,414,45,"Forschung ansehen",true))
            { SetPage(Page.Game); ToggleOrders(); leaf=BookPart.Research; return; }
            if(leni && !talkStory)
            {
                if(Button(left,y+391,159,43,"Vom Tal erzählen")) Speak(true);
                if(Button(left+165,y+391,119,43,"Flugteam")) { OpenFleet(); return; }
                if(Button(left+290,y+391,124,43,"Bis später")) SetPage(Page.Game);
                return;
            }
            if(!talkStory)
            {
                if(Button(left,y+391,159,43,"Vom Tal erzählen")) Speak(true);
                if(Button(left+165,y+391,119,43,"Tallichter")) { OpenStudio(); return; }
                if(Button(left+290,y+391,124,43,"Bis später")) SetPage(Page.Game);
            }
            else if(Button(left,y+391,414,43,"Bis später")) SetPage(Page.Game);
        }
    }
}
