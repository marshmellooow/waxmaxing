using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Offline capture only. The three lessons use the usual pickup, movement,
        // cut, plate and echo events of a fresh test profile.
        IEnumerator PocketFilm(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Nur stumme Lehrfilmaufnahme");
            Random.InitState(7341);
            yield return StartQuarryCheck();
            string id=net.LocalPlayerId;
            surface.Flush();
            int rate=Time.captureFramerate;
            var body=rig.GetComponent<CharacterController>();
            var lens=rig.Eye;
            var cam=lens.transform;
            var user=economy.Get(id);
            float fov=lens.fieldOfView;
            teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            galleryCloseup=true;
            Time.captureFramerate=30;
            showBee=false;
            if(guide && guide.Body) guide.Body.gameObject.SetActive(false);
            RefreshFindSites();
            body.enabled=false;
            Vector3 Surface(float x,float z)=>new Vector3(x,FindGround(x,z),z);
            float Ease(int frame,int start,int end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,frame));
            void Pickup(int slot,int frame,Vector3 original)
            {
                if(frame<34)
                {
                    if(frame==0)
                    {
                        rig.ShowHands(false);
                        rig.transform.SetPositionAndRotation(original+new Vector3(0,-.52f,-.58f),Quaternion.identity);
                        Physics.SyncTransforms();
                    }
                    cam.localPosition=Vector3.up*1.52f;
                    cam.LookAt(original);
                    lens.fieldOfView=33+8*Ease(frame,10,31);
                    if(frame==18)
                    {
                        FindCommand(id,Act.PocketPick,Token(slot),rig.transform.position);
                        VerifyShift((int)economy.Pocket(id)==slot+1,"Aufnahme des Siegels "+slot);
                    }
                    if(frame==31)
                    {
                        Send(Act.PocketUse);
                        VerifyShift((int)economy.FindEffect(id)==slot+1,"Wirkung "+slot);
                    }
                }
                FindFrame();
            }
            // Find a long downslope from the actual height profile. Stay far
            // enough from the cliff to show a complete braking manoeuvre.
            Vector3 start=Vector3.zero,forward=Vector3.forward;
            float best=-100;
            for(int z=7;z<=53;z+=2)
            for(int x=7;x<94;x+=2)
            for(int j=0;j<12;j++)
            {
                var v=Quaternion.Euler(0,30*j,0)*Vector3.forward;
                var top=Surface(x,z); var end=top+v*34;
                if(end.x<7 || end.x>93 || end.z<6 || end.z>54) continue;
                float score=0,prev=top.y;
                for(int n=1;n<=10;n++)
                {
                    Vector3 p=top+v*(n*3);
                    float h=FindGround(p.x,p.z);
                    score+=(prev-h)*(n<6?1.9f:.5f)-Mathf.Max(0,h-prev)*2;
                    prev=h;
                }
                if(score>best) { best=score;start=top; forward=v; }
            }
            try
            {
                float peak=0; bool braking=false;
                var seal=findSites[0];
                yield return LessonShot(dir,PocketNames[1],(n,t)=>
                {
                    Pickup(0,n,seal);
                    if(n<34) return;
                    if(n==34)
                    {
                        rig.transform.SetPositionAndRotation(start+Vector3.up*.085f,Quaternion.LookRotation(forward));
                        body.enabled=true;
                        Physics.SyncTransforms();
                        ToggleShoulder();
                    }
                    ReturnToEye();
                    var input=new WorkerRig.Motion{Move=n<126?new Vector2(.22f*Mathf.Sin((n-34)*.058f),1):Vector2.zero,Brake=n>=126};
                    rig.Navigate(input,user.TravelSpeed,true,user.JumpHeight,0,true);
                    cam.localRotation=Quaternion.Euler(16+6*Ease(n,120,165),0,0);
                    lens.fieldOfView=57-9*Ease(n,131,185);
                    peak=Mathf.Max(peak,rig.SkateSpeed);
                    braking|=rig.SlideBrake>.91f && rig.SkateSpeed>2;
                    GoldFrame();
                },12);
                VerifyShift(peak>user.TravelSpeed+.6f && braking && rig.SkateSpeed<.2f && rails && rails.Stamps>10,
                    "Abfahrt, Bremse und Spuren "+peak+" / "+rig.SkateSpeed+" / "+user.TravelSpeed+" / "+braking+" / "+(rails?rails.Stamps:0));
                report.AppendLine("Gleitwachs · "+peak.ToString("0.0",WorkshopCulture)+" m/s, gebremst bis zum Halt. "+rails.Stamps+" Kufenspuren.");
                ToggleShoulder();
                body.enabled=false;
                rig.CancelWork();
                TickFinds(31000);
                Equip(0);
                lastTool.Remove(id);
                Vector3 first=Surface(13.125f,1.625f),second=Surface(13.625f,1.625f);
                Vector3 centre=(first+second)*.5f;
                seal=findSites[1];
                int seenPlate=-1;
                // Two chalk circles in the lesson identify the tiny contact points
                // even at 512 px. Only point out a first groove after a real cut.
                var chalk=FindObjects.Loop(site,findRoot,"Erster Schnitt",Color.white,40);
                var next=FindObjects.Loop(site,findRoot,"Zweiter Schnitt",Color.white,40);
                chalk.sharedMaterial=next.sharedMaterial=soundInk;
                chalk.startColor=chalk.endColor=Color.red;
                next.startColor=next.endColor=Color.cyan;
                void Underline(LineRenderer ring,Vector3 at,float radius)
                {
                    for(int i=0;i<ring.positionCount;i++)
                    {
                        float a=i*Mathf.PI*2/ring.positionCount;
                        var p=at+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                        p.y=FindGround(p.x,p.z,true)+.047f;
                        ring.SetPosition(i,p);
                    }
                    ring.startWidth=ring.endWidth=.027f;
                }
                yield return LessonShot(dir,PocketNames[2],(n,t)=>
                {
                    Pickup(1,n,seal);
                    if(n<34) return;
                    if(n==34)
                    {
                        rig.ShowHands(true);
                        rig.transform.SetPositionAndRotation(centre+new Vector3(0,-.47f,-.51f),Quaternion.identity);
                        Physics.SyncTransforms();
                    }
                    var target=Vector3.Lerp(first,second,Ease(n,68,95));
                    cam.localPosition=Vector3.up*1.52f;
                    cam.LookAt(target);
                    lens.fieldOfView=54;
                    rig.WorkInput(n==45 || n==98,false);
                    chalk.enabled=splitMark.ContainsKey(id) && seenPlate<0;
                    next.enabled=n>=80 && chalk.enabled;
                    if(chalk.enabled) Underline(chalk,splitMark[id],.108f);
                    if(next.enabled) Underline(next,second,.13f-.036f*Ease(n,80,94));
                    if(liftedFind && !liftingTin && seenPlate<0) seenPlate=n;
                    if(n>=132)
                    {
                        rig.ShowHands(false);
                        cam.position=centre+new Vector3(.28f-.45f*Ease(n,132,191),.92f,-.79f);
                        cam.LookAt(centre-Vector3.up*.028f);
                    }
                    GoldFrame();
                },12);
                Destroy(chalk.gameObject);Destroy(next.gameObject);
                VerifyShift(seenPlate>95 && economy.FindRemaining(id)==2,"Zwei echte Rinnen und eine Platte "+seenPlate+" / "+economy.FindRemaining(id));
                report.AppendLine("Spaltwachs · Platte bei Schritt "+seenPlate+" gelöst. Zwei Ladungen übrig.");
                // Finish the two other plates with actual contacts between takes.
                for(int i=0;i<5 && economy.FindEffect(id)==PocketWax.Split;i++)
                {
                    yield return new WaitForSecondsRealtime(.8f);
                    foreach(float sx in new[]{14.125f+i,14.625f+i})
                    {
                        var point=Surface(sx,1.625f);
                        rig.transform.position=point+new Vector3(0,-.52f,-.22f);
                        cam.localPosition=Vector3.up*1.52f;cam.LookAt(point);
                        Send(Act.Cut,0);
                        yield return new WaitForSecondsRealtime(.16f);
                    }
                }
                VerifyShift(economy.FindEffect(id)==PocketWax.Empty,"Fehlende Platten");
                rig.CancelWork();lastTool.Remove(id);surface.Flush();
                var origin=Surface(5.125f,2.875f);
                float bestSurvey=60;
                foreach(var find in digSite.Finds)
                {
                    if(find.Kind!=FindKind.Treasure) continue;
                    float x=find.Position.X,z=find.Position.Z;
                    if(x<6 || z<5 || x>93 || z>53 || x+z>=bestSurvey) continue;
                    origin=Surface(x-3.1f,z-.6f);
                    bestSurvey=x+z;
                }
                seal=findSites[2];
                int hit=-1;
                yield return LessonShot(dir,PocketNames[3],(n,t)=>
                {
                    Pickup(2,n,seal);
                    if(n<34) return;
                    if(n==34)
                    {
                        rig.ShowHands(true);
                        rig.transform.SetPositionAndRotation(origin+new Vector3(0,-.48f,-.54f),Quaternion.identity);
                        Physics.SyncTransforms();
                    }
                    cam.localPosition=Vector3.up*1.52f;cam.LookAt(origin);lens.fieldOfView=58;
                    rig.WorkInput(n==53,false);
                    if(economy.FindRemaining(id)==2 && hit<0) hit=n;
                    if(hit>=0)
                    {
                        // Slow the real resonance down to show its two separate waves.
                        float k=Ease(n,hit,hit+28),tracking=Ease(n,hit+39,hit+111);
                        // Keep the expanding ring inside the moving camera until
                        // the whole search area is in view.
                        float age=.074f*k+Mathf.Max(0,n-hit-28)*.021f;
                        chimeTime=Time.unscaledTime-age;
                        RunChime();
                        soundWave.startWidth=soundWave.endWidth=.052f+.095f*k;
                        soundEcho.startWidth=soundEcho.endWidth=.146f;
                        float span=Vector3.Distance(origin,answerAt);
                        Vector3 focus=Vector3.Lerp(Vector3.Lerp(origin,answerAt,.46f),answerAt,tracking);
                        float height=Mathf.Lerp(Mathf.Max(5,span*1.3f),2.65f,tracking);
                        if(k>.20f) rig.ShowHands(false);
                        cam.position=Vector3.Lerp(cam.position,focus+new Vector3(-height*.18f,height,-height*.71f),k);
                        cam.LookAt(Vector3.Lerp(origin,focus,k));
                    }
                    GoldFrame();
                },12);
                VerifyShift(hit>53 && answerHeard && echoPlayed && economy.FindRemaining(id)==2,"Schallring und Antwort "+hit);
                report.AppendLine("Glockenwachs · Auslösender Schnitt bei Schritt "+hit+", Antwort nach "+
                    Vector3.Distance(origin,answerAt).ToString("0.0",WorkshopCulture)+" m. Zwei Ladungen übrig.");
                report.AppendLine("Drei Lehrfilme aus dem echten Revier mit je 96 Bildern · 15 Bilder pro Sekunde.");
            }
            finally
            {
                if(shoulderView) ToggleShoulder();
                rig.CancelWork(); rig.ShowHands(true); body.enabled=true;
                galleryCloseup=false; lens.fieldOfView=fov;
                Time.captureFramerate=rate; EndSession();
            }
        }
    }
}
