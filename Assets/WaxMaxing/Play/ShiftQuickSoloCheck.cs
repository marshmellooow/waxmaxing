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
        IEnumerator QuickSoloFrames(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && Stage>=6 && page==Page.Title &&
                !playing && quarryNumber==1 && !File.Exists(savePath) && !File.Exists(savePath+".bak"),
                "Schnellstart benötigt ein leeres Bildtestprofil");
            showFps=false;
            UnityEngine.Random.InitState(64507);
            var plus=new Vector2(412,393);
            var resume=new Vector2(224,393);
            string id=net.LocalPlayerId;
            yield return PadClick(plus.x,plus.y);
            yield return WaitForLocalShift();
            VerifyShift(quarryNumber==1 && !networked && File.Exists(savePath) && GameSave.Load(savePath).Seed==field.Seed,
                "Das Plus muss bereits vor dem ersten Abbau speichern");
            int seed=field.Seed;
            economy.CreditWax(id,0,1234);
            EndSession();
            string first=savePath;
            var bytes=File.ReadAllBytes(first);
            var written=File.GetLastWriteTimeUtc(first);
            gamepad.Clear();
            yield return CaptureFrame(dir,"01-Fortsetzen.png",pixels=>{
                int ink=0;
                for(int y=381;y<=404;y++) for(int x=400;x<=423;x++)
                    if(PixelDistance(pixels[(719-y)*1280+x],(Color32)Gold)<65) ink++;
                VerifyShift(ink>30,"Goldenes Plus fehlt neben Fortsetzen");
            });

            // Releasing over the adjacent button must never issue either command.
            yield return ProofPress(plus,true);
            yield return ProofPress(resume,false);
            VerifyShift(page==Page.Title && !playing && !File.Exists(QuarryPath(2)),
                "Loslassen über der Nachbartaste hat eine Schicht gestartet");
            padCursor=plus;
            yield return GalleryFrame(dir,"02-Neue-Soloschicht.png",report);
            yield return PadClick(plus.x,plus.y);
            yield return WaitForLocalShift();
            VerifyShift(quarryNumber==2 && !networked && savePath==QuarryPath(2) &&
                field.Seed!=seed && economy.Get(id).Inventory==0 && GameSave.Load(savePath).Seed==field.Seed,
                "Das Plus hat kein eigenes zweites Revier angelegt");
            economy.CreditWax(id,1,2345);
            int next=field.Seed;
            EndSession();
            gamepad.Clear();
            yield return GalleryFrame(dir,"03-Zweites-Revier.png",report);
            yield return PadClick(resume.x,resume.y);
            yield return WaitForLocalShift();
            VerifyShift(quarryNumber==2 && field.Seed==next && economy.Get(id).Inventory==2345 &&
                !File.Exists(QuarryPath(3)),"Fortsetzen muss genau das zweite Revier laden");
            EndSession();
            gamepad.Clear();
            VerifyShift(File.GetLastWriteTimeUtc(first)==written && bytes.SequenceEqual(File.ReadAllBytes(first)) &&
                GameSave.Load(first).Game.Get(id).Inventory==1234,"Erster Spielstand wurde verändert");
            report.AppendLine("Titelmenü per Controller. Plus auf leerem Profil und neben Fortsetzen, automatisches sofortiges Speichern, Abbruch beim Ziehen, unabhängige Reviere und Fortsetzen geprüft. Erster Spielstand bytegleich und unveränderte Schreibzeit.");
        }
    }
}
