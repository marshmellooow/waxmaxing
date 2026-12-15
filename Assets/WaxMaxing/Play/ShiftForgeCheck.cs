using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly BladeProfile TestFork=default(BladeProfile).WithCell(1,1,true).WithCell(1,2,true)
            .WithCell(5,1,true).WithCell(5,2,true);

        IEnumerator ForgePair(bool leader)
        {
            string local=net.LocalPlayerId;
            if(leader)
            {
                var guest=peers.Keys.Single();
                yield return CrewWait(()=>CrewMark("blade-remote"),"Drehversuch fern vom Ofen");
                long sequenceFromGuest=long.Parse(File.ReadAllText(Path.Combine(crewDirectory,"blade-remote")));
                yield return CrewWait(()=>economy.Get(guest).LastAction>=sequenceFromGuest,"Eingang des Gasts am Host");
                if(!economy.Get(guest).Blade.IsEmpty) throw new InvalidDataException("Fernguss angenommen.");
                CrewWrite("blade-rejected","ok");
                yield return CrewWait(()=>economy.Get(guest).Blade.Bits==TestFork.Bits && CrewMark("blade-cut"),"geformte Gastklinge");
                if(!economy.Get(local).Blade.IsEmpty || economy.LastCasting.Bits!=TestFork.Bits ||
                    File.ReadAllText(Path.Combine(crewDirectory,"blade-cut"))!=QuarryFingerprint())
                    throw new InvalidDataException("Klinge oder Gelände nach Gastarbeit uneinheitlich.");
                yield return CrewWait(()=>peers[guest].Tool && peers[guest].Tool.GetComponent<ForgeTool>()!=null,
                    "sichtbare Gastklinge");
                yield return CrewWalk(new Vector3(4.8f,0,-3.93f));
                Send(Act.CastBlade,economy.LastCasting.Bits);
                if(economy.Get(local).Blade.Bits!=TestFork.Bits) throw new InvalidDataException("Werkstattabdruck fehlt.");
                CrewWrite("blade-field",QuarryFingerprint());
            }
            else
            {
                Send(Act.CastBlade,TestFork.Bits);
                CrewWrite("blade-remote",sequence.ToString());
                yield return CrewWait(()=>CrewMark("blade-rejected"),"zurückgewiesener Fernguss");
                yield return CrewWalk(new Vector3(4.8f,0,-3.93f));
                Send(Act.CastBlade,TestFork.Bits);
                yield return CrewWait(()=>economy.Get(local).Blade.Bits==TestFork.Bits,"Bestätigung der Gastklinge");
                yield return CrewWalk(new Vector3(7.1f,0,-.45f));
                rig.Eye.transform.LookAt(new Vector3(7.125f,-.12f,.88f));
                int before=field.Revision;
                Send(Act.Cut,0);
                yield return CrewWait(()=>field.Revision>before && economy.Get(local).Inventory>0,"Abbau mit der Gastklinge");
                CrewWrite("blade-cut",QuarryFingerprint());
                yield return CrewWait(()=>CrewMark("blade-field") && economy.Get(economy.HostId).Blade.Bits==TestFork.Bits,
                    "am Host gegossene Werkstattform");
            }
        }

        void CheckForgeFraming()
        {
            float width=canvasW,height=canvasH;
            var camera=rig.Eye;
            try
            {
                foreach(float aspect in new[]{1.25f,4f/3,1.6f,16f/9,21f/9})
                {
                    camera.aspect=aspect;
                    canvasW=Mathf.Max(1000,720*aspect);canvasH=canvasW/aspect;
                    PoseForgeCamera();
                    var panel=ForgePanel;
                    for(int i=0;i<MouldFill.Size;i++)
                    {
                        var centre=ForgeFrame.Centre(i);
                        var p=camera.WorldToViewportPoint(ForgeBed.transform.TransformPoint(centre));
                        var mouse=new Vector2(p.x*canvasW,(1-p.y)*canvasH);
                        VerifyShift(p.z>0 && mouse.x>panel.xMax && mouse.x<canvasW && mouse.y>0 && mouse.y<canvasH &&
                            BedPosition(panel,mouse,ForgeFrame.Face,out var pos) && (pos-centre).sqrMagnitude<.000002f,
                            "Formfeld nicht erreichbar · "+i+" / "+aspect+" / "+mouse);
                    }
                    for(int s=-1;s<=1;s+=2) for(int z=-1;z<=1;z+=2)
                    {
                        var edge=new Vector3(s*.43f,ForgeFrame.Face,z*.243f);
                        var p=camera.WorldToViewportPoint(ForgeBed.transform.TransformPoint(edge));
                        VerifyShift(p.x*canvasW>panel.xMax+10 && p.x*canvasW<canvasW-10 && p.y>.04f && p.y<.96f,
                            "Plattenrand verdeckt · "+aspect+" / "+p);
                    }
                }
            }
            finally {camera.ResetAspect();canvasW=width;canvasH=height;PoseForgeCamera();}
        }

        IEnumerator ForgeFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            var local=net.LocalPlayerId;
            var body=rig.GetComponent<CharacterController>();
            body.enabled=false;
            teachPlayer=false;
            rig.transform.position=new Vector3(4.8f,.02f,-3.7f);
            rig.Eye.transform.LookAt(Workshop.Furnace);
            VerifyShift(UseForge() && ForgeEditing && forgeAtKiln && forgeShape.IsEmpty,"Am leeren Ofen direkt formen");
            CheckForgeFraming();
            float firstY=ForgePanel.y;
            yield return PadClick(76,firstY+284);
            VerifyShift(forgeShape.Bits==WorkshopPatterns.Samples[0].Bits && crucible.Pockets==2,"Vorlagenstempel");
            yield return PadClick(79,firstY+159);
            VerifyShift(forgeShape.IsEmpty,"Stempel zurücknehmen");
            yield return PadClick(259,firstY+158);
            VerifyShift(forgeShape.Bits==WorkshopPatterns.Samples[0].Bits,"Stempel wiederherstellen");
            int previousRevision=field.Revision,previousLoad=economy.Get(local).Inventory;
            long previousMoney=economy.Get(local).Money;
            yield return PadClick(242,firstY+417);
            VerifyShift(tryingBlade && forgeSample && forgeSample.Removed==0,"Probestück aufsetzen");
            Vector2 Tile(int row)
            {
                var p=forgeSample.transform.TransformPoint(ForgeSample.Centre(10,row));
                var v=rig.Eye.WorldToScreenPoint(p);
                return new Vector2(v.x,Screen.height-v.y);
            }
            yield return ProofPress(Tile(1),true);
            for(int i=1;i<10;i++)
            {
                ReelPointer(Tile(i),true);
                yield return new WaitForSecondsRealtime(.134f);
            }
            yield return GalleryFrame(dir,"00a-Probeschnitt.png",report);
            yield return ProofPress(Tile(9),false);
            int low=0,gap=0,high=0;
            for(int i=0;i<ForgeSample.Deep;i++)
            {
                low+=forgeSample.Missing(8,i);
                gap+=forgeSample.Missing(10,i);
                high+=forgeSample.Missing(12,i);
            }
            VerifyShift(low>0 && high>0 && gap==0 && forgeSample.Removed>0 && field.Revision==previousRevision &&
                economy.Get(local).Inventory==previousLoad && economy.Get(local).Money==previousMoney && economy.LastCasting.IsEmpty,
                "Probeschnitt · "+low+" / "+gap+" / "+high);
            report.AppendLine("Probestück, Dichte links / Mitte / rechts "+low+" / "+gap+" / "+high+". Inventar, Kasse und Revier unverändert.");
            yield return PadClick(104,ForgePanel.y+300);
            VerifyShift(forgeSample.Removed==0 && forgeSample.Hits==0,"Probestück auffrischen");
            yield return PadClick(104,ForgePanel.y+366);
            VerifyShift(!tryingBlade && ForgeEditing && forgeShape.Bits==WorkshopPatterns.Samples[0].Bits,"Entwurf nach Probe");
            yield return PadClick(87,firstY+454);
            VerifyShift(HandCasting && !forgeHolding,"Ohne Feldabdruck gussbereit");
            yield return PadClick(87,ForgePanel.y+282);
            for(int i=0;i<92 && crucible.Fraction<.15f;i++) yield return null;
            VerifyShift(forgeAssisted && crucible.Fraction>0 && !crucible.Full,"Automatik bis zur ersten Mulde");
            yield return PadClick(93,ForgePanel.y+284);
            VerifyShift(!forgeAssisted && economy.LastCasting.IsEmpty,"Automatik pausiert");
            yield return PadClick(89,ForgePanel.y+334);
            VerifyShift(ForgeEditing && crucible.Fraction==0 && !forgePress.Flowing && economy.LastCasting.IsEmpty,"Guss verwerfen");
            SetPage(Page.Game); gamepad.Clear();
            rig.transform.position=new Vector3(6.125f,.02f,-.58f);
            var benchWax=new Vector3(6.125f,-.04f,.84f);
            surface.Flush(); Physics.SyncTransforms();
            rig.Eye.transform.LookAt(benchWax);
            if(!UseForge() || page!=Page.Forge) throw new InvalidDataException("Am sichtbaren Wachs lässt sich kein Rahmen aufsetzen.");
            CheckForgeFraming();
            report.AppendLine("28 Zielpunkte im Ofen und im Feld bei 5:4, 4:3, 16:10, 16:9 und 21:9 erreichbar. Alle Ecken frei.");
            void Scratch(int x,int row,EventType type,int button)
            {
                var sample=forgeFieldFrame.transform.TransformPoint(new Vector3(
                    ((x+.5f)/BladeProfile.Columns-.5f)*ForgeFrame.Width,ForgeFrame.Face,
                    ((row+.5f)/BladeProfile.Rows-.5f)*ForgeFrame.Length));
                var projected=rig.Eye.WorldToScreenPoint(sample);
                var cursor=new Vector2(projected.x*canvasW/Screen.width,canvasH-projected.y*canvasH/Screen.height);
                var evt=new Event {type=type,button=button,mousePosition=cursor};
                ForgeCarveInput(ForgePanel,evt);
            }
            Scratch(0,0,EventType.MouseDown,0);
            Scratch(6,3,EventType.MouseDrag,0);
            Scratch(6,3,EventType.MouseUp,0);
            VerifyShift(crucible.Pockets==1 && forgeShape.CellCount==10,"Diagonale in einem Zug bildet einen Kanal");
            Scratch(6,3,EventType.MouseDown,1);
            Scratch(0,0,EventType.MouseDrag,1);
            Scratch(0,0,EventType.MouseUp,1);
            VerifyShift(forgeShape.IsEmpty,"Rückweg füllt den Kanal");
            Scratch(0,0,EventType.MouseDown,0);Scratch(0,0,EventType.MouseUp,0);
            Scratch(1,1,EventType.MouseDown,0);Scratch(1,1,EventType.MouseUp,0);
            VerifyShift(crucible.Pockets==2,"Einzeln gesetzte Mulden bleiben getrennt");
            StepMould(false);StepMould(false);
            report.AppendLine("Durchgezogene Diagonale bildet einen Kanal, zwei diagonal gesetzte Einzelpunkte bleiben getrennt.");
            var stroke=new[]{new Vector2Int(1,0),new Vector2Int(1,1),new Vector2Int(2,1),new Vector2Int(2,2),
                new Vector2Int(3,2),new Vector2Int(4,2),new Vector2Int(5,2),new Vector2Int(5,3)};
            yield return CaptureSequence(Path.Combine(dir,"Ritzen"),48,(i,t)=>{
                int n=i/5;
                if(i%5!=0 || n>=stroke.Length) return;
                Scratch(stroke[n].x,stroke[n].y,n==0?EventType.MouseDown:EventType.MouseDrag,0);
            });
            Scratch(5,3,EventType.MouseUp,0);
            if(forgeShape.CellCount<stroke.Length) throw new InvalidDataException("Gezogene Hakenform unvollständig.");
            int drawn=forgeShape.Bits;
            StepMould(false);VerifyShift(forgeShape.IsEmpty,"Ein Schritt für den gesamten Strich");
            StepMould(true);VerifyShift(forgeShape.Bits==drawn,"Strich wiederherstellen");
            yield return GalleryFrame(dir,"00b-Freihandschnitt.png",report);
            foreach(var cell in stroke)
            { Scratch(cell.x,cell.y,EventType.MouseDown,1); Scratch(cell.x,cell.y,EventType.MouseUp,1); }
            forgeMirror=true;
            Scratch(1,1,EventType.MouseDown,0);
            Scratch(1,2,EventType.MouseDrag,0);
            Scratch(1,2,EventType.MouseUp,0);
            VerifyShift(forgeShape.Bits==TestFork.Bits,"Beidseitiger Schnitt");
            forgeMirror=false;
            Scratch(3,3,EventType.MouseDown,0); Scratch(3,3,EventType.MouseUp,0);
            Scratch(3,3,EventType.MouseDown,1); Scratch(3,3,EventType.MouseUp,1);
            if(forgeShape.Bits!=TestFork.Bits) throw new InvalidDataException("Die Reißnadel zeichnet den Mausweg nicht korrekt.");
            yield return GalleryFrame(dir,"01-Abdruck.png",report);
            TakeForgeImprint();
            if(page!=Page.Game) throw new InvalidDataException("Abdruck lässt sich nicht mitnehmen.");
            rig.transform.position=new Vector3(4.8f,.02f,-3.7f);
            rig.Eye.transform.LookAt(Workshop.Furnace);
            if(!UseForge() || page!=Page.Forge) throw new InvalidDataException("Am Ofen lässt sich der Guss nicht öffnen.");
            yield return GalleryFrame(dir,"02-Gussbereit.png",report);
            Vector2 MouldPoint(int col)
            {
                var drop=ForgeFrame.Centre(7+col);drop.y=.052f;
                var screen=rig.Eye.WorldToScreenPoint(forgePress.transform.TransformPoint(drop));
                return new Vector2(screen.x,Screen.height-screen.y);
            }
            yield return ProofPress(MouldPoint(1),true);
            for(int i=0;i<96 && crucible.Fraction<.17f;i++) yield return null;
            VerifyShift(forgePourHeld && forgePress.Flowing && crucible.Fraction>0,"Tiegel kippt über der Kerbe");
            yield return GalleryFrame(dir,"02a-Eingiessen.png",report);
            yield return ProofPress(MouldPoint(1),false);
            float stopped=crucible.Fraction;
            yield return new WaitForSecondsRealtime(.18f);
            VerifyShift(stopped==crucible.Fraction && stopped<=.5f && !forgePress.Flowing && economy.LastCasting.IsEmpty,
                "Loslassen hält den Guss an");
            yield return ProofPress(MouldPoint(1),true);
            for(int i=0;i<94 && crucible.FilledPockets==0;i++) yield return null;
            VerifyShift(crucible.FilledPockets==1 && crucible.Level(7+5)==0 && !forgeAcknowledged,"Zweite Mulde bleibt trocken");
            yield return GalleryFrame(dir,"02b-Eine-Mulde.png",report);
            yield return ProofPress(MouldPoint(5),true);
            for(int i=0;i<110 && !forgeAcknowledged;i++) yield return null;
            yield return ProofPress(MouldPoint(5),false);
            VerifyShift(forgeAcknowledged && crucible.Full && !forgePress.Flowing && recentBlades[0].Bits==TestFork.Bits,"Guss und persönliche Vorlage");
            report.AppendLine("Ofen ohne Abdruck, Stempel, Spiegel, Strichverlauf, Automatik und Abbruch. Gabel im Feld gezeichnet und beide Mulden einzeln mit dem Controller gefüllt.");
            if(economy.Get(local).Blade.Bits!=TestFork.Bits || GameSave.Load(savePath).Game.LastCasting.Bits!=TestFork.Bits)
                throw new InvalidDataException("Der Guss kam nicht gespeichert vom Host zurück.");
            yield return CaptureSequence(Path.Combine(dir,"Klingenguss"),38,(i,t)=>forgeSampleTime=.99f+t*1.14f);
            yield return GalleryFrame(dir,"02c-Ausheben.png",report);
            yield return PadClick(126,ForgePanel.y+334);
            VerifyShift(tryingBlade && forgeAcknowledged && forgeSample.gameObject.activeSelf,"Schneide nach dem Guss testen");
            yield return PadClick(116,ForgePanel.y+362);
            VerifyShift(!tryingBlade && forgeAcknowledged,"Rückkehr zur fertigen Schneide");
            forgeSampleTime=null;
            yield return PadClick(81,ForgePanel.y+374);
            VerifyShift(ForgeEditing && forgeShape.IsEmpty && ShelfVisible,"Neue Form");
            yield return PadClick(89,ForgePanel.y+443);
            VerifyShift(forgeShape.Bits==TestFork.Bits,"Eigene Form wieder abrufen");
            yield return GalleryFrame(dir,"02d-Formenregal.png",report);
            SetPage(Page.Game); gamepad.Clear(); ForgeLateUpdate();
            var custom=rig.Eye.GetComponentsInChildren<ForgeTool>(true);
            if(!custom.Any(t=>t.isActiveAndEnabled)) throw new InvalidDataException("Persönliche Handklinge fehlt.");

            // The production work command casts its rays from the character's eye. Feed a straight,
            // near-vertical stroke through untouched surface and inspect the two banks and centre.
            int startRev=field.Revision,centreX=32;
            bool peeled=false;
            for(int i=0;i<48;i++)
            {
                float z=1.35f+i*.019f;
                rig.transform.position=new Vector3((centreX+.5f)*.25f,.02f,z);
                rig.Eye.transform.LookAt(rig.transform.position+new Vector3(0,-.02f,.07f));
                Send(Act.Cut,0);
                if(!peeled)
                    peeled=surface.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Span der gegossenen Schneide" && r.enabled);
                yield return new WaitForSecondsRealtime(.126f);
            }
            int left=0,right=0,middle=0;
            for(int z=3;z<=14;z++) for(int y=field.ZeroRow-4;y<field.ZeroRow+2;y++)
            for(int x=centreX-3;x<=centreX+3;x++)
            {
                int carved=field.InitialDensity(x,y,z)-field.GetDensity(x,y,z);
                if(x<=centreX-1) left+=carved;
                else if(x>=centreX+1) right+=carved;
                else middle+=carved;
            }
            if(Math.Min(left,right)<120 || middle>Math.Min(left,right)/3 || field.Revision<=startRev || economy.Get(local).Inventory<=0 || !peeled)
                throw new InvalidDataException($"Gabelfurchen links/Mitte/rechts: {left}/{middle}/{right}, Span {peeled}.");
            surface.Flush(); Physics.SyncTransforms();
            rig.transform.position=new Vector3(8.05f,.03f,.16f);
            rig.Eye.transform.LookAt(new Vector3(8.1f,-.1f,2.12f));
            noticeUntil=0;
            yield return GalleryFrame(dir,"03-Schnittspuren.png",report);
            yield return RadioFrames(dir,report);
            if(!Save()) throw new IOException("Klingen-Spielstand fehlt.");
            var original=field.Capture();
            EndSession(); yield return StartQuarryCheck();
            if(economy.Get(local).Blade.Bits!=TestFork.Bits || !original.SequenceEqual(field.Capture()))
                throw new InvalidDataException("Guss oder Schnittspur nach Laden verändert.");
            report.AppendLine($"Kühlrahmen am Wachs, eigener Abdruck am Ofen, gerenderte Handklinge und getrennte Schnittspuren. Abgetragene Dichte links/Mitte/rechts {left}/{middle}/{right}. Form und Gelände nach Laden gültig.");
            var args=Environment.GetCommandLineArgs();
            int n=Array.IndexOf(args,"-waxForgeArchive");
            if(n>=0 && n+1<args.Length)
            {
                var saved=GameSave.Load(args[n+1]);
                if(!saved.Game.FinaleUnlocked || !saved.Game.LastCasting.IsEmpty || !saved.Game.Get(saved.Game.HostId).Blade.IsEmpty)
                    throw new InvalidDataException("Vorheriger Dünen-Spielstand mit falscher Ausrüstung übernommen.");
                report.AppendLine("Dünen-Spielstand aus dem vorigen Windows-Build mit freigegebenem Finale und Werksklinge übernommen.");
            }
        }
    }
}
