using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.World;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator HandEffectsFrames(string dir,StringBuilder report)
        {
            var camera=rig.Eye.transform;
            var hand=camera.Find("Werkzeughand");
            var body=rig.GetComponent<CharacterController>();
            bool controller=body.enabled, unworn=hand.gameObject.activeSelf, closeup=galleryCloseup;
            var feet=rig.transform.position; var facing=rig.transform.rotation;
            var eye=camera.localPosition; var aim=camera.localRotation;
            float timeScale=Time.timeScale;
            var seed=UnityEngine.Random.state;
            int priorTool=selected;
            var samples=new WaxField(field.Width,field.Height,field.Depth,31);
            var savedField=field; var savedEconomy=economy;
            string id=net.LocalPlayerId;
            bool hadSchedule=lastTool.TryGetValue(id,out float savedSchedule),savedCheck=shiftCheck;
            float savedClock=shiftCheckSeconds;
            long savedSequence=sequence;
            var root=Path.Combine(dir,"Werkzeuge");
            GameObject actor=null;
            try
            {
                body.enabled=false; galleryCloseup=true; hand.gameObject.SetActive(true);
                // Preserve the real profile and host command path. Only the gallery's working
                // area, tool permissions and host clock are replaced for these timed inputs.
                field=samples; surface.Bind(samples);
                economy=new Economy(id,Stage); sequence=0;
                economy.Get(id).Upgrades=ShopCatalog.Flag(UpgradeId.Flame);
                shiftCheck=true; shiftCheckSeconds=0; lastTool.Remove(id);
                Time.timeScale=0;
                yield return null; // Let LateUpdate see zero delta before advancing the first stroke by hand.
                UnityEngine.Random.InitState(71812);
                string[] names={"01-Messer","02-Schaber","03-Schaufel","04-Feuerzeug","05-Heissklinge","06-Schmelzlanze"};
                for(int tool=0;tool<names.Length;tool++)
                {
                    rig.transform.SetPositionAndRotation(new Vector3(2.5f+tool*.95f,.04f,2.3f),Quaternion.identity);
                    camera.localPosition=Vector3.up*1.52f;
                    camera.LookAt(rig.transform.position+new Vector3(-.12f,-.06f,1.35f));
                    Equip(tool); rig.AdvanceHands(1); rig.AdvanceHands(1);
                    var shaftGlove=hand.Find("GloveSleeve");
                    var sparkGlove=hand.Find("PilotLighter/LighterGlove");
                    if(!shaftGlove || !sparkGlove || shaftGlove.gameObject.activeInHierarchy!=(tool!=3) ||
                        sparkGlove.gameObject.activeInHierarchy!=(tool==3))
                        throw new InvalidDataException("Unpassender Werkzeuggriff bei "+names[tool]);
                    foreach(var part in hand.GetComponentsInChildren<MeshFilter>())
                    {
                        var paint=part.GetComponent<Renderer>().sharedMaterial;
                        if(!paint.HasProperty("_SurfaceGrain")) continue;
                        if(!paint.GetTexture("_SurfaceGrain") ||
                            !part.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2))
                            throw new InvalidDataException("Oberflächentextur fehlt bei "+part.transform.parent.name);
                    }
                    var neutral=hand.localPosition;
                    int impact=Mathf.CeilToInt(ToolGesture.For(tool).ContactTime*30);
                    int peak=0,count=impact+23; float excursion=0;
                    int start=samples.Revision, contactFrame=-1, cargo=economy.Get(id).Inventory;
                    long initialAction=economy.Get(id).LastAction;
                    var particles=surface.GetComponentsInChildren<ParticleSystem>();
                    foreach(var fx in particles) fx.Clear(false);
                    yield return CaptureSequence(Path.Combine(root,names[tool]),count,(i,t)=>{
                        rig.WorkInput(i==0,i==0);
                        if(i==0) rig.AdvanceHands(0);
                        if(i>0)
                        {
                            shiftCheckSeconds+=1f/30;
                            foreach(var fx in particles) fx.Simulate(1f/30,false,false,false);
                            rig.AdvanceHands(1f/30);
                        }
                        if(samples.Revision>start && contactFrame<0)
                        {
                            contactFrame=i; surface.Flush();
                            particles=surface.GetComponentsInChildren<ParticleSystem>();
                        }
                        excursion=Mathf.Max(excursion,Vector3.Distance(neutral,hand.localPosition));
                        int live=0; foreach(var fx in particles) live+=fx.particleCount;
                        peak=Math.Max(peak,live);
                    });
                    if(contactFrame!=impact || samples.Revision!=start+1 || economy.Get(id).LastAction!=initialAction+1 ||
                        (economy.Get(id).Inventory==cargo)!=(tool==3))
                        throw new InvalidDataException("Tippen: erwarteter Kontakt in Bild "+impact+" statt "+contactFrame+" für "+names[tool]);
                    if(excursion<.022f || (hand.localPosition-neutral).sqrMagnitude>.00001f || peak==0)
                        throw new InvalidDataException("Werkzeugbewegung/Kontakt unvollständig bei "+names[tool]);
                    report.AppendLine(names[tool]+" · "+count+" Bilder · Handweg vom Ruhepunkt "+
                        Mathf.RoundToInt(excursion*1000)+" mm · "+peak+" Partikel · ein gesendeter und bestätigter Kontakt in Bild "+impact+".");
                }
                Equip(1);
                yield return CaptureSequence(Path.Combine(root,"07-Werkzeugwechsel"),12,(i,t)=>{
                    rig.AdvanceHands(i==0?0:1f/30);
                    if(i==4)
                    {
                        var knifeLip=rig.Eye.WorldToViewportPoint(hand.TransformPoint(new Vector3(0,.015f,.293f)));
                        var diffuser=rig.Eye.WorldToViewportPoint(hand.TransformPoint(new Vector3(0,.105f,.464f)));
                        if(knifeLip.y>=0 || diffuser.y>=0) throw new InvalidDataException("Der Werkzeugtausch ist im Bild sichtbar.");
                    }
                });
                if(rig.Switching) throw new InvalidDataException("Werkzeug nach Wechsel nicht in Arbeitsposition.");
                VerifyHeldWork(samples,camera,report);

                actor=new GameObject("Fachkraft in der Bewegungsprüfung");
                actor.transform.position=new Vector3(4.25f,.01f,-1.64f);
                var grip=WorkerToolModels.BuildAvatar(site,actor.transform,new WorkerLook(1,2,4,1));
                WorkerToolModels.AttachTool(site,grip,2);
                var stride=actor.GetComponent<WorkerStride>(); stride.enabled=false;
                hand.gameObject.SetActive(false);
                camera.position=actor.transform.position+new Vector3(.87f,1.32f,1.48f);
                camera.LookAt(actor.transform.position+Vector3.up*1.12f);
                stride.ConfirmStroke(2); var handHome=grip.position; float armTravel=0;
                yield return CaptureSequence(Path.Combine(root,"08-Koop-Werkzeugarm"),21,(i,t)=>{
                    stride.AdvancePose(i==0?0:1f/30,0);
                    armTravel=Mathf.Max(armTravel,Vector3.Distance(handHome,grip.position));
                });
                if(armTravel<.016f) throw new InvalidDataException("Werkzeugarm der anderen Fachkraft bleibt ohne Bewegung.");

                camera.position=actor.transform.position+new Vector3(.81f,1.15f,-1.36f);
                camera.LookAt(actor.transform.position+Vector3.up*.95f);
                WorkerRig.SetBackpack(site,actor.transform,true,false);
                var pack=actor.GetComponent<JetpackView>(); pack.enabled=false;
                var plume=stride.PackMount.Find("Druckluftrucksack/Druckstrahlen");
                yield return CaptureSequence(Path.Combine(root,"09-Druckluft"),31,(i,t)=>{
                    bool on=i>=3 && i<18;
                    pack.Show(true,on); stride.Jetting(on);
                    pack.Advance(i==0?0:1f/30); stride.AdvancePose(i==0?0:1f/30,0);
                    if(i==15 && (!plume.gameObject.activeSelf || plume.localScale.y<.9f))
                        throw new InvalidDataException("Die Luftdüsen erreichen keinen Schub.");
                });
                if(plume.gameObject.activeSelf) throw new InvalidDataException("Druckstrahlen nach Ausklang noch aktiv.");
                report.AppendLine("Werkzeugwechsel in 12 Bildern, bestätigte Koop-Schaufelgeste in 21 Bildern, Schubaufbau und Abblasen in 31 Bildern.");
            }
            finally
            {
                if(actor) { actor.SetActive(false); Destroy(actor); }
                foreach(var fx in surface.GetComponentsInChildren<ParticleSystem>()) { fx.Clear(false); fx.Play(false); }
                rig.CancelWork();
                field=savedField; economy=savedEconomy; sequence=savedSequence;
                shiftCheck=savedCheck; shiftCheckSeconds=savedClock;
                if(hadSchedule) lastTool[id]=savedSchedule; else lastTool.Remove(id);
                surface.Bind(field); surface.Flush();
                Equip(priorTool); rig.AdvanceHands(1); rig.AdvanceHands(1);
                rig.transform.SetPositionAndRotation(feet,facing); camera.SetLocalPositionAndRotation(eye,aim);
                body.enabled=controller; hand.gameObject.SetActive(unworn); galleryCloseup=closeup;
                Time.timeScale=timeScale; UnityEngine.Random.state=seed;
            }
        }

        void VerifyHeldWork(WaxField samples,Transform camera,StringBuilder report)
        {
            const float dt=1f/120;
            int before=samples.Revision,first=-1,last=-1;
            var worker=economy.Get(net.LocalPlayerId);
            long initialAction=worker.LastAction;
            for(int i=0;i<165;i++)
            {
                rig.transform.position=new Vector3(5.5f+i*.010f,.04f,4.25f);
                camera.LookAt(rig.transform.position+new Vector3(0,-.05f,1.45f));
                rig.WorkInput(i==0,i<150);
                int prior=samples.Revision;
                shiftCheckSeconds+=dt; rig.AdvanceHands(dt);
                if(prior==samples.Revision) continue;
                if(first<0) first=i;
                else if(i-last<14 || i-last>16) throw new InvalidDataException("Halten hat den 8-Hz-Arbeitstakt verloren.");
                last=i;
            }
            if(first<0 || last>=150 || samples.Revision-before!=9 || worker.LastAction!=initialAction+9)
                throw new InvalidDataException("1,25 Sekunden gehaltene Arbeit ergaben "+(samples.Revision-before)+" Kontakte.");
            int after=samples.Revision;
            rig.CancelWork(); rig.WorkInput(true,true); rig.AdvanceHands(dt);
            SetPage(Page.Pause); rig.AdvanceHands(.6f); SetPage(Page.Game);
            rig.WorkInput(true,true); rig.AdvanceHands(dt); Equip(0); rig.AdvanceHands(.6f); rig.AdvanceHands(.6f);
            if(samples.Revision!=after || rig.Switching || worker.LastAction!=initialAction+9)
                throw new InvalidDataException("Veralteter Arbeitsauftrag nach Pause oder Werkzeugwechsel.");
            report.AppendLine("Sechs Einzeltipps, jeweils nach einem Bild losgelassen. Jeder Tipp löste genau einen bestätigten Schichtbefehl beim Wachskontakt aus. Beim Gedrückthalten neun bestätigte Kontakte in 1,25 s, ab dem ersten alle 125 ms. Pause und Wechsel verwerfen den vorgemerkten Schnitt.");
        }
    }
}
