using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Optional silent walkthrough. Keep every frame in a single stream so
        // capturing a clip does not create hundreds of synced screenshots.
        IEnumerator RevierFilm(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Aufnahmeprofil");
            Random.InitState(7341);
            yield return StartQuarryCheck();
            teachPlayer=showFps=false;tutorialStep=TutorialStep.Skipped;
            noticeUntil=0;context="";sampledSteadyUi=false;gamepad.Clear();
            surface.Flush();RefreshFindSites();
            string id=net.LocalPlayerId;
            var hand=rig.Eye.transform;
            var body=rig.GetComponent<CharacterController>();body.enabled=false;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var view=new Rect(0,0,frame.width,frame.height);
            var end=new WaitForEndOfFrame();
            int previous=Time.captureFramerate;
            const int rate=24,frames=rate*27;
            int movingViews=0;
            try
            {
                Time.captureFramerate=rate;
                rig.transform.SetPositionAndRotation(new Vector3(12.125f,.035f,-.39f),Quaternion.identity);
                hand.localPosition=Vector3.up*1.52f;
                Physics.SyncTransforms();Equip(0);lastTool.Remove(id);
                Vector3 site=default;
                using(var movie=new FileStream(Path.Combine(dir,"Wegweiser.mjpg"),FileMode.Create,FileAccess.Write,FileShare.None,131072))
                for(int n=0;n<frames;n++)
                {
                    float t=(float)n/rate;
                    float Move(float start,float finish)=>Mathf.SmoothStep(0,1,(t-start)/(finish-start));
                    if(n<84)
                    {
                        hand.localRotation=Quaternion.Euler(8+38*Move(.34f,1.43f),-14+29*Move(1.38f,3.15f),0);
                        if(n==35) rig.WorkInput(true,false);
                        if(n==74) rig.CancelWork();
                        GoldFrame();
                    }
                    if(n==84)
                    {
                        VerifyShift(economy.Get(id).Inventory>0,"Wachs auf der Klinge");
                        surface.Flush();
                        ToggleOrdersKey(true);
                    }
                    if(n==120)
                    {
                        VerifyShift(AtlasOpen && !atlas3D,"Karte beginnt in 2,5D");
                        UsePin(NearestPin());
                    }
                    if(n==156)
                    {
                        VerifyShift(waypoint==Workshop.Furnace,"Ofenziel im Film");
                        TurnMap(true);
                    }
                    if(mapTurning) movingViews++;
                    if(n>=168 && n<228)
                    {
                        mapYaw=-23+52*Move(7,9.3f);
                        mapPitch=35-12*Move(7,8.15f)+14*Move(8.15f,9.3f);
                    }
                    if(n==228)
                    {
                        VerifyShift(movingViews>=2 && !mapTurning && atlas3D,"Fließender Wechsel zum Relief");
                        filter=MapLayer.Pastilles;
                    }
                    if(n==252)
                    {
                        UsePin(HitPin(CheckPin(Sign.Pastille,1)));
                        site=findSites[1];
                    }
                    if(n>=254 && n<=270) ZoomChart(1.045f,atlas.Pin(site));
                    if(n==288)
                    {
                        VerifyShift(pocketTarget==1 && mapZoom>1.8f,"Spaltwachs in 3D");
                        ToggleOrdersKey(true);
                        rig.transform.SetPositionAndRotation(site+new Vector3(0,-.52f,-.58f),Quaternion.identity);
                        hand.localPosition=Vector3.up*1.52f;hand.LookAt(site);Physics.SyncTransforms();
                        VerifyShift(FindUse(rig.transform.position,false) && looseWax==PocketWax.Split,"Siegel an der markierten Stelle");
                    }
                    if(n==336)
                    {
                        VerifyShift(FindUse(rig.transform.position,true) && economy.Pocket(id)==PocketWax.Split,"Einstecken");
                        context="";looseWax=PocketWax.Empty;noticeUntil=0;
                        RefreshFindSites();TrackDestination();
                    }
                    if(n>=336 && n<384) hand.localRotation=Quaternion.Euler(58-46*Move(14.03f,15.2f),0,0);
                    if(n==384)
                    {
                        TogglePocketFilm();
                        VerifyShift(page==Page.Handbook && LessonWax==PocketWax.Split && strip,"Film zur Dose");
                    }
                    if(n>=384 && n<564)
                    {
                        // Pause on the lifted plate for one second.
                        int k=n-384;
                        int lesson=Mathf.Min(95,(k-Mathf.Clamp(k-87,0,24))*15/rate);
                        SetLessonFrame(lesson,k<87 || k>=111);
                    }
                    if(n==564)
                    {
                        TogglePocketFilm();
                        VerifyShift(page==Page.Game && economy.Pocket(id)==PocketWax.Split,"Ladung nach Film");
                    }
                    if(n==594)
                    {
                        Send(Act.PocketUse);
                        VerifyShift(economy.FindEffect(id)==PocketWax.Split && economy.FindRemaining(id)==3,"Nutzung mit drei Ladungen");
                    }
                    if(n>=288 && page==Page.Game)
                    {
                        if(n>=594) hand.localRotation=Quaternion.Euler(12+24*Move(24.85f,26.8f),0,0);
                        FindFrame();
                    }
                    yield return end;
                    var old=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=proofTarget;
                        frame.ReadPixels(view,0,0,false);
                        var bytes=frame.EncodeToJPG(94);
                        movie.Write(bytes,0,bytes.Length);
                    }
                    finally { RenderTexture.active=old; }
                    yield return null;
                }
                report.AppendLine(frames+" Bilder bei "+rate+" Hz. Abbau, Ofen, Relief, Ziel, Aufnahme, Film und Aktivierung. Ohne Tonspur.");
            }
            finally
            {
                rig.CancelWork();body.enabled=true;Destroy(frame);
                sampledSteadyUi=null;Time.captureFramerate=previous;EndSession();
            }
        }
    }
}
