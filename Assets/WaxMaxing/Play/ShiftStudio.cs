using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly string[] LightPlaces={"Seilbahn","Mühlenhöhe","Nordgrat","Osttor","Südkamm","Tannenhang"};
        static readonly string[] LightRequests={
            "Leni · Im Nebel finde ich die Seilbahn an dieser Flamme. Wie sähe dein Licht für die Heimfahrt aus?",
            "Bruno · Die Müller haben unser erstes Zahnrad gegossen. Ein neues Tallicht wäre ein schönes Dankeschön.",
            "Leni · Meine längste Tour führt am Nordgrat entlang. Von oben sehe ich dort jede einzelne Wachsschicht.",
            "Bruno · Am Osttor beginnt die Frühschicht. Dein Licht wird das Erste sein, was die Leute im Tal sehen.",
            "Leni · Auf dem Südkamm heben die jungen Posthummeln ab. Melli hat dort ihren ersten Looping geschafft.",
            "Bruno · Unter den Tannen stand früher unsere erste Bank. Jetzt bist du dran, dem Tal dein Zeichen zu geben."};
        static readonly string[] Patterns={"Uni","Spirale","Waben","Wellen","Blüten"};
        static readonly string[] Twists={"Glatt","Kordel","Stern","Drall"};
        static readonly string[] Profiles={"Stumpen","Flakon","Spitze","Laterne","Kelch","Perlen","Bauchig","Spule"};
        static readonly int[][] Outline={
            new[]{12,10,9,9,9,9,9,9,9,9,10,11},
            new[]{10,14,15,12,8,4,1,1,3,7,10,9},
            new[]{14,13,12,11,10,8,6,5,4,3,2,2},
            new[]{9,9,6,9,13,14,14,13,9,6,10,10},
            new[]{14,10,4,1,1,2,6,12,15,14,10,12},
            new[]{8,14,12,3,7,13,11,2,6,12,10,6},
            new[]{9,13,15,15,14,12,9,6,3,2,3,6},
            new[]{15,15,7,5,5,5,5,5,5,7,15,15}};
        const float StudioScale=.052f;
        readonly ulong[] valleyCasts=new ulong[BeaconDesign.Count];
        readonly WorkshopHistory<ulong> studioHistory=new WorkshopHistory<ulong>();
        readonly BeaconDesign[] studioDrafts=new BeaconDesign[BeaconDesign.Count];
        readonly ulong[] draftBases=new ulong[BeaconDesign.Count];
        Transform turntable,spindle,turnTool,lastLandmark;
        TurnedLight modelCandle;
        Page studioReturn;
        int commission,shapePage;
        bool contourGesture,spindleStopped;
        int turning=-1,previousWidth;
        BeaconDesign working;
        ulong priorCast;
        bool panoramic,launchLanterns;
        Transform parkedVessel;
        float lastGlide=-9,viewBegan,requestSent=-10;
        Transform[] festival;
        string castNotice;

        static BeaconDesign Blank(int i,int templateIndex)
        {
            var d=new BeaconDesign().Dye((i*3+2)%8,(i*3+1)%8,new[]{2,1,3,4,1,2}[i],i%4);
            for(int j=0;j<BeaconDesign.Steps;j++) d=d.Turn(j,Outline[templateIndex][j]);
            return d;
        }

        int LightsInValley
        {
            get
            {
                int count=0;
                for(int i=0;i<BeaconDesign.Count;i++) if(economy.Lantern(i).Made) count++;
                return count;
            }
        }

        void DressValley()
        {
            if(!site || !site.HasTowers || !GoldEnabled) return;
            var anchor=site.Tower(0);
            bool newYard=anchor!=lastLandmark;
            for(int i=0;i<valleyCasts.Length;i++)
            {
                var design=trial?default:economy.Lantern(i);
                if(!newYard && valleyCasts[i]==design.Bits) continue;
                valleyCasts[i]=design.Bits;
                site.Stamp(i,design);
            }
            lastLandmark=anchor;
        }

        void OpenStudio()
        {
            if(!garden || trial || !site.HasTowers || turntable) return;
            studioReturn=page;
            SetPage(Page.Studio);
            parkedGuide=guide.Body.gameObject.activeSelf;
            guide.Body.gameObject.SetActive(false);
            rig.ShowHands(false);
            turntable=new GameObject("Brunos Kerzenstube").transform;
            turntable.SetParent(garden.transform,false);
            turntable.position=new Vector3(8.15f,86.21f,-5.51f);
            turntable.localScale=Vector3.one*StudioScale;
            WorkerToolModels.Scenery("GlazeCase",turntable);
            WorkerToolModels.Scenery("TurningBench",turntable);
            turnTool=WorkerToolModels.Scenery("TurningTool",turntable).transform;
            spindle=new GameObject("Drehteller").transform;
            spindle.SetParent(turntable,false);
            modelCandle=TurnedLight.Begin(spindle);
            benchFlame=site.TestFlame(spindle);
            working=default;
            shapePage=0;spindleStopped=false;
            System.Array.Clear(studioDrafts,0,studioDrafts.Length);
            int next=0;
            while(next<BeaconDesign.Count-1 && economy.MayCast(next+1) && economy.Lantern(next).Made) next++;
            LoadCommission(next);
            noticeUntil=0;
            sound.Cue("study");
        }

        void LoadCommission(int index)
        {
            EndLightPour();
            if(working.Made)
            {
                studioDrafts[commission]=working;
                draftBases[commission]=priorCast;
            }
            commission=(index+BeaconDesign.Count)%BeaconDesign.Count;
            working=economy.Lantern(commission);
            priorCast=working.Bits;
            if(studioDrafts[commission].Made && draftBases[commission]==priorCast) working=studioDrafts[commission];
            if(!working.Made) working=Blank(commission,commission%4);
            modelCandle.Form(working);
            studioHistory.Clear(working.Bits);
            castNotice=null; turning=-1;
            requestSent=-10;
            AtBench();
        }

        void AtBench()
        {
            panoramic=launchLanterns=false;
            RestoreAirship();
            turntable.gameObject.SetActive(true);
            if(festival!=null) foreach(var lantern in festival) if(lantern) lantern.gameObject.SetActive(false);
        }

        void Panorama(bool opening)
        {
            panoramic=true;
            // The airship's moving path intersects several of the close-up
            // camera positions. Keep the scenic view clear for this shot.
            if(site.Airship && site.Airship.gameObject.activeSelf)
            {
                parkedVessel=site.Airship;
                parkedVessel.gameObject.SetActive(false);
            }
            viewBegan=Time.unscaledTime;
            turntable.gameObject.SetActive(false);
            launchLanterns=opening && !StillWax;
            if(launchLanterns && festival==null) festival=new Transform[18];
        }

        void FrameStudio()
        {
            if(!turntable) return;
            SaveYardLens();
            var eye=rig.Eye;
            if(castingLight) AdvanceLightPour(PourStep);
            if(!panoramic)
            {
                float height=Mathf.Max(720,Screen.height*1000f/Screen.width);
                float y=22.6f*StudioScale*(height/720f);
                var location=turntable.position+new Vector3(-y*240/height,6.88f*StudioScale,2.24f);
                eye.transform.SetPositionAndRotation(location,Quaternion.Euler(0,180,0));
                eye.fieldOfView=Mathf.Rad2Deg*2*Mathf.Atan(y/4.48f);
                if(!StillWax && !spindleStopped && !castingLight && turning<0) spindle.Rotate(0,Time.unscaledDeltaTime*19,0);
                bool sculpt=!castingLight && (turning>=0 || Time.unscaledTime-lastGlide<.32f);
                if(turnTool.gameObject.activeSelf!=sculpt) turnTool.gameObject.SetActive(sculpt);
                return;
            }
            var tower=site.Tower(commission);
            float scale=tower.lossyScale.y;
            float age=Time.unscaledTime-viewBegan;
            Vector3 into=new Vector3(50-tower.position.x,0,30-tower.position.z).normalized;
            float arc=StillWax?0:Mathf.SmoothStep(-12,10,Mathf.Clamp01(age*.155f));
            var pos=Quaternion.Euler(0,arc,0)*into;
            eye.transform.position=tower.position+(pos*33+Vector3.up*10.4f)*scale;
            eye.transform.LookAt(tower.position+Vector3.up*(7.6f*scale));
            eye.fieldOfView=36;
            if(!launchLanterns || festival==null) return;
            bool madeOne=false;
            for(int n=0;n<festival.Length;n++)
            {
                var obj=festival[n];
                float t=(age-n*.093f)/4.18f;
                bool on=!StillWax && t>0 && t<1;
                if(!obj)
                {
                    if(!on || madeOne) continue;
                    obj=festival[n]=WorkerToolModels.Scenery("SilkLantern",garden.transform).transform;
                    madeOne=true;
                }
                if(obj.gameObject.activeSelf!=on) obj.gameObject.SetActive(on);
                if(!on) continue;
                float a=n*2.399963f+t*.726f;
                var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                obj.position=tower.position+scale*(dir*(4.9f+n%5*1.78f+t*3.1f)+
                    Vector3.up*(1.9f+22*t+.54f*Mathf.Sin(3*a+5*t)));
                obj.localScale=Vector3.one*scale*Mathf.Clamp01(t*8)*Mathf.Clamp01((1-t)*6)*(1.27f+.22f*(n%4));
                obj.localRotation=Quaternion.Euler(9*Mathf.Sin(t*7+a),a*60,7*Mathf.Sin(3*a+t*11));
            }
        }

        void RestoreAirship()
        {
            if(parkedVessel) parkedVessel.gameObject.SetActive(true);
            parkedVessel=null;
        }

        void LeaveStudio()
        {
            EndLightPour();
            RestoreAirship();
            ReturnFromTalk();
            if(!turntable) return;
            if(festival!=null) foreach(var t in festival) if(t) Destroy(t.gameObject);
            festival=null;launchLanterns=false;
            turntable.gameObject.SetActive(false);
            Destroy(turntable.gameObject); turntable=null; modelCandle=null;
            if(rig) rig.ShowHands(true);
            if(guide && guide.Body) guide.Body.gameObject.SetActive(parkedGuide);
            candleGlass=null;benchFlame=null;
            requestSent=-10;
        }

        void BackFromStudio()
        {
            if(castingLight)
            {
                if(!LightPending && lightAmount<1) EndLightPour();
                return;
            }
            if(panoramic) { AtBench(); return; }
            if(studioReturn==Page.Colleague)
            {
                SetPage(Page.Game); Greet(rig.transform.position,true);
            }
            else SetPage(Page.Orders);
        }

        void CommitLight()
        {
            if(!playing || page!=Page.Studio || trial || LightPending || !economy.MayCast(commission) ||
                !working.Valid || priorCast==working.Bits || (castingLight && lightAmount<1)) return;
            sequence=System.Math.Max(sequence,economy.Get(net.LocalPlayerId).LastAction)+1;
            var bytes=Packet(w=>
            {
                w.Write((byte)Act.Beacon); w.Write(commission); w.Write(sequence); WritePose(w);
                w.Write(priorCast); w.Write(working.Bits);
            });
            requestSent=Time.unscaledTime;
            if(networked) net.SendCommand(bytes);
            else HandleCommand(net.LocalPlayerId,bytes);
        }

        void LightReceipt(bool mine,int index)
        {
            if(mine) requestSent=-10;
            if(index<0)
            {
                if(mine)
                {
                    EndLightPour();
                    castNotice=index==-1?"Entwurf hat sich geändert.":"Speichern fehlgeschlagen.";
                }
                return;
            }
            if(index>=BeaconDesign.Count || !site || !site.HasTowers) return;
            var accepted=economy.Lantern(index);
            if(!accepted.Made) return;
            site.Stamp(index,accepted,!StillWax);
            if(mine && page==Page.Studio && commission==index)
            {
                EndLightPour();
                priorCast=accepted.Bits; working=accepted; modelCandle.Form(working);
                castNotice=null; studioHistory.Clear(working.Bits);
                Panorama(true);
                sound.Cue("festival");
            }
            else if(page==Page.Game) Say("Neues Tallicht am Standort "+LightPlaces[index]+".");
        }
    }
}
