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
        IEnumerator InterfaceFrames(string dir,StringBuilder report)
        {
            string folder=Path.Combine(dir,"Oberflaeche");
            Directory.CreateDirectory(folder);
            if(!wordmark || !shiftPainting) throw new InvalidOperationException("Titelillustration oder Schriftzug fehlt.");
            if(Stage>=6)
            {
                if(rig.Eye.cullingMask!=0) throw new InvalidOperationException("Verdecktes Revier wird mitgezeichnet.");
                var previous=sampledSteadyUi;
                try
                {
                    for(int i=0;i<2;i++)
                    {
                        sampledSteadyUi=i==1;
                        Color32[] first=null,last=null;
                        yield return CaptureFrame(folder,"00-Ofen-"+i+"a.png",p=>first=p);
                        yield return new WaitForSecondsRealtime(.42f);
                        yield return CaptureFrame(folder,"00-Ofen-"+i+"b.png",p=>last=p);
                        int lit=0,labels=0;
                        for(int y=0;y<720;y++) for(int x=0;x<1280;x++)
                        {
                            int pixel=y*1280+x;
                            if(PixelDistance(first[pixel],last[pixel])<3) continue;
                            if(x>=612 && x<1000) lit++;
                            if(x>=60 && x<=460 && y>=70 && y<600) labels++;
                        }
                        if(labels>0 || (i==0 && lit<65) || (i==1 && lit>0))
                            throw new InvalidOperationException("Bewegung im Titel "+i+" / "+lit+" / "+labels);
                        report.AppendLine("Titel, ruhige Effekte "+(i==1)+". Geänderte Pixel im Ofenbereich "+lit+", auf den Schaltflächen "+labels+".");
                    }
                }
                finally { sampledSteadyUi=previous; }
            }
            SetPage(Page.Lobby);
            yield return GalleryFrame(folder,"01-Koop.png",report);
            SetPage(Page.Settings);
            for(int tab=0;tab<3;tab++)
            {
                settingsTab=tab;
                yield return GalleryFrame(folder,new[]{"02-Bild.png","03-Ton.png","04-Bedienung.png"}[tab],report);
            }
            settingsTab=0;
            StartOwner();
            if(!owner || !playing) throw new InvalidOperationException("Offline-Schicht für die UI-Prüfung fehlt.");
            var account=economy.Get(net.LocalPlayerId);
            account.Money=320*Economy.Coin;
            economy.CreditWax(net.LocalPlayerId,0,account.Capacity*2/3);
            var body=rig.GetComponent<CharacterController>();
            body.enabled=false;
            rig.transform.position=Workshop.Terminal+new Vector3(0,-Workshop.Terminal.y,1.58f);
            rig.Eye.transform.LookAt(Workshop.Terminal);
            SetPage(Page.Shop);
            Send(Act.Buy,(int)UpgradeId.Scraper);
            if(!economy.Has(net.LocalPlayerId,UpgradeId.Scraper)) throw new InvalidOperationException("Werkbank-Kauf nicht bestätigt.");
            noticeUntil=0;
            yield return GalleryFrame(folder,"05-Werkbank.png",report);
            if(rig.Eye.cullingMask==0) throw new InvalidOperationException("Revier nach dem Titelmenü ausgeblendet.");
            commonShop=true;
            yield return GalleryFrame(folder,"06-Werkstattausbau.png",report);
            commonShop=false;
            SetPage(Page.Pause);
            yield return GalleryFrame(folder,"07-Pause.png",report);
            SetPage(Page.Game);
            rig.ResetToDeck();
            context="";
            yield return new WaitForSecondsRealtime(.75f);
            Color32[] before=null,after=null;
            yield return CaptureFrame(folder,"08-Wachsfuellung.png",pixels=>before=pixels);
            yield return new WaitForSecondsRealtime(.9f);
            yield return CaptureFrame(folder,"09-Wachsfuellung-in-Ruhe.png",pixels=>after=pixels);
            int moved=0;
            for(int y=37;y<=45;y++) for(int x=52;x<220;x++)
                if(PixelDistance(before[y*1280+x],after[y*1280+x])>3) moved++;
            if(!StillWax && moved<40 || StillWax && moved>12)
                throw new InvalidOperationException("Wachsoberfläche bei konstantem Füllstand prüfen: "+moved);
            report.AppendLine("Inventar während der Messung "+Wu(account.Inventory)+" WU. Im Inneren der Füllung änderten sich "+moved+" Pixel. Ruhige Effekte: "+StillWax+".");
            yield return PourFrames(folder,report);
            SetPage(Page.Finished);
            noticeUntil=0;
            yield return GalleryFrame(folder,"10-Abschluss.png",report);
            EndSession();
            noticeUntil=0; firstCut=false; context="";
        }
    }
}
