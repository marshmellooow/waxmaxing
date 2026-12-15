using System;
using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const int PirateSlot=Economy.PocketSites;
        static readonly string[] PocketNames={"","Gleitwachs","Spaltwachs","Glockenwachs"};
        readonly int[] findTurns=new int[Economy.PocketSites+1];
        readonly Transform[] findModels=new Transform[Economy.PocketSites+1];
        readonly Transform[] tapeReels=new Transform[2];
        readonly Vector3[] findSites=new Vector3[Economy.PocketSites+1];
        readonly Dictionary<string,Vector3> splitMark=new Dictionary<string,Vector3>();
        readonly Dictionary<string,float> nextFindStrike=new Dictionary<string,float>();
        Transform findRoot,liftedFind;
        LineRenderer soundWave,soundEcho;
        Material soundInk;
        Vector3 chimeAt,answerAt,liftStart;
        float chimeTime=-50,liftTime=-50,nextBeat,refreshFinds;
        bool answerHeard,echoPlayed,pirateTuning,signalAnnounced,rememberedTape;
        FindChime chimeVoice;
        int findRevision=-1;
        bool HasFinds=>Stage>=6 && field!=null && field.Dunes && economy!=null;
        bool TapeKnown=>rememberedTape || economy!=null && economy.PirateTape;
        bool CanTunePirate=>HasFinds && playing && (economy.PirateSignalAt(field.Seed) || pirateTuning);
        int Token(int slot)=>economy.FindTurn(slot)*16+slot;

        void ResetFinds()
        {
            if(findRoot){findRoot.gameObject.SetActive(false);Destroy(findRoot.gameObject);}
            if(soundInk) Destroy(soundInk);
            soundInk=null;looseWax=lastPocket=PocketWax.Empty;pocketShownAt=-20;
            findRoot=null;liftedFind=null;soundWave=soundEcho=null;chimeVoice=null;
            Array.Clear(findModels,0,findModels.Length);splitMark.Clear();nextFindStrike.Clear();
            Array.Clear(tapeReels,0,tapeReels.Length);
            pirateTuning=false;signalAnnounced=false;chimeTime=liftTime=-50;refreshFinds=0;findRevision=-1;
        }
        void BindFinds()
        {
            ResetFinds();
            if(!HasFinds) return;
            for(int i=0;i<findTurns.Length;i++) findTurns[i]=-1;
            if(!Application.isBatchMode)
            {
                findRoot=new GameObject("Pastillen der alten Schicht").transform;
                findRoot.SetParent(site.transform,false);
                soundWave=FindObjects.Loop(site,findRoot,"Schallspur im Wachs",FindObjects.Ivory,128);
                soundEcho=FindObjects.Loop(site,findRoot,"Antwort aus der Düne",FindObjects.Aqua,48);
                soundInk=new Material(Resources.Load<Shader>("Resonance"));
                soundInk.SetVector("_Limits",new Vector4(field.Width*WaxField.Cell,field.Depth*WaxField.Cell,0,0));
                soundWave.sharedMaterial=soundEcho.sharedMaterial=soundInk;
                soundWave.startColor=soundWave.endColor=Color.red;
                soundEcho.startColor=soundEcho.endColor=Color.cyan;
                chimeVoice=new GameObject("Resonanz im Gussboden").AddComponent<FindChime>();
                chimeVoice.transform.SetParent(findRoot,false);
            }
            RefreshFindSites();
        }
        Vector2 FindXZ(int slot,int turn)
        {
            var random=new System.Random(unchecked(field.Seed*163+slot*4711+turn*35771+97));
            float x=(float)random.NextDouble(),z=(float)random.NextDouble();
            if(slot==PirateSlot) return new Vector2(16.125f+Mathf.Floor(x*80)*.25f,5.125f+Mathf.Floor(z*64)*.25f);
            if(turn==0 && slot<3) return new Vector2(3.125f+2.75f*slot+Mathf.Floor(x*8)*.25f,1.875f+Mathf.Floor(z*12)*.25f);
            return new Vector2(2.125f+(slot%3)*30+Mathf.Floor(x*112)*.25f,1.875f+(slot/3)*18+Mathf.Floor(z*64)*.25f);
        }
        float FindGround(float x,float z,bool original=false)=>GroundAt(field,x,z,original);

        static float GroundAt(WaxField field,float x,float z,bool original=false)
        {
            float top=field.InitialSurfaceY(x,z);
            int cx=Mathf.FloorToInt(x/WaxField.Cell),cz=Mathf.FloorToInt(z/WaxField.Cell);
            int cy=Mathf.Min(field.Height-1,field.ZeroRow+Mathf.CeilToInt(top/WaxField.Cell)+2);
            bool natural=field.Dunes;
            for(;cy>=0;cy--)
            {
                int baseFill=field.InitialDensity(cx,cy,cz);
                int fill=original?baseFill:field.GetDensity(cx,cy,cz);
                if(fill!=baseFill) natural=false;
                if(fill<25) continue;
                // WaxMesh snaps uncut cells to the original interpolated surface. Density
                // is sampled at the voxel centre, half a cell below this skin.
                if(natural) return top;
                return Mathf.Min(top,(cy-field.ZeroRow+fill/255f)*WaxField.Cell);
            }
            return -field.ZeroRow*WaxField.Cell;
        }
        void RefreshFindSites()
        {
            if(!HasFinds) return;
            bool changed=findRevision!=field.Revision;findRevision=field.Revision;
            for(int i=0;i<findSites.Length;i++)
            {
                int turn=i==PirateSlot?0:economy.FindTurn(i);
                bool newSite=turn!=findTurns[i];
                if(newSite || changed)
                {
                    var xy=FindXZ(i,turn);
                    float ground=FindGround(xy.x,xy.y);
                    // Both surfaces use the same voxel samples. Even on a steep untouched dune the tape starts buried.
                    float y=i==PirateSlot?Mathf.Min(FindGround(xy.x,xy.y,true)-.36f,ground+.092f):ground+.16f;
                    findSites[i]=new Vector3(xy.x,y,xy.y);
                }
                if(newSite && findRoot)
                {
                    if(findModels[i]) {findModels[i].gameObject.SetActive(false);Destroy(findModels[i].gameObject);}
                    findModels[i]=i==PirateSlot?FindObjects.Tape(findRoot,tapeReels):FindObjects.Pastille(findRoot,Economy.WaxAt(i,turn));
                    findModels[i].localRotation=Quaternion.Euler(-42,i==PirateSlot?12:13-11*(i%3),-9);
                }
                findTurns[i]=turn;
                if(findModels[i])
                {
                    findModels[i].position=findSites[i];
                    if(i==PirateSlot) findModels[i].gameObject.SetActive(!economy.PirateTape);
                }
            }
        }
        bool FindTouchable(int slot,Vector3 eye)
        {
            var p=findSites[slot];
            if(slot==PirateSlot && (economy.PirateTape || FindGround(p.x,p.z)>p.y+.075f)) return false;
            return Reachable(eye,p+Vector3.up*.07f);
        }
        bool FindUse(Vector3 feet,bool use)
        {
            if(!HasFinds) return false;
            RefreshFindSites();
            int chosen=-1;float best=.36f;
            var eye=rig.Eye.transform;
            for(int i=0;i<findSites.Length;i++)
            {
                var p=findSites[i];
                if(!Near(feet,p) || !FindTouchable(i,eye.position)) continue;
                float alignment=Vector3.Dot(eye.forward,(p-eye.position).normalized);
                if(alignment>best){chosen=i;best=alignment;}
            }
            if(chosen<0) return false;
            if(chosen==PirateSlot)
            {
                context="Sendekassette bergen";if(use) Send(Act.PirateFind);return true;
            }
            var kind=Economy.WaxAt(chosen,economy.FindTurn(chosen));
            bool free=economy.Pocket(net.LocalPlayerId)==PocketWax.Empty;
            looseWax=kind;
            context=PocketNames[(int)kind]+(free?" nehmen":"   ·   Dose voll");
            if(use && free) Send(Act.PocketPick,Token(chosen));
            return true;
        }

        void FindCommand(string id,Act action,int arg,Vector3 feet)
        {
            if(!HasFinds || !owner) return;
            RefreshFindSites();
            var at=feet;int value;
            if(action==Act.PocketPick)
            {
                int slot=arg&15;
                if(arg<0 || slot>=Economy.PocketSites || arg!=Token(slot) || !FindTouchable(slot,feet+Vector3.up*1.52f)) return;
                at=findSites[slot];var kind=Economy.WaxAt(slot,economy.FindTurn(slot));
                if(!economy.PickPastille(id,slot,economy.FindTurn(slot))) return;
                value=(int)kind;
            }
            else if(action==Act.PocketUse)
            {
                if(arg!=0) return;
                if(!economy.UsePastille(id))
                {
                    if(id==net.LocalPlayerId && economy.Pocket(id)!=PocketWax.Empty) Say("Die laufende Pastille zuerst verbrauchen.");
                    return;
                }
                value=(int)economy.FindEffect(id);splitMark.Remove(id);nextFindStrike.Remove(id);
            }
            else if(action==Act.PirateFind)
            {
                if(arg!=0 || !FindTouchable(PirateSlot,feet+Vector3.up*1.52f)) return;
                var before=economy.Encode();
                if(!economy.RecoverPirateTape(id)) return;
                if(!Save()){economy=Economy.Decode(before);return;}
                at=findSites[PirateSlot];value=0;
            }
            else return;
            RefreshFindSites();SendState();BroadcastEvent(id,action,value,at);
        }
        void TickFinds(int ms){if(HasFinds && owner) economy.StepFinds(ms);}
        bool HasFork(BladeProfile blade)
        {
            bool tooth=false,gap=false;
            for(int column=0;column<BladeProfile.Columns;column++)
            {
                bool full=false;
                for(int row=0;row<BladeProfile.Rows;row++) full|=blade.Has(column,row);
                if(full && gap) return true;
                if(!full && tooth) gap=true;
                tooth|=full;
            }
            return false;
        }
        void OnFindCut(string id,WaxCutResult hit,int tool,Vector3 eye,Vector3 aim)
        {
            if(!HasFinds || !owner || string.IsNullOrEmpty(id) || hit.MilliWu<=0) return;
            var effect=economy.FindEffect(id);
            if(effect!=PocketWax.Bell && effect!=PocketWax.Split) return;
            if(nextFindStrike.TryGetValue(id,out var next) && Time.unscaledTime<next) return;
            var contact=new Vector3(hit.X,hit.Y,hit.Z);
            if(effect==PocketWax.Split)
            {
                var person=economy.Get(id);
                if(tool>1 || !HasFork(person.Blade))
                {
                    if(!splitMark.TryGetValue(id,out var first)) {splitMark[id]=contact;return;}
                    var across=contact-first;
                    float parallel=Mathf.Abs(Vector3.Dot(across,aim));
                    if(across.sqrMagnitude<.23f*.23f) return;
                    if(across.sqrMagnitude>1.10f*1.10f || parallel>.48f) {splitMark[id]=contact;return;}
                    contact=(contact+first)*.5f;
                }
                var direction=(contact-eye).normalized;
                int budget=Math.Min(1800,economy.Free(id));
                WaxCutResult plate;
                inCut=true;
                try{plate=field.Cut(eye.x,eye.y,eye.z,direction.x,direction.y,direction.z,2,budget,person.Hardness(tool),
                    maxReach:3+person.ReachBonus,clearDistance:ClearWorkDistance,widthScale:1.75f,reachBonus:person.ReachBonus);}
                finally{inCut=false;}
                if(plate.MilliWu<=0) return;
                economy.CreditWax(id,plate.Material,plate.MilliWu);splitMark.Remove(id);
                economy.SpendFindStrike(id,effect);ShareContact(id,plate,2);
            }
            else economy.SpendFindStrike(id,effect);
            nextFindStrike[id]=Time.unscaledTime+.72f;SendState();BroadcastEvent(id,Act.PocketUse,-(int)effect,contact);
        }
        void FindEvent(string id,Act action,int value,Vector3 at)
        {
            if(!HasFinds) return;
            bool local=id==net.LocalPlayerId;
            if(action==Act.PirateFind)
            {
                RememberTape();pirateTuning=false;
                Say("Kassette geborgen · Hinter dem Sendemast läuft jetzt auf Kanal 108.");
                if(!Application.isBatchMode) {sound.Cue("find");if(local) TuneRadio(3);}
                return;
            }
            if(action!=Act.PocketPick && action!=Act.PocketUse || value==0 || value< -3 || value>3) return;
            var kind=(PocketWax)Mathf.Abs(value);
            if(value<0)
            {
                if(kind==PocketWax.Bell) StartChime(at);
                else if(kind==PocketWax.Split && findRoot) LiftFind(at,kind,false);
                return;
            }
            if(action==Act.PocketPick && local)
            {
                if(looseWax==kind) { looseWax=PocketWax.Empty;context=""; }
                if(findRoot) LiftFind(at,kind,true);
                lastPocket=kind;pocketShownAt=Time.unscaledTime;
                if(!Application.isBatchMode) sound.Cue("coin");
            }
            else if(action==Act.PocketUse && local)
            {
                lastPocket=kind;pocketShownAt=Time.unscaledTime;
                if(!Application.isBatchMode) sound.Cue("find");
            }
        }
        bool liftingTin;
        void LiftFind(Vector3 at,PocketWax kind,bool tin)
        {
            if(liftedFind) Destroy(liftedFind.gameObject);
            liftedFind=tin?FindObjects.Pastille(findRoot,kind):WorkerToolModels.Scenery("WaxSlab",findRoot).transform;
            liftedFind.position=liftStart=at;
            liftingTin=tin;liftTime=Time.unscaledTime;
        }
        void RememberTape()
        {
            if(rememberedTape || developerTest) return;
            rememberedTape=true;
            Award(RadioHat);
            if(!TemporaryRadio) {ShiftPrefs.SetInt(ReceiverKey+".kassette",1);ShiftPrefs.Save();}
        }
        void StartChime(Vector3 at)
        {
            if(!findRoot) return;
            chimeAt=at;chimeTime=Time.unscaledTime;answerHeard=false;echoPlayed=false;
            float best=24;
            if(TryWickEcho(at,best,out var wick))
            {answerHeard=true;answerAt=wick;best=Vector3.Distance(at,wick);}
            foreach(var find in digSite.Finds)
            {
                if(find.Kind!=FindKind.Treasure || economy.Found(find.Id)) continue;
                var p=new Vector3(find.Position.X,find.Position.Y,find.Position.Z);
                float distance=Vector3.Distance(at,p);
                if(distance>=best) continue;
                best=distance;answerAt=p;answerHeard=true;
            }
            chimeVoice.Strike(at,false);if(answerHeard) answerAt.y=FindGround(answerAt.x,answerAt.z)+.06f;
        }
        void FindFrame()
        {
            if(!HasFinds || !playing) return;
            if(economy.PirateTape && !rememberedTape) RememberTape();
            if(economy.PirateTape) pirateTuning=false;
            if(!findRoot) return;
            if(Time.unscaledTime>=refreshFinds) {refreshFinds=Time.unscaledTime+.13f;RefreshFindSites();}
            bool onAir=economy.PirateSignalAt(field.Seed);
            if(onAir && !signalAnnounced && page==Page.Game && !GuidedTutorialActive &&
                lessonLeft<=0 && !ShowingNotice && !ShowingUnlock)
            {
                signalAnnounced=true;Say("Ein Klopfen auf 108 MHz · Werksradio zur Peilung öffnen.");
            }
            if(!onAir) signalAnnounced=false;
            if(!StillWax && page==Page.Game)
            {
                Vector3 eye=rig.Eye.transform.position;
                for(int i=0;i<findModels.Length;i++)
                {
                    if(!findModels[i] || (i==PirateSlot && economy.PirateTape)) continue;
                    var towards=findSites[i]-eye;
                    if(towards.sqrMagnitude>23) continue;
                    float yaw=Mathf.Atan2(towards.x,towards.z)*Mathf.Rad2Deg;
                    float clock=Time.time*2.35f+i;
                    var tilt=Quaternion.Euler(-41+Mathf.Sin(clock)*4,yaw,-7+Mathf.Cos(clock)*3);
                    findModels[i].rotation=Quaternion.RotateTowards(findModels[i].rotation,tilt,Time.deltaTime*112);
                    if(i==PirateSlot && (onAir || pirateTuning))
                        for(int j=0;j<tapeReels.Length;j++) tapeReels[j].Rotate(0,(j==0?128:154)*Time.deltaTime,0);
                }
            }
            if(pirateTuning && page==Page.Game && Time.unscaledTime>=nextBeat)
            {
                float distance=Vector3.Distance(rig.transform.position,findSites[PirateSlot]);
                nextBeat=Time.unscaledTime+Mathf.Lerp(.19f,1.55f,Mathf.Clamp01(distance/45));
                if(radio) radio.ScannerBeat(1-Mathf.Clamp01(distance/45));
            }
            if(liftedFind)
            {
                float t=Mathf.Clamp01((Time.unscaledTime-liftTime)/.52f);
                var end=liftingTin?rig.Eye.transform.TransformPoint(new Vector3(.19f,-.28f,.36f)):liftStart+Vector3.up*.12f;
                liftedFind.position=Vector3.Lerp(liftStart,end,t)+Vector3.up*(StillWax?0:.24f*Mathf.Sin(t*Mathf.PI));
                liftedFind.localRotation=Quaternion.Euler(-34+(StillWax?0:32*t),35+85*t,6);
                if(t>=1) {Destroy(liftedFind.gameObject);liftedFind=null;}
            }
            RunChime();
        }
        void RunChime()
        {
            if(!soundWave) return;
            float age=Time.unscaledTime-chimeTime;
            bool wave=age>=0 && age<1.18f,echo=answerHeard && age>.65f && age<2.75f;
            soundWave.enabled=wave;soundEcho.enabled=echo;
            if(echo && !echoPlayed) {echoPlayed=true;chimeVoice.Strike(answerAt,true);}
            if(wave) TraceCircle(soundWave,chimeAt,StillWax?5.2f:Mathf.Lerp(.23f,24,age/1.18f));
            if(echo) TraceCircle(soundEcho,answerAt,StillWax?.95f:.23f+1.25f*Mathf.Repeat((age-.65f)*1.58f,1));
        }
        void TraceCircle(LineRenderer line,Vector3 at,float radius)
        {
            float distance=rig && rig.Eye?Vector3.Distance(at,rig.Eye.transform.position):0;
            float width=Mathf.Clamp((line==soundWave?.047f:.061f)+Mathf.Max(radius,distance)*.012f,.056f,.28f);
            line.startWidth=line.endWidth=width;
            for(int i=0;i<line.positionCount;i++)
            {
                float a=i*Mathf.PI*2/line.positionCount;
                var p=at+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                float x=Mathf.Clamp(p.x,.01f,field.Width*WaxField.Cell-.01f);
                float z=Mathf.Clamp(p.z,.01f,field.Depth*WaxField.Cell-.01f);
                p.y=FindGround(x,z)+.064f;line.SetPosition(i,p);
            }
        }
    }
}
