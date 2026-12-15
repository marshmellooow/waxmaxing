using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // One clean player, the actual controller cursor and production inputs.
    // The exported frames also exercise long drags rather than individual clicks.
    public sealed partial class Shift
    {
        void ReelPointer(Vector2 at,bool down)
        {
            padCursor=at;cursorStarted=true;
            gamepad.Sample(new WorkshopPad.State{Buttons=down?(ushort)WorkshopPad.Key.A:(ushort)0},true,false);
            PadCursorStep(1f/FoundryRecorder.Fps);
        }
        static Vector2 SweepCursor(Vector2 a,Vector2 b,int n,int from,int to)
        {
            return Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,n)));
        }

        IEnumerator AtelierFrames(string dir,StringBuilder report)
        {
            if(!proofTarget || Screen.width!=1280 || Screen.height!=720) throw new InvalidDataException("Gussaufnahme benötigt 1280 × 720.");
            UnityEngine.Random.InitState(63063);
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            radio.Tune(0,false);radio.SetVolume(.23f);
            var controller=rig.GetComponent<CharacterController>();controller.enabled=false;
            rig.ShowHands(false);
            rig.transform.position=new Vector3(4.8f,.02f,-3.7f);
            rig.Eye.fieldOfView=55;
            var cam=rig.Eye.transform;
            var id=net.LocalPlayerId;
            economy.CreditWax(id,0,12000);economy.Deposit(id);
            galleryCloseup=true;
            yield return new WaitForSecondsRealtime(.29f);
            reelRolling=true;
            pourSampleStep=1f/FoundryRecorder.Fps;
            using(var film=new FoundryRecorder(dir))
            {
                try
                {
                    yield return FilmShot(film,120,(n,t)=>{
                        float k=Mathf.SmoothStep(0,1,t);
                        cam.position=Vector3.Lerp(new Vector3(3.47f,1.58f,1.125f),new Vector3(4.35f,1.57f,-2.36f),k);
                        cam.LookAt(Vector3.Lerp(new Vector3(3.85f,2.52f,-4.58f),new Vector3(4.75f,1.31f,-4.89f),k));
                    });
                    galleryCloseup=false;rig.Eye.fieldOfView=70;
                    cam.localPosition=Vector3.up*1.52f;
                    cam.LookAt(Workshop.Furnace);
                    VerifyShift(UseForge() && ForgeEditing && forgeAtKiln,"Gussaufnahme ohne Ofen");
                    Vector2 Slot(int col,int row,bool surfaceLevel)
                    {
                        var v=ForgeFrame.Centre(col+row*BladeProfile.Columns);
                        if(!surfaceLevel) v.y=.052f;
                        var p=rig.Eye.WorldToScreenPoint(forgePress.transform.TransformPoint(v));
                        return new Vector2(p.x,Screen.height-p.y);
                    }
                    var mirror=new Vector2(103,ForgePanel.y+201);
                    var charge=new Vector2(174,ForgePanel.y+458);
                    var probe=new Vector2(250,ForgePanel.y+416);
                    var start=Slot(1,0,true);var bridge=Slot(1,2,true);
                    var turn=Slot(0,2,true);var tip=Slot(0,3,true);
                    yield return FilmShot(film,157,(n,t)=>{
                        var p=n<22?mirror:n<48?SweepCursor(mirror,start,n,22,44):
                            n<76?SweepCursor(start,bridge,n,49,74):n<93?SweepCursor(bridge,turn,n,76,91):
                            n<112?SweepCursor(turn,tip,n,93,106):SweepCursor(tip,probe,n,113,139);
                        ReelPointer(p,(n>=15 && n<19) || (n>=46 && n<110) || (n>=141 && n<145));
                    });
                    VerifyShift(tryingBlade && crucible.Pockets==2 && forgeMirror && forgeShape.CellCount==10,
                        "Spiegelschablone im Film · "+forgeShape.CellCount+" / "+crucible.Pockets);
                    Vector2 Block(int row)
                    {
                        var p=rig.Eye.WorldToScreenPoint(forgeSample.transform.TransformPoint(ForgeSample.Centre(10,row)));
                        return new Vector2(p.x,Screen.height-p.y);
                    }
                    var front=Block(1);var backEdge=Block(9);
                    var backKey=new Vector2(170,ForgePanel.y+364);
                    yield return FilmShot(film,120,(n,t)=>{
                        var p=n<22?SweepCursor(probe,front,n,0,20):n<70?SweepCursor(front,backEdge,n,23,68):
                            n<98?SweepCursor(backEdge,backKey,n,72,89):SweepCursor(backKey,charge,n,98,108);
                        ReelPointer(p,n>=22 && n<70 || n>=91 && n<95 || n>=109 && n<113);
                    });
                    VerifyShift(!tryingBlade && HandCasting && forgeSample.Removed>0 && forgeSample.Missing(10,6)==0,
                        "Film ohne Schnittprobe");
                    var a=Slot(1,1,false);var b=Slot(5,1,false);
                    int cooled=-1;
                    yield return FilmShot(film,201,(n,t)=>{
                        var p=n<72?SweepCursor(charge,a,n,0,21):n<138?SweepCursor(a,b,n,72,93):
                            SweepCursor(b,new Vector2(1055,576),n,143,171);
                        ReelPointer(p,n>=23 && n<70 || n>=95 && n<142);
                        if(forgeAcknowledged)
                        {
                            if(cooled<0) cooled=n;
                            forgeSampleTime=.99f+(n-cooled)/(float)FoundryRecorder.Fps;
                        }
                    });
                    VerifyShift(cooled>0 && forgeAcknowledged && economy.Get(id).Blade.CellCount==10 &&
                        !forgePress.Flowing && !forgeAssisted,"Aufnahme des Handgusses");
                    forgeSampleTime=null;
                    SetPage(Page.Game); gamepad.Clear();
                    OpenStudio();
                    var gourd=new Vector2(826,291);var wave=new Vector2(969,464);
                    var cord=new Vector2(829,505);var unlock=new Vector2(966,633);
                    var cursorStart=new Vector2(498,478);
                    var cursorEnd=new Vector2(450,340);
                    yield return FilmShot(film,207,(n,t)=>{
                        Vector2 p;
                        if(n<29) p=gourd;
                        else if(n<58) p=SweepCursor(gourd,wave,n,29,46);
                        else if(n<86) p=SweepCursor(wave,cord,n,58,77);
                        else if(n<110) p=SweepCursor(cord,cursorStart,n,87,107);
                        else if(n<158)
                        {
                            float k=Mathf.InverseLerp(112,155,n);
                            p=Vector2.Lerp(cursorStart,cursorEnd,k)+new Vector2(13*Mathf.Sin(2*Mathf.PI*k),0);
                        }
                        else p=SweepCursor(cursorEnd,unlock,n,164,188);
                        ReelPointer(p,n>=18 && n<22 || n>=48 && n<52 || n>=78 && n<82 ||
                            n>=111 && n<157 || n>=190 && n<194);
                    });
                    VerifyShift(castingLight && working.Pattern==3 && working.Twist==1 && working.Width(5)>4,
                        "Kontur im Film · "+working.Width(5));
                    int lit=-1;
                    yield return FilmShot(film,249,(n,t)=>{
                        if(panoramic)
                        {
                            if(lit<0) {lit=n;gamepad.Clear();}
                            if(n-lit>51) galleryCloseup=true;
                            return;
                        }
                        var over=new Vector2(432+23*Mathf.Sin(n*.059f),Mathf.Lerp(458,246,Mathf.InverseLerp(29,150,n)));
                        ReelPointer(SweepCursor(unlock,over,n,1,19),n>=21 && lightAmount<1);
                    });
                    VerifyShift(panoramic && lit>0 && lit<210 && !lightAssist && !candleGlass.Flowing &&
                        economy.Lantern(0).Bits==working.Bits,"Tallicht im Film");
                    report.AppendLine("Durchgehende Controllerwege über der Wachsplatte, beim Probeschnitt und an der Kerze. Beide Güsse ohne automatische Hilfe registriert.");
                    film.Report(report);
                }
                finally
                {
                    pourSampleStep=forgeSampleTime=null;
                    reelRolling=galleryCloseup=false;
                    gamepad.Clear();
                }
            }
            controller.enabled=true;
            SetPage(Page.Game);EndSession();
        }
    }
}
