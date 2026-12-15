using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // Bake a single texture for each in-game lesson from the live URP camera.
    // Rebuild with -waxPrimerCheck. At runtime the guide needs no second camera
    // and no video decoder. Only the open page has to reside in graphics memory.
    public sealed partial class Shift
    {
        const int ClipWidth=512,ClipHeight=288,StripColumns=8,StripRows=6;
        IEnumerator LessonShot(string folder,string key,Action<int,float> move,int rows=StripRows)
        {
            var endFrame=new WaitForEndOfFrame();
            int steps=rows*StripColumns*2;
            var sheet=new Texture2D(ClipWidth*StripColumns,ClipHeight*rows,TextureFormat.RGB24,false);
            var view=RenderTexture.GetTemporary(ClipWidth,ClipHeight,0,RenderTextureFormat.ARGB32);
            try
            {
                for(int n=0;n<steps;n++)
                {
                    move(n,n/(steps-1f));
                    yield return endFrame;
                    if(n%2==0)
                    {
                        DrawProof();
                        var old=RenderTexture.active;
                        Graphics.Blit(proofTarget,view);
                        RenderTexture.active=view;
                        int k=n/2;
                        sheet.ReadPixels(new Rect(0,0,ClipWidth,ClipHeight),k%StripColumns*ClipWidth,
                            k/StripColumns*ClipHeight,false);
                        RenderTexture.active=old;
                    }
                    yield return null;
                }
                sheet.Apply(false,false);
                File.WriteAllBytes(Path.Combine(folder,key+".jpg"),sheet.EncodeToJPG(94));
            }
            finally
            {
                RenderTexture.ReleaseTemporary(view);
                Destroy(sheet);
            }
        }

        IEnumerator PrimerFrames(string dir,StringBuilder report)
        {
            if(!proofTarget) throw new InvalidDataException("Lehrfilm braucht eine aktive Kamera.");
            yield return StartQuarryCheck();
            surface.Flush();
            int rate=Time.captureFramerate;
            teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            var body=rig.GetComponent<CharacterController>(); body.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(1.38f,.04f,-.41f),Quaternion.identity);
            Transform cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(flowers[1]);
            radio.SetVolume(0);
            Time.captureFramerate=30;
            galleryCloseup=true;
            try
            {
                yield return LessonShot(dir,"Kante",(n,t)=>
                {
                    float x=1.38f+3.62f*t;
                    rig.transform.position=new Vector3(x,.04f,-.41f);
                    cam.LookAt(new Vector3(x+.18f+.13f*Mathf.Sin(t*10),-.03f,.42f+.18f*t));
                    rig.WorkInput(n==0,true); GoldFrame();
                });
                rig.CancelWork();
                yield return LessonShot(dir,"Faecher",(n,t)=>
                {
                    Vector3 aim=flowers[1];
                    if(n<13) aim=Vector3.Lerp(new Vector3(5.1f,0,.6f),aim,Mathf.SmoothStep(0,1,n/13f));
                    int slot=MarkFor(id);
                    if(slot>=0 && n>37) aim=Vector3.Lerp(aim,curls[slot].At,Mathf.SmoothStep(0,1,(n-37f)/18));
                    if(n<58) cam.LookAt(aim);
                    if(n==16) TryFan();
                    if(n>=58 && n<73) rig.WorkInput(n==58,n<72);
                    GoldFrame();
                });
                rig.CancelWork();
                VerifyShift(economy.Sweeps>0 && economy.Blossoms>0,"Lehrfilm ohne Blütentreffer · "+me.Momentum+" / "+notice);
                rig.transform.position=new Vector3(4.86f,.04f,-3.54f);
                cam.localPosition=Vector3.up*1.52f;
                cam.LookAt(Workshop.Furnace+Vector3.up*.39f);
                yield return LessonShot(dir,"Ofen",(n,t)=>
                {
                    if(n==14) Send(Act.Deposit);
                    site.FurnaceActivity(n>=14,t,false,false);
                    GoldFrame();
                });
                VerifyShift(economy.Delivered>0,"Lehrfilm ohne Ofen");
                economy.Tick(20000);
                for(int i=0;i<48;i++)
                {
                    economy.CreditWax(id,0,economy.Free(id)); economy.Deposit(id); economy.Tick(20000);
                }
                for(int i=5;i<14;i++) economy.PickBlossoms(id,i,7);
                for(int i=0;i<18;i++) economy.WindUp(id,100,100,true);
                economy.CreditWax(id,0,19000);
                rig.transform.position=new Vector3(11.9f,.06f,2.4f);
                rig.transform.rotation=Quaternion.LookRotation(new Vector3(-.77f,0,-.65f));
                rig.ShowHands(false);
                rig.Eye.fieldOfView=47;
                Vector3 focal=rig.transform.position+rig.transform.forward*1.81f-rig.transform.right*.57f+Vector3.up*1.35f;
                var postalView=focal+new Vector3(.195f,.28f,1.35f);
                yield return LessonShot(dir,"Talpost",(n,t)=>
                {
                    if(n==9) Send(Act.Dispatch);
                    var flight=garden.transform.Find("Expressfahrt");
                    if(flight) focal=flight.position;
                    if(n>=20) postalView=Vector3.Lerp(postalView,focal+new Vector3(.035f,.09f,1.53f),.34f);
                    cam.position=postalView;
                    cam.LookAt(focal-Vector3.up*.113f);
                    GoldFrame();
                });
                VerifyShift(me.Inventory==0,"Lehrfilm ohne Versand");
                rig.transform.rotation=Quaternion.identity; cam.localPosition=Vector3.up*1.52f;
                rig.Eye.fieldOfView=70;
                economy.Tick(30000);
                for(int i=0;i<3001;i++)
                {
                    economy.CreditWax(id,i<25?1:i<425?2:0,economy.Free(id));
                    economy.Deposit(id); economy.Tick(20000);
                }
                foreach(var offer in ShopCatalog.All)
                    if(offer.MinimumStage<6 && offer.RequiredPhase<=4) economy.Buy(id,offer.Id);
                rig.ShowHands(true);
                rig.transform.position=new Vector3(9,.04f,-.41f);
                cam.LookAt(new Vector3(9,0,1));
                Equip(4); yield return new WaitForSeconds(.71f);
                yield return LessonShot(dir,"Hitze",(n,t)=>
                {
                    cam.LookAt(new Vector3(7.46f+t*3.1f,0,1.19f+.29f*Mathf.Sin(t*6)));
                    rig.WorkInput(n==0,true); GoldFrame();
                });
                rig.CancelWork(); rig.ShowHands(false);
                VerifyShift(me.Inventory>0 && melt,"Lehrfilm ohne warmen Kontakt");
                var pad=economy.Pads[0];
                VerifyShift(economy.PlacePad(id,0,1490,Mathf.RoundToInt(FindGround(14.9f,2.3f)*100)+26,230,0) &&
                    economy.GuidePad(id,0,pad.Edition,new[]{new RailPoint(3110,355)}),"Fahrspur für Lehrfilm");
                RefreshDig();
                rig.Eye.fieldOfView=46;
                yield return LessonShot(dir,"Fahrspur",(n,t)=>
                {
                    if(n%8==0) TickPads(250);
                    RefreshDig(); GoldFrame();
                    Vector3 at=new Vector3(14.9f+n*.025f,PadFoot(pad).y,2.3f+n*.0019f);
                    cam.position=at+new Vector3(1.74f-t*.47f,.84f+.23f*t,1.36f);
                    cam.LookAt(at+Vector3.up*.28f);
                });
                VerifyShift(pad.Stored>0,"Lehrfilm ohne Abbau");
                int seal=Pilots.Seals[1];
                var f=digSite.Find(seal); var p=f.Position;
                var center=new Vector3(p.X,p.Y,p.Z);
                int ix=Mathf.FloorToInt(p.X/WaxField.Cell),iy=field.ZeroRow+Mathf.FloorToInt(p.Y/WaxField.Cell),
                    iz=Mathf.FloorToInt(p.Z/WaxField.Cell);
                yield return GalleryExcavation(Mathf.Max(0,ix-3),Mathf.Max(0,iy-1),iz-4,ix+7,field.Height,iz+10);
                rig.transform.position=center+new Vector3(.43f,-.41f,1.26f);
                surface.SetFocus(rig.transform.position,center); surface.Flush(); Physics.SyncTransforms();
                digView.Refresh(economy.Found);
                cam.position=center+new Vector3(.39f,.48f,1.21f); cam.LookAt(center+Vector3.up*.21f);
                rig.Eye.fieldOfView=46;
                yield return LessonShot(dir,"Flugteam",(n,t)=>
                {
                    if(n==10) Send(Act.Find,seal);
                    cam.LookAt(center+Vector3.up*(.1f+.62f*Mathf.SmoothStep(0,1,t)));
                    GoldFrame();
                });
                VerifyShift(AvailablePilot(1),"Lehrfilm ohne Fips");
                rig.Eye.fieldOfView=70;
                cam.localPosition=Vector3.up*1.52f;
                OpenStudio();
                working=Blank(0,1).Dye(2,1,3,1); modelCandle.Form(working);
                pourSampleStep=.074f;
                yield return LessonShot(dir,"Tallicht",(n,t)=>
                {
                    if(n==7) {BeginLightPour();lightHand=true;}
                    lightTarget=.34f*Mathf.Sin(11*t);
                });
                VerifyShift(panoramic,"Lehrfilm ohne Guss");
                SetPage(Page.Game);
                rig.transform.position=new Vector3(4.8f,.02f,-3.7f);
                rig.Eye.transform.LookAt(Workshop.Furnace);
                OpenForgeKiln();
                ShapeAtKiln(true);forgeMirror=true;
                yield return LessonShot(dir,"Klingenguss",(n,t)=>
                {
                    if(n<16 && n%4==0)
                    {
                        SetForgeCell(1,n/4,true);
                        forgePress.Point(ForgeFrame.Centre(1+n/4*7),true);
                        forgePress.Guide(1,n/4,true,false,true);
                    }
                    if(n==16) {ChargeMould();forgePourHeld=true;}
                    if(HandCasting) forgeHover=crucible.FilledPockets==0?8:12;
                    if(forgeAcknowledged) forgeSampleTime=.99f+Mathf.Max(0,n-57)*.032f;
                });
                VerifyShift(forgeAcknowledged && crucible.Full,"Lehrfilm ohne gegossene Klinge");
                forgeMirror=false;
                forgeSampleTime=pourSampleStep=null;
                SetPage(Page.Game); body.enabled=true;
                EndSession();
                for(int i=0;i<=2;i+=2)
                {
                    OpenTrials(); opponent=1; showEcho=true;
                    yield return CheckStart(i); radio.SetVolume(0);
                    if(i==2) ToggleShoulder();
                    var rider=new Rider(); AdvanceSprint(3.025);
                    yield return LessonShot(dir,i==0?"Zeitrennen":"Kufen",(n,t)=>RideFrame(ref rider));
                    VerifyShift(sprint.Rings>0,"Lehrfilm ohne Ring "+i);
                    SetPage(Page.TrailPause); EndSession();
                }
                report.AppendLine("Elf direkt gerenderte Lehrfilme mit jeweils 48 Bildern bei 15 Bildern pro Sekunde.");
            }
            finally
            {
                Time.captureFramerate=rate; galleryCloseup=false;
            }
        }
    }
}
