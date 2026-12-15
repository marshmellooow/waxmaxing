using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static void SavePortrait(RenderTexture frame,string file)
        {
            var before=RenderTexture.active;
            var image=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=frame;
                image.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(file,image.EncodeToPNG());
            }
            finally { RenderTexture.active=before; Destroy(image); }
        }

        IEnumerator HandworkCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Handschuhprofil");
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            surface.Flush();noticeUntil=0;showFps=false;
            var controller=rig.GetComponent<CharacterController>();controller.enabled=false;
            var grip=rig.Eye.transform.Find("Werkzeughand");
            galleryCloseup=true;
            rig.transform.SetPositionAndRotation(new Vector3(12,FindGround(12,3),3),Quaternion.identity);
            rig.Eye.transform.SetLocalPositionAndRotation(Vector3.up*1.52f,Quaternion.Euler(12,0,0));
            for(int t=0;t<6;t++)
            {
                Equip(t);rig.AdvanceHands(1);rig.AdvanceHands(1);
                VerifyShift(grip.Find("GloveSleeve").gameObject.activeInHierarchy==(t!=3) &&
                    grip.Find("PilotLighter/LighterGlove").gameObject.activeInHierarchy==(t==3),"Passender Handgriff "+t);
                yield return GalleryFrame(dir,"01-Auge-"+t+".png",report);
            }
            Equip(0); rig.AdvanceHands(1);rig.AdvanceHands(1);
            galleryCloseup=false; OpenWardrobe(Page.Game);
            sampledFittingClock=.37f;TurnLook(9);AnimateFitting();
            yield return GalleryFrame(dir,"02-Ruhelage.png",report);
            void Portrait(string name,Vector3 centre,Vector3 offset,float height)
            {
                fittingCamera.transform.position=centre+offset*2;
                fittingCamera.transform.LookAt(centre); fittingCamera.orthographicSize=height;
                fittingCamera.Render();
                SavePortrait(portrait,Path.Combine(dir,name+".png"));
            }
            float maxGap=0,maxDirection=0,maxHinge=0;
            int samples=0;
            for(int style=0;style<WorkerLook.Models.Length;style++)
            {
                if(style>0)
                {
                    FitModel(WorkerLook.Original(style));
                    yield return null;
                    AnimateFitting();
                }
                var hands=fittingStride.Hands;
                var rest=hands.Right;
                VerifyShift(hands.Empty && hands.Right.name=="OpenPalm" && hands.Left.name=="OpenPalm","Beide Hände frei");
                if(style==0) Portrait("03-Offen",hands.Wrist+Vector3.down*.06f,new Vector3(.81f,-.2f,.89f),.177f);
                if(style==0) Portrait("03-Locker",hands.Wrist+Vector3.down*.06f,new Vector3(-.2f,.036f,1f),.176f);
                Transform last=null;
                for(int t=0;t<6;t++)
                {
                    if(last) {last.gameObject.SetActive(false);Destroy(last.gameObject);}
                    last=WorkerToolModels.AttachTool(site,hands.Tool,t).transform;
                    LightFitting(mannequin.transform);
                    AnimateFitting();
                    VerifyShift(!rest.gameObject.activeSelf && hands.Right.name==(t==3?"CaseGrip":"ShankGrip") &&
                        hands.Right.gameObject.activeSelf && hands.Pose==t,"Griff für Werkzeug "+t);
                    Vector3 seat=hands.Tool.position;
                    var pivot=hands.Cuff;
                    var wrist=hands.Wrist;
                    for(int i=-4;i<=4;i++) for(int j=-5;j<=5;j++)
                    {
                        samples++;
                        fittingStride.AimGrip(j*17,i*10);
                        AnimateFitting();
                        var expected=pivot*Quaternion.Euler(j*17,i*10,0);
                        maxDirection=Mathf.Max(maxDirection,Vector3.Angle(hands.Tool.forward,expected*Vector3.forward));
                        maxHinge=Mathf.Max(maxHinge,Quaternion.Angle(hands.Cuff,hands.Tool.rotation));
                        if(Mathf.Abs(j)==5 && i==0)
                            VerifyShift(Vector3.Distance(wrist,hands.Wrist)>.094f,"Unterarm steht bei steilem Winkel still");
                        maxGap=Mathf.Max(maxGap,Vector3.Distance(hands.Right.TransformPoint(new Vector3(.043f,-.010f,-.086f)),hands.Wrist));
                        VerifyShift(Vector3.Distance(last.position,hands.Right.position)<.0002f,"Werkzeug vom Griff gelöst");
                    }
                    fittingStride.AimGrip(0);
                    AnimateFitting();
                    VerifyShift(Vector3.Distance(seat,hands.Tool.position)<.0002f,"Werkzeug in Ausgangslage");
                    if(style==0 && (t==0 || t==3))
                    {
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        Portrait("04-Griff-"+t,seat,new Vector3(.79f,.39f,.66f),.162f);
                        Portrait("05-Innen-"+t,seat,new Vector3(-.56f,.71f,.73f),.204f);
                        Portrait("07-Seite-"+t,seat,new Vector3(1,.02f,0),.267f);
                        Portrait("06-Vorn-"+t,seat,new Vector3(-.5f,-.57f,.62f),.148f);
                        for(int i=-1;i<=1;i++)
                        {
                            fittingStride.AimGrip(i*75);
                            AnimateFitting();
                            // The skinned coat is submitted once per frame. Wait
                            // for the sleeve to reach the new forearm pose before
                            // photographing the rigid props attached to its cuff.
                            yield return null;
                            yield return new WaitForEndOfFrame();
                            Portrait("08-Haltung-"+t+"-"+(i+1),mannequin.transform.position+Vector3.up*.92f,
                                new Vector3(1,.08f,.27f),1.08f);
                        }
                        fittingStride.AimGrip(0);AnimateFitting();
                    }
                }
                fittingStride.TipLoad(hands.Tool,last);
                VerifyShift(hands.Pose==0 && !last.gameObject.activeSelf,"Schöpfkelle übernommen");
            }
            VerifyShift(samples==4752,"Fehlende Handproben "+samples);
            VerifyShift(maxGap<.001f,"Handgelenk außerhalb der Manschette "+maxGap);
            VerifyShift(maxDirection<.08f && maxHinge<38,"Werkzeugrichtung "+maxDirection+" Handgelenk "+maxHinge);
            report.AppendLine("Größte Handgelenkbeugung "+maxHinge.ToString("F2",WorkshopCulture)+
                "° bei 85° Neigung und 40° Seitwinkel. Abweichung der Werkzeugrichtung "+maxDirection.ToString("F3",WorkshopCulture)+"°.");
            CloseWardrobe();
            controller.enabled=true;
            report.AppendLine("Acht Figuren mit jeweils zwei offenen Händen, sechs Griffen und Kellenwechsel. "+
                samples+" Haltungen. Größter Versatz im Handgelenk "+
                (maxGap*1000).ToString("0.000",WorkshopCulture)+" mm.");
        }
    }
}
