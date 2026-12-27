using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Network;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool samplingOpening,openingRan;

        IEnumerator CheckOpeningProfile()
        {
            var other=new GameObject("Profilprüfung").AddComponent<CoopSession>();
            try
            {
                var abandoned=other.PrepareProfile(profile);
                other.Close();
                while(!abandoned.IsCompleted) yield return null;
                VerifyShift(!abandoned.IsFaulted && other.LocalPlayerId==null,"Profil nach Abbruch übernommen");

                // Hold the synthetic profile open exclusively for one failed attempt.
                using(File.Open(Path.Combine(profile,"coop-profile.key"),FileMode.Open,FileAccess.Read,FileShare.None))
                {
                    var locked=other.PrepareProfile(profile);
                    while(!locked.IsCompleted) yield return null;
                    bool rejected=false;
                    try { other.ConfigurePrepared(null,null,null,null); }
                    catch(IOException) { rejected=true; }
                    VerifyShift(rejected && other.LocalPlayerId==null,"Gesperrtes Profil übernommen");
                }

                var retry=other.PrepareProfile(profile);
                while(!retry.IsCompleted) yield return null;
                VerifyShift(other.LocalPlayerId==null,"Profil vor der Übergabe aktiv");
                other.ConfigurePrepared(null,null,null,null);
                other.Close();
                VerifyShift(other.LocalPlayerId==net.LocalPlayerId,"Profil beim erneuten Öffnen gewechselt");

                // Simulate files that were invisible along with the locked profile.
                string original=profile;
                try
                {
                    profile=Path.Combine(original,"Wiederholung");
                    Directory.CreateDirectory(Path.GetDirectoryName(QuarryPath(7)));
                    File.WriteAllBytes(QuarryPath(7),System.Array.Empty<byte>());
                    var outfit=new WorkerLook(1,2,3,4);
                    outfit.Save(profile);
                    ReadRecoveredProfile();
                    VerifyShift(quarryNumber==7 && savePath==QuarryPath(7) && localLook.Equals(outfit),
                        "Revier oder Arbeitskleidung nach wiederhergestelltem Ordnerzugriff fehlt");
                }
                finally { profile=original; ReadRecoveredProfile(); }
            }
            finally { Destroy(other.gameObject); }
        }

        IEnumerator OpeningFrames(string dir,StringBuilder report)
        {
            VerifyShift(openingRan && opening==null && page==Page.Title && !AudioListener.pause &&
                AudioListener.volume==0 && !playing && !File.Exists(savePath),"Vorspann oder Übergang zum Titel fehlt");
            yield return CheckOpeningProfile();
            report.AppendLine("Profilstart · Abbruch, Dateisperre, Identität, Revier und Kleidung nach erneutem Öffnen.");
            samplingOpening=true;
            showFps=false;
            BeginOpening();
            VerifyShift(opening!=null && AudioListener.pause && !opening.CanLoad,"Vorspann nicht bereit");
            void Step(int frame,bool ready)
            {
                opening.Advance((frame-opening.Index)/60f,ready,false);
                VerifyShift(opening.Index==frame,"Unerwartetes Einzelbild "+opening.Index+" statt "+frame);
            }
            int Lime(Color32[] pixels)
            {
                int count=0;
                foreach(var c in pixels) if(c.g>150 && c.g>c.r+23 && c.r>c.b+55) count++;
                return count;
            }
            Step(18,false);
            yield return CaptureFrame(dir,"01-Anfang.png",p=>VerifyShift(Lime(p)>3000 && p[0].g<3,"Einzelbuchstabe fehlt"));
            Step(65,false);
            yield return CaptureFrame(dir,"02-Durchgang.png",p=>{
                int paper=0;
                foreach(var c in p) if(c.b>190 && c.r>200 && c.g>200) paper++;
                VerifyShift(Lime(p)>40000 && paper>300,"Heller Schriftzug im Durchgang fehlt");
            });
            Step(94,false);
            yield return CaptureFrame(dir,"03-Raster.png",p=>VerifyShift(Lime(p)>5000,"Schriftraster fehlt"));
            Step(150,false);
            VerifyShift(opening.CanLoad && !opening.Done,"Ladefenster verpasst");
            int held=0;
            yield return CaptureFrame(dir,"04-Studio.png",p=>{
                held=Lime(p);
                VerifyShift(held>55000 && held<102000 && p[0].g<3,"Logo oder schwarzer Hintergrund fehlt");
            });
            if(!leanProof)
            {
                foreach(int width in new[]{960,1680})
                {
                    Screen.SetResolution(width,720,FullScreenMode.Windowed);
                    yield return WaitForSkillFrameSize(width,720);
                    yield return CaptureFrame(dir,"04-Studio-"+width+".png",p=>{
                        int expected=Mathf.RoundToInt(held*Mathf.Pow(Mathf.Min(1,width/1280f),2));
                        VerifyShift(Mathf.Abs(Lime(p)-expected)<expected*.05f && p[0].g<3,
                            "Logo verzerrt oder beschnitten bei Breite "+width);
                    });
                }
                Screen.SetResolution(1280,720,FullScreenMode.Windowed);
                yield return WaitForSkillFrameSize(1280,720);
            }
            opening.Advance(10,false,false);
            VerifyShift(opening.Index==221 && !opening.Done,"Übergang vor fertigem Menü");
            Step(263,true);
            yield return CaptureFrame(dir,"05-Ausgang.png",p=>{
                int scene=0;
                for(int y=200;y<520;y+=2) for(int x=300;x<980;x+=2)
                {
                    var c=p[y*1280+x];
                    if(c.r>25 && c.b>10) scene++;
                }
                VerifyShift(scene>25000 && Lime(p)>35000,"Durchblick auf das echte Menü fehlt");
            });
            Step(267,true);
            yield return CaptureFrame(dir,"06-Menue.png",p=>VerifyShift(Lime(p)<5000,"Vorspann verdeckt den Titel"));
            if(!leanProof)
            {
                Screen.SetResolution(1680,720,FullScreenMode.Windowed);
                yield return WaitForSkillFrameSize(1680,720);
                yield return CaptureFrame(dir,"06-Breitbild.png",p=>{
                    int sides=0;
                    for(int y=30;y<690;y++)
                        if(p[1680*y+12].r>10 && p[1680*y+1667].r>10) sides++;
                    VerifyShift(sides>300,"Schwarze Ränder nach dem Übergang");
                });
                Screen.SetResolution(1280,720,FullScreenMode.Windowed);
                yield return WaitForSkillFrameSize(1280,720);
            }
            opening.Advance(.1f,true,false);
            VerifyShift(opening.Done,"Vorspann endet nicht");
            FinishOpening();

            // Skip over the new-save button and release on the title.
            BeginOpening();
            var plus=new Vector2(412,393);
            yield return ProofPress(plus,true);
            opening.Advance(.01f,false,gamepad.Press(WorkshopPad.Key.A));
            VerifyShift(opening.CanLoad && opening.Done,"Überspringen per Controller fehlt");
            FinishOpening();
            yield return ProofPress(plus,false);
            gamepad.Clear();
            VerifyShift(page==Page.Title && !playing && !File.Exists(savePath),"Überspringen hat eine Schicht gestartet");

            ShiftPrefs.SetInt("look.steadyLight",1);
            BeginOpening();
            opening.Advance(.7f,true,false);
            VerifyShift(opening.CanLoad && opening.Index==150,"Ruhiger Auftakt bewegt sich");
            yield return CaptureFrame(dir,"07-Ruhig.png",p=>VerifyShift(Lime(p)==held,"Standbild weicht vom Logo ab"));
            opening.Advance(1,true,false);
            VerifyShift(opening.Done,"Standbild endet nicht");
            FinishOpening();
            ShiftPrefs.DeleteKey("look.steadyLight");
            samplingOpening=false;
            VerifyShift(!AudioListener.pause && AudioListener.volume==0 && opening==null,"Ton oder Druckbogen nicht freigegeben");
            yield return PadClick(155,626);
            VerifyShift(page==Page.Settings,"Menü nach Vorspann nicht bedienbar");
            SetPage(Page.Title);
            VerifyShift(opening==null,"Vorspann bei Menürückkehr wiederholt");
            report.AppendLine("Studioauftakt · Start, Raster, kalter Start, Durchblick, Überspringen, ruhiges Licht, Rückkehr zum Titel.");
        }
    }
}
