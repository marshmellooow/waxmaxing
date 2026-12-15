using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator HonoursFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            string id=net.LocalPlayerId;
            var original=localLook;
            if(honours!=0 || !CanWear(3)) throw new InvalidDataException("Leeres Profil.");
            for(int i=0;i<4;i++) economy.PickBlossoms(id,i,i==3?3:7);
            RevierHonours();
            if(economy.Blossoms!=11 || CanWear(BeeHat)) throw new InvalidDataException("Blüten vor der Schwelle.");
            OpenWardrobe(Page.Game);
            for(int body=0;body<2;body++)
            {
                closeup=true; FrameLook(); sampledFittingClock=.5f;
                for(int hat=BeeHat;hat<=CrownHat;hat++)
                {
                    var model=new WorkerLook(body,(hat+2)%6,body*3,body*4+1,hat);
                    FitModel(model); TurnLook(body==0?9:-28);
                    AnimateFitting();
                    if(WearLook() || !original.Equals(localLook) || !WorkerLook.Load(profile).Equals(original))
                        throw new InvalidDataException("Die Anprobe speichert vor der Freischaltung.");
                    var skin=mannequin.GetComponentInChildren<SkinnedMeshRenderer>();
                    var mount=Array.Find(skin.bones,b=>b.name=="Head").Find("Helmhalter");
                    if(mount.GetComponentsInChildren<MeshRenderer>().Length!=1)
                        throw new InvalidDataException("Mehrfacher Kopfschmuck.");
                    yield return GalleryFrame(dir,"01-Anprobe-"+body+"-"+hat+".png",report);
                }
            }
            CloseWardrobe();
            economy.PickBlossoms(id,3,7);
            developerTest=true;
            RevierHonours(); Award(CrownHat);
            developerTest=false;
            if(honours!=0 || economy.Blossoms!=12) throw new InvalidDataException("Testmodus.");
            GoldFrame();
            if(!CanWear(BeeHat) || ReadHonours()!=(1<<BeeHat)) throw new InvalidDataException("Erste Auszeichnung.");
            noticeUntil=0; HonourMessage();
            yield return GalleryFrame(dir,"02-Bluetensammler.png",report);
            noticeUntil=0;
            OpenWardrobe(Page.Game);
            var look=new WorkerLook(1,1,1,4,BeeHat);
            FitModel(look); TurnLook(19);
            yield return GalleryFrame(dir,"03-Freigespielt.png",report);
            if(!WearLook() || !WorkerLook.Load(profile).Equals(look)) throw new InvalidDataException("Anlegen.");
            EndSession();
            // The profile also needs to survive a corrupted newer award file.
            Award(RadioHat); Award(RaceHat); Award(CrownHat);
            honours=0; InitHonours();
            if(honours!=240) throw new InvalidDataException("Profilwechsel.");
            File.WriteAllText(HonoursPath,"defekt");
            honours=0; InitHonours();
            if(honours!=112 || CanWear(CrownHat)) throw new InvalidDataException("Sicherung.");
            Award(CrownHat);
            if(ReadHonours()!=240) throw new InvalidDataException("Erneute Freischaltung.");
            report.AppendLine("Vier Erfolge und acht reale Anproben. Sperre bei elf Blüten und im Testmodus. Zwölfte Blüte, Anlegen, Neustart und Wiederherstellung aus gültiger Sicherung geprüft.");
        }
    }
}
