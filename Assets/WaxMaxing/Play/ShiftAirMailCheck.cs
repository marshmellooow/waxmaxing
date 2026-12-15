using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator PhotoFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            showFps=teachPlayer=false;
            surface.Flush();
            SetPage(Page.Pause);
            yield return GalleryFrame(dir,"00-Schichtzettel.png",report);
            yield return PortraitCheck(false,dir,report);
            EndSession();
        }

        IEnumerator PortraitCheck(bool group,string dir,StringBuilder report)
        {
            var position=rig.Eye.transform.position;
            var rotation=rig.Eye.transform.rotation;
            float fov=rig.Eye.fieldOfView;
            var accounts=economy.Encode();
            int revision=field.Revision;
            string folder=Path.Combine(profile,"Fotos");
            VerifyShift(!Directory.Exists(folder),"Foto vor Anforderung");
            if(group) yield return PadClick(450,644); else yield return PadClick(1148,273);
            yield return null;
            VerifyShift(photo!=null && photo.Ready && photo.People.Length==(group?4:1) &&
                !photo.Deck.gameObject.activeSelf && !Directory.Exists(folder),"Gruppengröße, Voransicht oder vorzeitiges Speichern");
            yield return GalleryFrame(dir,"03-Luftpost.png",report);
            for(int i=1;i<=3;i++)
            {
                yield return PadClick(489,609);
                if(i!=3) yield return PadClick(300,609);
                if(i==3 && !group) yield return PadClick(751,610);
                yield return null;
                VerifyShift(photo.Pose==i && photo.Place==Mathf.Min(i,2) && photo.Ready &&
                    (group || i!=3 || !photo.WithStaff),"Postkartenwahl "+i);
                yield return GalleryFrame(dir,"04-Pose-"+i+".png",report);
                if(i==1)
                {
                    yield return PadClick(933,664);
                    VerifyShift(File.Exists(photo.LastFile),"Datei fehlt");
                    File.Copy(photo.LastFile,Path.Combine(dir,"05-Postkarte.png"),true);
                }
            }
            yield return PadClick(959,611);
            yield return null;
            VerifyShift(photo.Ready && !photo.WithMark,"Rahmen blieb");
            yield return PadClick(935,664);
            VerifyShift(Directory.GetFiles(folder,"*.png").Length==2 &&
                photo.LastFile.StartsWith(folder) && File.Exists(photo.LastFile),"PNG fehlt oder überschrieb das vorige Foto");
            var data=File.ReadAllBytes(photo.LastFile);
            File.WriteAllBytes(Path.Combine(dir,"06-Erinnerung.png"),data);
            var shot=new Texture2D(2,2);
            VerifyShift(shot.LoadImage(data) && shot.width==1920 && shot.height==1080,"Größe der Postkarte");
            int lit=0,shadow=0;
            for(int y=0;y<1080;y+=7) for(int x=0;x<1920;x+=7)
            {
                Color c=shot.GetPixel(x,y);
                if(c.grayscale>.56f) lit++;
                if(c.grayscale<.27f) shadow++;
            }
            Destroy(shot);
            VerifyShift(lit>900 && shadow>900,"Foto ohne Kontrast");
            yield return GalleryFrame(dir,"07-Gespeichert.png",report);
            yield return PadClick(299,668);
            VerifyShift(photo==null && page==(group?Page.Finished:Page.Pause) && position==rig.Eye.transform.position &&
                Quaternion.Angle(rotation,rig.Eye.transform.rotation)<.05f && fov==rig.Eye.fieldOfView &&
                field.Revision==revision && economy.Encode().SequenceEqual(accounts),"Kamera oder Arbeitsstand verändert");
            report.AppendLine("Gondel mit "+(group?"vier Figuren":"Leni, Bruno und der eigenen Figur")+
                ", drei Orte, vier Posen und zwei separate 1920 × 1080 PNG-Dateien. Kamera, Geometrie, Spielfortschritt und Inventare unverändert.");
            gamepad.Clear();
        }
    }
}
