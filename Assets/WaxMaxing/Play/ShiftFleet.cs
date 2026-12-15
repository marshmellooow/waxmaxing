using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // These are the original three shared workshop seals. Their saved ownership
    // also opens the corresponding nest in older quarries.
    static class Pilots
    {
        internal static readonly int[] Seals={0,4,6,17};
        internal static readonly string[] Names={"Melli","Fips","Rosi","Luma"};
        internal static readonly string[] Sounds={"melli","fips","rosi","luma"};
        internal static readonly string[] Trades={"Posthummel","Eilkolibri","Paketkäfer","Laternenfalter"};
        internal static readonly string[] Descriptions={
            "Melli riecht Bernsteinblüten über den ganzen Hang. Sie bleibt über einer Blüte, bis du die Wurzel anschneidest.",
            "Fips hat jede Frachtliste im Kopf. Sein langer Schnabel weist dir den Weg zur nächsten ungeöffneten Loskassette.",
            "Rosi hört das leise Klappern der Siegel. Sie kennt die nächste Pastille und findet auch die neue Stelle, wenn du eine einsteckst.",
            "Lumas Lampe spürt Metall im Wachs auf. Sie bringt dich zu versteckten Münzen, Vorratskisten und Wärmepatronen."};
        internal static int Index(int seal)
        { for(int i=1;i<Seals.Length;i++) if(Seals[i]==seal) return i; return 0; }
    }

    public sealed partial class Shift
    {
        int currentPilot,displayPilot;
        Vector3? pilotLead;
        float nextFlightScan,pilotClock;
        Transform postStage;
        PostBee samplePilot;
        Page fleetReturn;
        bool parkedGuide;
        string PilotKey=>"flugteam."+localSeat+"."+field.Seed.ToString("X8");
        bool AvailablePilot(int index)=>index==0 || economy.Found(Pilots.Seals[index]);
        int FleetCount=>1+(AvailablePilot(1)?1:0)+(AvailablePilot(2)?1:0)+(AvailablePilot(3)?1:0);

        void RestorePilot()
        {
            int pick=trial || developerTest?0:Mathf.Clamp(ShiftPrefs.GetInt(PilotKey),0,3);
            currentPilot=AvailablePilot(pick)?pick:0;
            pilotLead=null; nextFlightScan=-1;
            guide.Build(currentPilot);
        }

        void ChoosePilot()
        {
            if(!AvailablePilot(displayPilot)) return;
            currentPilot=displayPilot;
            showBee=true; parkedGuide=true;
            guide.Build(currentPilot);
            guide.Body.gameObject.SetActive(false);
            pilotLead=null; nextFlightScan=-1;
            if(!developerTest)
            {
                ShiftPrefs.SetInt(PilotKey,currentPilot);
                ShiftPrefs.SetInt("view.postbee",1);
                ShiftPrefs.Save();
            }
            SetPage(Page.Game);
            sound.Cue(Pilots.Sounds[currentPilot]);
            Say(Pilots.Names[currentPilot]+" fliegt jetzt mit dir.");
        }

        DigFind MetalFind()
        {
            DigFind best=null;
            float limit=float.MaxValue;
            var here=rig.transform.position;
            foreach(var f in digSite.Finds)
            {
                if(f.Kind==FindKind.Treasure || f.Kind==FindKind.Secret || economy.Found(f.Id) ||
                    f.Kind==FindKind.Boost && economy.BoostCharges>=3) continue;
                var p=f.Position;
                float sq=(new Vector3(p.X,p.Y,p.Z)-here).sqrMagnitude;
                if(sq>=limit) continue;
                limit=sq; best=f;
            }
            return best;
        }

        int NearestDisc()
        {
            float limit=float.MaxValue;
            int pick=-1;
            for(int i=0;i<Economy.PocketSites;i++)
            {
                if(!findModels[i] || !findModels[i].gameObject.activeInHierarchy) continue;
                float sq=(findSites[i]-rig.transform.position).sqrMagnitude;
                if(sq<limit) { pick=i; limit=sq; }
            }
            return pick;
        }

        void PilotFrame()
        {
            if(!guide || currentPilot==0 || !showBee || Time.unscaledTime<nextFlightScan) return;
            nextFlightScan=Time.unscaledTime+.31f;
            pilotLead=null;
            if(currentPilot==2)
            {
                int k=NearestDisc();
                if(k>=0) pilotLead=findSites[k];
                return;
            }
            var target=currentPilot==1?NearestParcel():MetalFind();
            if(target==null) return;
            var p=target.Position;
            pilotLead=new Vector3(p.X,FindGround(p.X,p.Z)+.1f,p.Z);
        }

        void PilotGoal(int pilot)
        {
            if(!AvailablePilot(pilot))
            {
                var seal=digSite.Find(Pilots.Seals[pilot]);
                if(seal==null) return;
                MarkLocker(seal,true);
            }
            else if(pilot==0)
            {
                if(economy.Blossoms>=Economy.GroveCount*3) { Say("Alle Blüten sind geerntet."); return; }
                MarkBloom(rig.transform.position);
            }
            else if(pilot==2)
            {
                int i=NearestDisc();
                if(i<0) { Say("Im Moment liegt keine Pastille im Revier."); return; }
                MarkPastille(i);
            }
            else
            {
                var f=pilot==1?NearestParcel():MetalFind();
                if(f==null) { Say(pilot==1?"Alle Loskassetten sind geöffnet.":"Keine weiteren Metallfunde erreichbar."); return; }
                MarkLocker(f,true);
            }
            SetPage(Page.Game);
        }

        void OpenFleet()
        {
            if(!garden || trial || !guide || postStage) return;
            fleetReturn=page;
            SetPage(Page.Fleet);
            parkedGuide=guide.Body.gameObject.activeSelf;
            guide.Body.gameObject.SetActive(false);
            rig.ShowHands(false);
            postStage=WorkerToolModels.Scenery("PostDock",garden.transform).transform;
            postStage.position=new Vector3(12,1.05f,-5.43f);
            samplePilot=postStage.gameObject.AddComponent<PostBee>();
            DisplayPilot(currentPilot);
            noticeUntil=0;
        }

        void DisplayPilot(int choice)
        {
            displayPilot=choice;
            pilotClock=Time.unscaledTime;
            samplePilot.Build(choice);
            sound.Cue(Pilots.Sounds[choice]);
        }

        void FrameFleet()
        {
            if(!postStage) return;
            SaveYardLens();
            var eye=rig.Eye;
            eye.transform.SetPositionAndRotation(postStage.position+new Vector3(-.413f,.621f,1.98f),Quaternion.Euler(8,180,0));
            eye.fieldOfView=29.25f;
            float time=Time.unscaledTime-pilotClock;
            float lift=StillWax?0:Mathf.Sin(time*3.4f)*.028f;
            int dir=displayPilot==1?-1:1;
            float yaw=displayPilot==1?29:displayPilot==2?17:8;
            if(!StillWax) yaw+=Mathf.Sin(1.35f*time)*19;
            var body=samplePilot.Body;
            body.localPosition=new Vector3(0,.387f+lift,0);
            body.localRotation=Quaternion.Euler(displayPilot==2?13:1,yaw*dir,lift*122);
            float scale=displayPilot==0?1.39f:displayPilot==3?1.06f:1.24f;
            body.localScale=Vector3.one*scale*(StillWax?1:Mathf.Lerp(.76f,1,Mathf.SmoothStep(0,1,time/.24f)));
            samplePilot.Flap(time*.69f,StillWax);
        }

        void LeaveFleet()
        {
            ReturnFromTalk();
            if(!postStage) return;
            postStage.gameObject.SetActive(false);
            Destroy(postStage.gameObject); postStage=null; samplePilot=null;
            if(rig) rig.ShowHands(true);
            if(guide && guide.Body) guide.Body.gameObject.SetActive(parkedGuide);
        }

        void BackFromFleet()
        {
            if(fleetReturn==Page.Colleague)
            {
                SetPage(Page.Game);
                Greet(rig.transform.position,true);
            }
            else SetPage(Page.Orders);
        }

        void DrawFleet()
        {
            if(!postStage) return;
            if(dialogue==null) dialogue=new GUIStyle(text){wordWrap=true,alignment=TextAnchor.UpperLeft};
            float x=canvasW*.5f+7,y=(canvasH-493)*.5f;
            WaxInterface.Panel(new Rect(x,y,466,493),true);
            Write(x+27,y+21,256,26,"TALPOST   /   FLUGTEAM",caption);
            Write(x+268,y+21,164,26,FleetCount+" von 4 im Revier",rightValue);
            for(int i=0;i<4;i++)
            {
                float a=x+26+i*105;
                if(Button(a,y+62,99,44,Pilots.Names[i],displayPilot==i)) DisplayPilot(i);
                CastFace(new Rect(a+31,y+111,37,3),AvailablePilot(i)?Mint:LedgerBronze,1.5f);
            }
            bool open=AvailablePilot(displayPilot);
            Write(x+29,y+136,221,43,Pilots.Names[displayPilot],heading);
            Write(x+223,y+145,210,29,Pilots.Trades[displayPilot],rightValue);
            Write(x+28,y+190,414,106,Pilots.Descriptions[displayPilot],dialogue);
            WaxInterface.Well(new Rect(x+26,y+294,414,45));
            string state=open?showBee && currentPilot==displayPilot?"Fliegt an deiner Seite":"Bereit zum Abflug":
                "Noch im Wachs   ·   "+(displayPilot==1?"erstes Siegel":displayPilot==2?"zweites Siegel":"drittes Siegel");
            Write(x+34,y+296,398,41,state,quiet);
            if(open)
            {
                bool joined=showBee && currentPilot==displayPilot;
                if(!joined && Button(x+26,y+353,199,46,"Mitnehmen",true)) { ChoosePilot(); return; }
                if(Button(x+(joined?26:231),y+353,joined?414:209,46,"Ziel markieren",joined)) { PilotGoal(displayPilot); return; }
            }
            else if(Button(x+26,y+353,414,46,"Postkapsel suchen",true)) { PilotGoal(displayPilot); return; }
            if(Button(x+26,y+414,414,46,fleetReturn==Page.Colleague?"Zurück zu Leni":"Zurück zum Gussbuch")) BackFromFleet();
        }
    }
}
