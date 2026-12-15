using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator GuestMotionFrames(StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            Physics.SyncTransforms();
            var saved=economy;
            string host=net.LocalPlayerId;
            const string guest="jump-peer";
            float before=Time.captureDeltaTime;
            var visitor=new Visitor();
            try
            {
                economy=new Economy(host,6);
                VerifyShift(owner && economy.Join(guest),"Bewegungsprüfung benötigt ein zweites Profil.");
                Time.captureDeltaTime=1f/60;
                int accepted=0,skipped=0,flights=0,oldDenied=0,sequenceNo=0;
                float clock=10;
                var trace=new Vector3[88];
                var profile=economy.Get(guest);
                for(int tier=0;tier<3;tier++)
                {
                    if(tier>0) profile.Upgrades|=ShopCatalog.Flag(tier==1?UpgradeId.Jump1:UpgradeId.Jump2);
                    rig.ResetToDeck();
                    float peak=0;
                    for(int i=0;i<trace.Length;i++)
                    {
                        yield return null;
                        rig.Navigate(new WorkerRig.Motion{Jump=i==12},profile.TravelSpeed,true,profile.JumpHeight,0,false);
                        var p=rig.transform.position;
                        trace[i]=new Vector3(Mathf.Round(p.x*100),Mathf.Round(p.y*100),Mathf.Round(p.z*100))*.01f;
                        peak=Mathf.Max(peak,p.y);
                    }
                    VerifyShift(peak>profile.JumpHeight-.18f && trace[87].y<.12f,"Sprungkurve des Controllers "+tier+" / "+peak);
                    // Replay measured controller samples at different rates and
                    // phases. Delayed arrivals share one host frame at times.
                    foreach(int stride in new[]{3,5,7})
                    for(int offset=0;offset<stride;offset++)
                    for(int link=0;link<4;link++)
                    {
                        float first=0,top=0;
                        bool oldReject=false;
                        int k=0;
                        for(int i=offset;i<trace.Length;i+=stride,k++)
                        {
                            if(link>=2 && (k+offset)%7==3) { skipped++; continue; }
                            float delay=link*.05f+(link>0?(k*37+offset*11)%91*.001f:0);
                            if(link==3 && k==4) delay+=.12f;
                            float now=Mathf.Max(visitor.Seen,clock+i/60f+delay);
                            var pose=new Pose { Feet=trace[i],Number=++sequenceNo };
                            if(pose.Feet.y>.16f)
                            {
                                if(first==0) first=now;
                                float t=Mathf.Max(0,now-first-.12f);
                                if(pose.Feet.y>trace[10].y+Mathf.Sqrt(39.2f*profile.JumpHeight)*t-9.8f*t*t+.42f)
                                    oldReject=true;
                            }
                            VerifyShift(PlaceAt(guest,visitor,pose,null,now),"Gast abgewiesen bei Stufe "+tier+" / "+stride+
                                " / "+link+" Bild "+i+" · "+pose.Feet);
                            top=Mathf.Max(top,visitor.Feet.y);
                            accepted++;
                        }
                        VerifyShift(top>.50f && visitor.AirSince==0,"Absprung oder Landung fehlt");
                        if(oldReject) oldDenied++;
                        clock+=2.5f; flights++;
                    }
                    report.AppendLine("Sprung "+(tier+1)+" mit dem CharacterController, Höhe "+
                        (peak-trace[10].y).ToString("F2",WorkshopCulture)+" m.");
                }
                VerifyShift(oldDenied>0,"Die ursprüngliche Ablehnung wurde nicht reproduziert");
                report.AppendLine(flights+" Sprungfolgen bei 8,6 bis 20 Aktualisierungen/s, bis 150 ms Grundverzögerung je Richtung plus Schwankungen. "+
                    skipped+" Pakete ausgelassen. "+accepted+" Positionen angenommen. Die alte Höhenformel hätte in "+oldDenied+
                    " Folgen mindestens eine gültige Position abgewiesen.");
                var walk=visitor.Feet;
                for(int i=0;i<80;i++)
                {
                    float distance=Mathf.PingPong(i*.25f,1.5f);
                    var p=walk+Vector3.right*distance;
                    float now=clock+i*.05f+(i%6==0?.09f:0);
                    var pose=new Pose { Feet=p,Number=++sequenceNo };
                    VerifyShift(PlaceAt(guest,visitor,pose,null,Mathf.Max(visitor.Seen,now)),"Gehen unter Jitter "+i);
                    AdvanceVisitorFacing(visitor,.05f);
                }
                for(int i=0;i<24;i++) AdvanceVisitorFacing(visitor,1/60f);
                VerifyShift((visitor.Model.transform.position-visitor.Feet).sqrMagnitude<.0001f,"Gegenspieler kommt zur Ruhe");
                var start=visitor.Feet;
                var invalid=new Pose{Feet=start+Vector3.right*11,Number=++sequenceNo};
                clock+=5;
                VerifyShift(!PlaceAt(guest,visitor,invalid,null,clock) && !CorrectionDue(visitor,clock) &&
                    CorrectionDue(visitor,clock+.16f) && visitor.Feet==start,"Ein einzelner Ausreißer erzeugt keine Korrektur");
                invalid.Feet=start+Vector3.up*2.7f; invalid.Number++;
                VerifyShift(!PlaceAt(guest,visitor,invalid,null,clock+.3f),"Zu hoher Sprung");
                invalid.Feet=start+Vector3.up*.6f; invalid.Number++; invalid.Thrusting=true;
                VerifyShift(!PlaceAt(guest,visitor,invalid,null,clock+.4f),"Schub ohne Jetpack");
                invalid.Thrusting=false; invalid.Number++;
                VerifyShift(PlaceAt(guest,visitor,invalid,null,clock+.5f) && visitor.InvalidSince<0,"Erholung nach verworfenem Paket");
                invalid.Number++;
                VerifyShift(!PlaceAt(guest,visitor,invalid,null,clock+2),"Schweben ohne Jetpack");
                yield return CheckRunningJumps(guest,report);
                var local=economy.Get(host);
                local.Upgrades|=ShopCatalog.Flag(UpgradeId.Jump1)|ShopCatalog.Flag(UpgradeId.Jet1);
                TestJetAuthority(host);
                rig.ResetToDeck();
                Vector3 from=rig.transform.position;
                rig.ReconcileFeet(from+Vector3.right*.45f);
                VerifyShift(rig.transform.position==from,"Kleine Korrektur darf nicht teleportieren");
                for(int i=0;i<20;i++) { yield return null; rig.Navigate(default,5,true,1,0,false); }
                VerifyShift(Mathf.Abs(rig.transform.position.x-from.x-.45f)<.025f,"Weiche Korrektur zum Host");
                report.AppendLine("Lauf, Richtungswechsel, Ausreißer, weiche Korrektur, Sprunggrenze, Bodenhaftung und Jet-Tank geprüft.");
                Debug.Log("WAX_GUEST_MOTION jumps="+flights+" accepted="+accepted+" dropped="+skipped+" oldRejected="+oldDenied+" newRejected=0");
            }
            finally
            {
                if(visitor.Model) Destroy(visitor.Model);
                economy=saved; rig.ResetToDeck(); Time.captureDeltaTime=before;
            }
        }

        IEnumerator CheckRunningJumps(string guest,StringBuilder report)
        {
            // Repeat jumps along the flat apron. A buffered press three frames
            // before landing can put the entire contact between two packets.
            var profile=economy.Get(guest);
            var prior=profile.Upgrades;
            var visitor=new Visitor();
            try
            {
                profile.Upgrades=0;
                rig.ResetToDeck();
                rig.transform.rotation=Quaternion.identity;
                var trace=new Vector3[188];
                int peaks=0;
                for(int i=0;i<trace.Length;i++)
                {
                    yield return null;
                    var input=new WorkerRig.Motion {
                        Move=i<8 || i>=168?Vector2.zero:i<88?Vector2.right:Vector2.left,
                        Jump=i==12 || i==47 || i==85 || i==123
                    };
                    rig.Navigate(input,profile.TravelSpeed,true,profile.JumpHeight,0,false);
                    Vector3 p=rig.transform.position;
                    trace[i]=new Vector3(Mathf.Round(p.x*100),Mathf.Round(p.y*100),Mathf.Round(p.z*100))*.01f;
                    if(i>0 && trace[i-1].y<.7f && trace[i].y>=.7f) peaks++;
                }
                VerifyShift(peaks==4 && trace[87].x-trace[7].x>4 && trace[187].y<.12f,
                    "Vier echte Anlaufsprünge "+peaks+" / "+trace[87]+" / "+trace[187]);
                int sequenceNo=0,skipped=0,missed=0,outdated=0;
                const int variants=120;
                for(int variant=0;variant<variants;variant++)
                {
                    float clock=30+5*variant;
                    float high=0;
                    int stride=3+variant%5;
                    var arrivals=new System.Collections.Generic.List<(float time,int frame)>();
                    for(int i=variant%stride;i<trace.Length;i+=stride)
                    {
                        if(i>12 && i<164 && (i+variant)%13==0) { skipped++;continue; }
                        arrivals.Add((clock+i/60f+.075f+(i*29+variant*7)%105*.001f,i));
                    }
                    arrivals.Sort((a,b)=>a.time.CompareTo(b.time));
                    int latest=-1;
                    foreach(var packet in arrivals)
                    {
                        if(packet.frame<=latest) { outdated++;continue; }
                        latest=packet.frame;
                        var pose=new Pose { Feet=trace[latest],Number=++sequenceNo };
                        if(!PlaceAt(guest,visitor,pose,null,packet.time))
                        {
                            missed++;
                            VerifyShift(!CorrectionDue(visitor,packet.time),"Anlaufsprung würde zurückgesetzt bei Variante "+
                                variant+" Bild "+latest+" / "+visitor.Feet+" → "+pose.Feet);
                        }
                        high=Mathf.Max(high,visitor.Feet.y);
                    }
                    VerifyShift(high>.72f && visitor.AirSince==0 && visitor.InvalidSince<0 &&
                        Vector3.Distance(visitor.Feet,trace[187])<.04f,"Landung nach Anlaufsprüngen "+variant);
                }
                report.AppendLine((variants*peaks)+" Anlaufsprünge mit Richtungswechsel. "+skipped+" Paketverluste, "+outdated+
                    " verspätete Positionspakete, "+missed+" verworfene Proben, keine Rücksetzung.");
                Debug.Log("WAX_RUNNING_JUMPS jumps="+(variants*peaks)+" dropped="+skipped+" stale="+outdated+" discarded="+missed+" corrections=0");
            }
            finally
            {
                if(visitor.Model) Destroy(visitor.Model);
                profile.Upgrades=prior;
            }
        }
    }
}
