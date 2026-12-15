using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // The studio is a small, unlit-between-shots selection of props and
        // dressed doubles. It never writes poses, actor coordinates or the world.
        sealed class GroupPortrait
        {
            public Transform Deck;
            public WorkerStride[] People;
            public WorkerStride Leni,Bruno;
            public PostBee Pilot;
            public Material Print;
            public RenderTexture Negative,Paper;
            public int Place,Pose;
            public bool WithStaff=true,WithMark=true,NeedsPhoto=true,NeedsPrint;
            public string Receipt,LastFile;
            public bool Ready=>Paper && !NeedsPhoto && !NeedsPrint;
        }
        GroupPortrait photo;
        static readonly string[] PhotoStops={"Kerzental","Mühlendorf","Gießhof"};
        static readonly string[] PhotoStances={"Winken","Jubel","Luftsprung","Porträt"};

        void OpenPhoto()
        {
            if(photo!=null || !GoldEnabled || trial || page!=Page.Finished && page!=Page.Pause) return;
            photo=new GroupPortrait();
            try
            {
                var stage=photo.Deck=new GameObject("Luftpost · Gondel").transform;
                WorkerToolModels.Scenery("MailDeck",stage);
                WorkerToolModels.Scenery("MailBunting",stage);
                WorkerStride Cast(WorkerLook look,int staff=0)
                {
                    var model=new GameObject(staff>0?RivalNames[staff]:"Fachkraft").transform;
                    model.SetParent(stage,false);
                    WorkerToolModels.BuildAvatar(site,model,look,staff==0?null:StaffModel(staff));
                    return model.GetComponent<WorkerStride>();
                }
                var actors=new List<WorkerStride>(4){Cast(localLook)};
                var ids=new List<string>(peers.Keys);
                ids.Sort(StringComparer.Ordinal);
                foreach(var id in ids)
                {
                    if(actors.Count>=4) break;
                    if(id!=net.LocalPlayerId && economy.IsOnline(id) && peers[id].Model)
                        actors.Add(Cast(peers[id].Look));
                }
                photo.People=actors.ToArray();
                if(actors.Count<=2)
                {
                    photo.Leni=Cast(StaffLooks[1],1);
                    photo.Bruno=Cast(StaffLooks[2],2);
                }
                photo.Pilot=stage.gameObject.AddComponent<PostBee>();
                photo.Pilot.Build(currentPilot);
                stage.gameObject.SetActive(false);
                photo.Print=new Material(Resources.Load<Shader>("AirMail"));
                photo.Print.SetTexture("_Ink",wordmark);
                photo.Negative=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);
                photo.Paper=RenderTexture.GetTemporary(1920,1080,0,RenderTextureFormat.ARGB32);
                photo.Paper.filterMode=FilterMode.Bilinear;
            }
            catch(Exception e) { PhotoError(e); }
        }

        void PhotoError(Exception e)
        {
            Debug.LogWarning("Luftpost konnte nicht aufgenommen werden. "+e.Message);
            ClosePhoto();
            Say("Die Kamera ist gerade nicht verfügbar.");
        }

        void ClosePhoto()
        {
            var p=photo;
            photo=null;
            if(p==null) return;
            if(p.Deck) { p.Deck.gameObject.SetActive(false); Destroy(p.Deck.gameObject); }
            if(p.Print) Destroy(p.Print);
            if(p.Paper) RenderTexture.ReleaseTemporary(p.Paper);
            if(p.Negative) RenderTexture.ReleaseTemporary(p.Negative);
        }

        void SetPhotoPose(GroupPortrait p,Camera lens)
        {
            // Front of the gondola faces local +Z, the camera looks back across its stern.
            Vector3 at,look;
            switch(p.Place)
            {
                case 1: at=new Vector3(-12.2f,2.77f,6.85f); look=new Vector3(-29f,5.51f,-7f); break;
                case 2: at=new Vector3(14f,3.83f,9.8f); look=new Vector3(7,4.14f,-5.7f); break;
                default: at=new Vector3(22.7f,5.34f,14.12f); look=new Vector3(34,8.66f,77); break;
            }
            Vector3 forward=at-look; forward.y=0;
            p.Deck.SetPositionAndRotation(at,Quaternion.LookRotation(forward));
            bool staff=p.Leni && p.WithStaff;
            int n=p.People.Length+(staff?2:0);
            bool close=p.Pose==3;
            float distance=close?Mathf.Max(2.56f,n*.75f+.62f):4.8f;
            Vector3 local=new Vector3(0,close?1.55f:1.41f,distance);
            float level=close?1.346f:1.166f;
            lens.fieldOfView=close?35.5f:36f;
            var eye=p.Deck.TransformPoint(local);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at+Vector3.up*level-eye));
            if(p.Leni)
            {
                p.Leni.gameObject.SetActive(staff);
                p.Bruno.gameObject.SetActive(staff);
            }
            for(int i=0;i<n;i++)
            {
                var body=staff && i==0?p.Leni:staff && i==n-1?p.Bruno:p.People[i-(staff?1:0)];
                float x=(.5f*(n-1)-i)*(close?.883f:1.051f);
                body.transform.SetLocalPositionAndRotation(new Vector3(x,0,-.076f*Mathf.Abs(x)+.078f),
                    Quaternion.Euler(0,-x*(close?15:10),0));
                body.Photograph(eye,p.Pose,i);
            }
            var bee=p.Pilot.Body;
            float perch=close?(n==1?.69f:n==2?1.02f:n==3?1.325f:1.737f):n==4?.71f:1.6f;
            bee.localPosition=new Vector3(-perch,close?(n>2?1.096f:1.488f):p.Pose==2?2.283f:2.133f,close?.027f:.182f);
            bee.localRotation=Quaternion.Euler(-8,26,-15);
            bee.localScale=Vector3.one*(close?.97f:1.32f);
            p.Pilot.Flap(.014f,false);
        }

        // Re-use the existing URP camera for a single exposure. No second update
        // loop, audio listener, local body, network client or permanent camera.
        void Expose(GroupPortrait p)
        {
            Camera lens=rig.Eye;
            var oldTarget=lens.targetTexture;
            var oldRT=RenderTexture.active;
            var oldPosition=lens.transform.position;
            var oldAngle=lens.transform.rotation;
            var oldLamp=Shader.GetGlobalVector("_PortraitLamp");
            float oldFov=lens.fieldOfView;
            var arm=lens.transform.Find("Werkzeughand");
            bool wasOn=arm && arm.gameObject.activeSelf;
            try
            {
                if(wasOn) arm.gameObject.SetActive(false);
                p.Deck.gameObject.SetActive(true);
                lens.targetTexture=p.Negative;
                SetPhotoPose(p,lens);
                Vector3 lamp=(-lens.transform.forward-lens.transform.right*.46f+lens.transform.up*.53f).normalized;
                Shader.SetGlobalVector("_PortraitLamp",new Vector4(lamp.x,lamp.y,lamp.z,1));
                lens.Render();
                p.NeedsPhoto=false;
                p.NeedsPrint=true;
            }
            finally
            {
                p.Deck.gameObject.SetActive(false);
                Shader.SetGlobalVector("_PortraitLamp",oldLamp);
                lens.transform.SetPositionAndRotation(oldPosition,oldAngle);
                lens.fieldOfView=oldFov;
                lens.targetTexture=oldTarget;
                if(wasOn) arm.gameObject.SetActive(true);
                RenderTexture.active=oldRT;
            }
        }

        void PrintPhoto()
        {
            var p=photo;
            if(p==null || p.Ready) return;
            var old=RenderTexture.active;
            try
            {
                if(p.NeedsPhoto) Expose(p);
                p.Print.SetFloat("_Border",p.WithMark?1:0);
                Graphics.Blit(p.Negative,p.Paper,p.Print);
                p.NeedsPrint=false;
                p.Receipt=null;
            }
            catch(Exception e) { PhotoError(e); }
            finally { RenderTexture.active=old; }
        }

        void SavePhoto()
        {
            var p=photo;
            if(p==null || !p.Ready) return;
            Texture2D copy=null;
            var old=RenderTexture.active;
            try
            {
                string pictures=visualCheck?null:Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                bool fallback=string.IsNullOrEmpty(pictures);
                string folder=fallback?Path.Combine(profile,"Fotos"):Path.Combine(pictures,"WaxMaxing");
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Kerzental-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,4)+".png");
                RenderTexture.active=p.Paper;
                copy=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                byte[] png=copy.EncodeToPNG();
                using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    output.Write(png,0,png.Length);
                p.LastFile=file;
                p.Receipt=fallback?"Im Spielprofil unter Fotos gespeichert":"Unter Bilder / WaxMaxing gespeichert";
                sound.Cue("camera");
            }
            catch(Exception e)
            {
                Debug.LogWarning("Luftpost-Datei konnte nicht gespeichert werden. "+e.Message);
                p.Receipt="Speichern fehlgeschlagen. Prüfe den Bilderordner.";
            }
            finally
            {
                RenderTexture.active=old;
                if(copy) Destroy(copy);
            }
        }

        void DrawPhoto()
        {
            var p=photo;
            float x=(canvasW-946)*.5f,y=(canvasH-694)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.052f,.023f,.019f,.61f));
            WaxInterface.Panel(new Rect(x,y,946,694),true);
            Write(x+31,y+16,352,47,"Luftpost aus dem Tal",heading);
            Write(x+384,y+25,527,30,p.Receipt??"GRUPPENFOTO     /     1920 × 1080     /     PNG",rightValue);
            var view=new Rect(x+33,y+72,880,495);
            if(p.Ready) GUI.DrawTexture(view,p.Paper);
            else { Fill(view,Dark); Write(x+86,y+293,782,38,"Die Kamera stellt scharf …",quiet); }
            float row=y+579;
            if(Button(x+33,row,207,41,"Ort   ·   "+PhotoStops[p.Place])) { p.Place=(p.Place+1)%PhotoStops.Length; p.NeedsPhoto=true; }
            if(Button(x+250,row,194,41,"Pose   ·   "+PhotoStances[p.Pose])) { p.Pose=(p.Pose+1)%PhotoStances.Length; p.NeedsPhoto=true; }
            if(p.Leni)
            {
                if(Button(x+454,row,261,41,p.WithStaff?"Leni & Bruno   ·   dabei":"Leni & Bruno   ·   aus"))
                { p.WithStaff=!p.WithStaff; p.NeedsPhoto=true; }
            }
            else Write(x+454,row,261,41,p.People.Length+" Fachkräfte an Bord",quiet);
            if(Button(x+725,row,188,41,p.WithMark?"Rahmen   ·   an":"Rahmen   ·   aus"))
            { p.WithMark=!p.WithMark; p.NeedsPrint=true; }
            if(Button(x+33,y+630,207,42,"Zurück")) { ClosePhoto(); return; }
            Write(x+254,y+631,380,40,"Die Aufnahme bleibt auf deinem PC.",small);
            if(Button(x+647,y+630,266,42,"Foto speichern",true)) SavePhoto();
        }
    }
}
