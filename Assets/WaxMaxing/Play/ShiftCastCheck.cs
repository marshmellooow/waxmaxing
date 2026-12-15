using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void CheckLookFormat(string dir,StringBuilder report)
        {
            // Validate actual fields independently of Equals (also based on Packed).
            int legacy=0;
            for(int i=0;i<65536;i++)
            {
                bool valid=WorkerLook.TryUnpack((ushort)i,out var parsed);
                VerifyShift(valid==(i<32768),"Ungültige Kennung "+i);
                if(!valid) continue;
                VerifyShift(parsed.Packed==i,"Mehrdeutige Kennung "+i);
                if(i>=8192 || ((i>>1)&7)>=6 || ((i>>4)&7)>=6 || ((i>>7)&7)>=6) continue;
                VerifyShift(parsed.Body==(i&1) && parsed.Coat==((i>>1)&7) && parsed.Skin==((i>>4)&7) &&
                    parsed.Hair==((i>>7)&7) && parsed.Hat==i>>10,"Vorhandene Kleidung "+i);
                legacy++;
            }
            VerifyShift(legacy==3456,"Zahl der alten Profile");
            string slot=Path.Combine(dir,"PT04");
            Directory.CreateDirectory(slot);
            var file=Path.Combine(slot,"Arbeitskleidung.wxl");
            File.WriteAllBytes(file,new byte[]{87,75,76,49,0x5B,0x1E});
            var old=WorkerLook.Load(slot);
            VerifyShift(old.Body==1 && old.Coat==5 && old.Skin==5 && old.Hair==4 && old.Hat==7,"PT04 laden");
            new WorkerLook(7,7,7,7,7).Save(slot);
            VerifyShift(WorkerLook.Load(slot).Packed==32767,"PT05 laden");
            File.WriteAllBytes(file,new byte[]{87,75,76,49,0,128});
            VerifyShift(WorkerLook.Load(slot).Equals(old),"PT04 als Sicherung laden");
            report.AppendLine("Alle 65.536 Kennungen geprüft. 32.768 gültig, davon alle 3.456 bisherigen unverändert. Sicherung aus PT04 wiederhergestellt.");
        }

        // Store the actual fitting-camera frames, without needing a second
        // player or a second actor. A repeated row is easy to spot when
        // checking styles, finger shapes or both sides of the gloves.
        sealed class StudioSheet : IDisposable
        {
            readonly int rows;
            readonly RenderTexture buffer;
            readonly Texture2D sheet;
            public StudioSheet(int across,int down,int width,int height)
            {
                rows=down;
                buffer=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                sheet=new Texture2D(width*across,height*rows,TextureFormat.RGB24,false);
            }
            public void Record(RenderTexture photo,int x,int y,string subject=null)
            {
                var old=RenderTexture.active;
                try
                {
                    float crop=(float)buffer.width*photo.height/(buffer.height*photo.width);
                    Graphics.Blit(photo,buffer,new Vector2(crop,1),new Vector2(.5f*(1-crop),0));
                    RenderTexture.active=buffer;
                    int left=x*buffer.width,baseY=(rows-1-y)*buffer.height;
                    sheet.ReadPixels(new Rect(0,0,buffer.width,buffer.height),left,baseY,false);
                    if(subject!=null)
                    {
                        // Reject a tile filled by the dark studio background even if
                        // the rig and the shoulder joint both exist.
                        float low=1,high=0;
                        for(int v=buffer.height/4;v<3*buffer.height/4;v+=5)
                        for(int u=buffer.width/4;u<3*buffer.width/4;u+=5)
                        {
                            float light=sheet.GetPixel(left+u,baseY+v).grayscale;
                            low=Mathf.Min(low,light);high=Mathf.Max(high,light);
                        }
                        VerifyShift(high-low>.24f,"Kein Motiv im Bild für "+subject);
                    }
                }
                finally { RenderTexture.active=old; }
            }
            public void Print(string path) => File.WriteAllBytes(path,sheet.EncodeToPNG());
            public void Dispose()
            {
                RenderTexture.ReleaseTemporary(buffer);
                UnityEngine.Object.Destroy(sheet);
            }
        }

        void RecordBadge(StudioSheet badges,int place,SkinnedMeshRenderer skin)
        {
            // Centre the patch from the skinned shoulder and elbow, including
            // the breathing pose. This catches detached or buried trim on
            // different jacket cuts even when a pack hides the back seam.
            var shoulder=Array.Find(skin.bones,b=>b.name=="UpperArmRight");
            var elbow=Array.Find(skin.bones,b=>b.name=="ForearmRight");
            var down=(elbow.position-shoulder.position).normalized;
            var cross=Vector3.Cross(down,mannequin.transform.forward).normalized;
            var outwards=-cross*Mathf.Cos(.56f)+Vector3.Cross(down,cross)*Mathf.Sin(.56f);
            var centre=Vector3.Lerp(shoulder.position,elbow.position,.324f)+.107f*outwards;
            // This lens is orthographic. Place it in front of the backdrop
            // even when the sleeve faces the back of the studio.
            fittingCamera.transform.position=centre+outwards*.38f;
            fittingCamera.transform.LookAt(centre,-down);
            fittingCamera.orthographicSize=.104f;
            fittingCamera.Render();
            badges.Record(portrait,place%4,place/4,"Ärmelabzeichen "+WorkerLook.Names[place]);
        }

        IEnumerator CastCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Figurenprofil");
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            CheckLookFormat(dir,report);
            var original=localLook;
            OpenWardrobe(Page.Game);
            sampledFittingClock=.49f;
            yield return GalleryFrame(dir,"00-Umkleide.png",report);
            VerifyShift(castFaces && castFaces.width==castFaces.height*8,"Porträtstreifen fehlt");
            for(int i=0;i<3;i++) yield return PadClick(1068,239);
            VerifyShift(fitting.Hat==3,"Freier Docht");
            using(var hats=new StudioSheet(8,8,152,190))
            using(var crew=new StudioSheet(4,2,336,512))
            using(var badges=new StudioSheet(4,2,256,320))
            {
                for(int i=0;i<8;i++)
                {
                    if(i!=0) yield return PadClick(634+61*i,166);
                    VerifyShift(fitting.Body==i && fitting.Hat==3,"Porträt auswählen "+i);
                    string name=WorkerLook.Names[i];
                    var skin=mannequin.GetComponentInChildren<SkinnedMeshRenderer>();
                    VerifyShift(skin && skin.sharedMesh==Resources.Load<GameObject>("WorkerModels/"+WorkerLook.Models[i])
                        .GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh && skin.bones.Length==18,
                        "Falsche Figur oder Skelett "+name);
                    TurnLook(-24+(i%4)*16); AnimateFitting();
                    yield return GalleryFrame(dir,"01-"+name+".png",report);
                    crew.Record(portrait,i%4,i/4);
                    RecordBadge(badges,i,skin);
                    closeup=true; FrameLook(); TurnLook(10);
                    yield return GalleryFrame(dir,"02-"+name+".png",report);
                    var mount=Array.Find(skin.bones,b=>b.name=="Head").Find("Helmhalter");
                    for(int hat=0;hat<8;hat++)
                    {
                        FitModel(WorkerLook.Original(i,hat)); AnimateFitting();
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        VerifyShift(mount.GetComponentsInChildren<MeshRenderer>().Length==(hat==3?0:1),
                            "Kopfschmuck "+i+" / "+hat);
                        fittingCamera.Render();
                        hats.Record(portrait,hat,i);
                    }
                    FitModel(WorkerLook.Original(i)); closeup=false; FrameLook();
                }
                hats.Print(Path.Combine(dir,"Kopfproben.png"));
                crew.Print(Path.Combine(dir,"Belegschaft.png"));
                badges.Print(Path.Combine(dir,"Abzeichen.png"));
            }
            yield return PadClick(817,166);
            yield return PadClick(511,612);
            VerifyShift(fittingHand && !closeup && fitting.Body==3,"Handansicht über das Menü");
            FrameLook();
            using(var hands=new StudioSheet(3,2,416,520))
            {
                for(int t=-1;t<6;t++)
                {
                    if(t>=0) yield return PadClick(553,660);
                    VerifyShift(fittingStride.Hands.Pose==t && toolPreview==t,"Griffauswahl "+t);
                    yield return GalleryFrame(dir,"03-Hand-"+(t+1)+".png",report);
                    if(t<0 || t==0 || t==3)
                    {
                        int column=t<0?0:t==0?1:2;
                        bool side=InnerGrip;
                        hands.Record(portrait,column,side?1:0);
                        yield return PadClick(380,550);
                        VerifyShift(InnerGrip!=side,"Hand wenden "+t);
                        yield return GalleryFrame(dir,"04-Hand-"+(t+1)+".png",report);
                        hands.Record(portrait,column,side?0:1);
                        if(t<0)
                        {
                            var palm=fittingStride.Hands.Right;
                            float facing=Vector3.Dot(palm.right,fittingCamera.transform.forward);
                            VerifyShift(facing>.78f,"Innenfläche zur Kamera "+facing+" / "+palm.right);
                            report.AppendLine("Unterarm zeigt beim Wenden die offene Handfläche. Winkel zur Kamera "+
                                (Mathf.Acos(Mathf.Clamp(facing,-1,1))*Mathf.Rad2Deg).ToString("F1")+"°.");
                        }
                        yield return PadClick(380,550);
                        TurnFitting(150,true,130);
                        VerifyShift(wantedTilt==44 && InnerGrip,"Griff hochdrehen");
                        yield return GalleryFrame(dir,"05-Hand-"+(t+1)+".png",report);
                        TurnFitting(-165,true,-200);
                        VerifyShift(wantedTilt==-43 && !InnerGrip,"Griff von unten");
                        yield return GalleryFrame(dir,"06-Hand-"+(t+1)+".png",report);
                        PresentGrip(side);
                        AnimateFitting();
                    }
                }
                hands.Print(Path.Combine(dir,"Griffproben.png"));
            }
            yield return PadClick(553,660);
            VerifyShift(toolPreview<0 && fittingStride.Hands.Empty,"Zur entspannten Hand zurück");
            yield return PadClick(380,610);
            VerifyShift(!fittingHand && closeup,"Gesichtstaste");
            yield return PadClick(246,613);
            yield return PadClick(479,659);
            VerifyShift(!fittingHand && !closeup && walkingPreview,"Gehen");
            yield return PadClick(1060,347);
            yield return PadClick(1060,445);
            yield return PadClick(1060,543);
            VerifyShift(fitting.Coat==7 && fitting.Skin==7 && fitting.Hair==7,"Neue Farben");
            var last=fitting;
            yield return PadClick(937,640);
            VerifyShift(page==Page.Game && WorkerLook.Load(profile).Equals(last),"Aussehen übernehmen");
            OpenWardrobe(Page.Game);
            yield return PadClick(1060,166);
            VerifyShift(fitting.Body==7,"Letzte Figur");
            yield return PadClick(683,640);
            VerifyShift(page==Page.Game && last.Equals(localLook) && !fittingRoom,"Anprobe verwerfen");
            CommitLook(original);
            EndSession();
            report.AppendLine("Acht Figuren und 64 Kopfproben, freie Hand und sechs Werkzeuggriffe. Porträt, Gang, Farben, Zurück und Übernehmen mit dem Controller bedient.");
        }
    }
}
