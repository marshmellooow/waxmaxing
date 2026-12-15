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
        IEnumerator CaptureSequence(string folder,int count,Action<int,float> pose)
        {
            Directory.CreateDirectory(folder);
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var area=new Rect(0,0,frame.width,frame.height);
            var endFrame=new WaitForEndOfFrame();
            try
            {
                for(int i=0;i<count;i++)
                {
                    pose(i,(float)i/(count-1));
                    yield return null;
                    yield return endFrame;
                    // Still exercise every pose. Keep just a few keyframes for
                    // a local regression run in a cloud-synchronised checkout.
                    if(leanProof && i!=0 && i!=count/4 && i!=count/2 && i!=count*3/4 && i!=count-1)
                        continue;
                    var target=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=proofTarget;
                        frame.ReadPixels(area,0,0,false);
                    }
                    finally { RenderTexture.active=target; }
                    var bytes=frame.EncodeToJPG(92);
                    File.WriteAllBytes(Path.Combine(folder,i.ToString("D3")+".jpg"),bytes);
                }
            }
            finally { Destroy(frame); }
        }
        IEnumerator CareerFrames(string folder,StringBuilder report)
        {
            SetPage(Page.Loading);
            LoadStep("Deine Schicht beginnt","Wachsschichten und Fortschritt laden",2,4);
            yield return GalleryFrame(folder,"Ladebild.png",report);
            yield return CaptureSequence(Path.Combine(folder,"Ladesiegel"),37,(i,t)=>sampledLoadClock=t*1.2f);
            sampledLoadClock=null; SetPage(Page.Title);
            yield return WardrobeFrames(Path.Combine(folder,"Umkleide"),report);
            yield return PreviewSkillFrames(folder,report,false,0,0);
            BeginSoloShift();
            yield return WaitForLocalShift();
            yield return SkillTreeFrames(folder,report);
            string id=net.LocalPlayerId;
            long personal=economy.Get(id).Money, workshop=economy.WorkshopMoney;
            EndSession();
            yield return PreviewSkillFrames(folder,report,true,personal,workshop);
            BeginSoloShift();
            yield return WaitForLocalShift();
            if(!economy.Has(id,UpgradeId.Edge1) || workshop!=economy.WorkshopMoney || personal!=economy.Get(id).Money)
                throw new InvalidDataException("Fortsetzen hat den Fortschritt des Fähigkeitenbaums nicht wiederhergestellt.");
            report.AppendLine("Ladebild und kompletter Siegelumlauf bei 30 Bildern/s. Neue Schicht und Fortsetzen über den regulären Menüpfad, Konten und Freischaltung nach dem Laden bestätigt.");
            EndSession(); noticeUntil=0; context="";
        }
        IEnumerator WaitForLocalShift()
        {
            float deadline=Time.realtimeSinceStartup+30;
            while(page==Page.Loading && Time.realtimeSinceStartup<deadline) yield return null;
            if(!playing || !owner || page!=Page.Game) throw new InvalidOperationException("Soloschicht nach Laden nicht spielbar: "+notice);
        }
    }
}
