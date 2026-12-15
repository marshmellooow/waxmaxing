using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Vector2 CheckPin(Sign icon,int slot=-1)
        {
            for(int i=0;i<pinCount;i++)
            {
                if(pins[i].Icon!=icon || pins[i].Slot!=slot || !pins[i].Visible) continue;
                VerifyShift(HitPin(pins[i].Point)==i,"Klickziel verdeckt "+icon+" / "+slot);
                return pins[i].Point;
            }
            throw new InvalidDataException("Symbol fehlt "+icon+" / "+slot+" · "+filter+" · "+pinCount);
        }
        IEnumerator ClickAt(Vector2 point)
        {
            yield return PadClick(point.x,point.y);
            yield return null;
            if(!mapTurning) yield break;
            float deadline=Time.unscaledTime+1;
            while(mapTurning && Time.unscaledTime<deadline) yield return null;
            VerifyShift(!mapTurning && mapPitch==(atlas3D?35:67),"Perspektive rastet ein");
        }
        IEnumerator AtlasGesture(Vector2 from,Vector2 to,PadKey key)
        {
            yield return null;
            for(int n=0;n<6;n++)
            {
                padCursor=Vector2.Lerp(from,to,n/4f);
                cursorStarted=true;
                gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)(n<5?key:0)},true,false);
                PadCursorStep(.0333f);yield return null;
            }
            yield return null;
        }
        void TestReliefHits(StringBuilder report)
        {
            // Validate the hit itself, including occluded samples. A lower point
            // hidden by a nearer ridge must return the front face on the same ray.
            int direct=0,hidden=0,misses=0;
            float error=0;
            var details=new StringBuilder();
            foreach(int yaw in new[]{-23,0,45,90,134,178,-137,-90})
            foreach(int pitch in new[]{35,67,80})
            {
                var v=new RevierView(atlasArea,RevierView.Home,pitch,yaw,1);
                for(int x=5;x<100;x+=10)
                for(int z=5;z<60;z+=10)
                {
                    Vector3 p=SurfacePin(x,z);
                    Vector2 aim=v.Pin(p);
                    bool found=relief.Pick(v,aim,out var q);
                    float offset=Vector2.Distance(v.Pin(q),aim);
                    bool visible=found && offset<.03f && (p-q).sqrMagnitude<.075f*.075f;
                    if(visible) {direct++;error=Mathf.Max(error,(p-q).magnitude);continue;}
                    bool front=found && offset<.03f && Vector3.Dot(v.Forward,p-q)>0 &&
                        (RevierRelief.OnWax(q)?Mathf.Abs(q.y-relief.Level(q.x,q.z))<.004f:Mathf.Abs(q.y)<.004f);
                    if(front) {hidden++;continue;}
                    if(misses<5) details.Append(" / "+pitch+"° "+yaw+"° "+p.ToString("F4")+" → "+q.ToString("F4")+" Hit "+found);
                    misses++;
                }
            }
            report.AppendLine("24 Blickwinkel, "+direct+" direkte Treffer, maximal "+(error*100).ToString("F2",WorkshopCulture)+
                " cm Abweichung. "+hidden+" verdeckte Punkte auf der sichtbaren Vorderseite getroffen.");
            VerifyShift(misses==0,"Kartenrückprojektion "+misses+" / "+(misses+direct+hidden)+details);
        }

        IEnumerator AtlasFormats(string dir,StringBuilder report)
        {
            int oldW=Screen.width,oldH=Screen.height;
            VerifyShift(visualCheck && proofTarget && !Screen.fullScreen,"Nur das versteckte Testfenster skalieren");
            try
            {
                foreach(var resolution in new[]{new Vector2Int(1000,720),new Vector2Int(1024,768),
                    new Vector2Int(1366,768),new Vector2Int(1680,720)})
                {
                    int w=resolution.x,h=resolution.y;
                    Screen.SetResolution(w,h,FullScreenMode.Windowed);
                    yield return WaitForSkillFrameSize(w,h);
                    yield return null;yield return null;
                    float u=Mathf.Min(w/1000f,h/720f);
                    VerifyShift(Mathf.Abs(canvasW-w/u)<.01f && Mathf.Abs(canvasH-h/u)<.01f && atlasShowing &&
                        atlasSide.xMax<canvasW && atlasArea.xMax<atlasSide.x,"Buch und Karte "+resolution);
                    var point=SurfacePin(62,23);
                    Vector2 aim=atlas.Pin(point);
                    VerifyShift(relief.Pick(atlas,aim,out var target) && (target-point).magnitude<.06f,"Hang im Testfenster");
                    padCursor=aim*u;
                    cursorStarted=true;
                    gamepad.Sample(new WorkshopPad.State {LX=12000},true,false);
                    yield return CaptureFrame(dir,"08-Karte-"+w+".png",_=>{});
                    yield return ClickAt(aim*u);
                    VerifyShift(waypoint.HasValue && Vector2.Distance(atlas.Pin(waypoint.Value),aim)<4,"Skalierter Klick "+resolution);
                    yield return ClickAt(ModeTab(true).center*u);
                    VerifyShift(atlas3D && waypoint.HasValue,"Umschalten "+resolution);
                    yield return CaptureFrame(dir,"09-Relief-"+w+".png",_=>{});
                    ClearDestination();
                    ShowPocketFilm(PocketWax.Split);
                    yield return null;
                    yield return CaptureFrame(dir,"10-Film-"+w+".png",_=>{});
                    VerifyShift(GuidePlayer.width>585 && GuidePlayer.xMax<canvasW && GuideGroup(4).xMax<GuidePlayer.x,
                        "Filmspalten "+resolution);
                    ToggleHandbook();gamepad.Clear();
                    yield return null;yield return null;
                    VerifyShift(AtlasOpen && atlas3D && filter==MapLayer.Overview && relief.Picture,"Kartenrückkehr "+resolution);
                    yield return ClickAt(ModeTab(false).center*u);
                    VerifyShift(!atlas3D,"Zurück in 2,5D "+resolution);
                    report.AppendLine("Fenster "+w+" × "+h+" · Höhenanzeige, Zielklick, Perspektivwechsel und Rückkehr aus dem Film.");
                }
            }
            finally
            {
                gamepad.Clear();
                if(Screen.width!=oldW || Screen.height!=oldH)
                    Screen.SetResolution(oldW,oldH,FullScreenMode.Windowed);
            }
            yield return WaitForSkillFrameSize(oldW,oldH);
        }

        IEnumerator AtlasCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(proofTarget && AudioListener.volume==0,"Stummes Kartenprofil");
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            surface.Flush();showFps=false; noticeUntil=0;
            int revision=field.Revision;
            ToggleOrdersKey(true);
            yield return null;yield return null;
            VerifyShift(AtlasOpen && relief!=null && relief.Picture && !atlas3D,"Kartenstart");
            VerifyShift(CheckPin(Sign.Pointer)!=CheckPin(Sign.Fire),"Ofen und Spieler getrennt");
            gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.Up},true,false);
            VerifyShift(Tapped("Chart") && !Tapped("Orders") && !gamepad.Action("Ready"),"Steuerkreuz schließt nur die Karte");
            gamepad.Clear();
            yield return GalleryFrame(dir,"01-Ueberblick.png",report);
            int before=relief.Renders;
            yield return null;yield return null;
            VerifyShift(relief.Renders==before,"Unveränderte Karte erneut gerendert");
            yield return ClickAt(CheckPin(Sign.Fire));
            VerifyShift(waypoint==Workshop.Furnace,"Klick auf Ofen");
            yield return ClickAt(ModeTab(true).center);
            VerifyShift(atlas3D && waypoint==Workshop.Furnace,"Ziel beim Kippen verloren");
            gamepad.Clear();yield return null;
            yield return GalleryFrame(dir,"02-Raummodell.png",report);
            Vector2 start=atlasArea.center;
            yield return AtlasGesture(start,start+new Vector2(157,27),PadKey.A);
            VerifyShift(mapYaw< -60 && mapPitch>38 && waypoint==Workshop.Furnace,"Drehen hat Ziel gesetzt");
            yield return GalleryFrame(dir,"03-Drehen.png",report);
            yield return ClickAt(NorthKey.center);
            VerifyShift(mapYaw==0 && atlas3D && waypoint==Workshop.Furnace,"Norden wiederfinden");
            yield return ClickAt(MapControl(1).center);
            VerifyShift(mapZoom>1.3f,"Vergrößern");
            yield return AtlasGesture(start,start+new Vector2(-60,-16),PadKey.X);
            VerifyShift(waypoint==Workshop.Furnace && (mapCentre-RevierView.Home).sqrMagnitude>4,"Verschieben hat Ziel gelöscht");
            yield return ClickAt(MapControl(3).center);
            VerifyShift(mapZoom==1 && mapYaw== -23,"Ansicht zurücksetzen");
            TestReliefHits(report);
            Vector3 ridge=SurfacePin(71.3f,36.7f);
            yield return ClickAt(atlas.Pin(ridge));
            VerifyShift(waypoint.HasValue && Vector2.Distance(atlas.Pin(waypoint.Value),atlas.Pin(ridge))<4,"Wegpunkt am Hang");
            yield return ClickAt(FilterTab((int)MapLayer.Finds).center);
            VerifyShift(visibleFounds>1 && filter==MapLayer.Finds,"Fundfilter");
            int chest=NearestPin();
            var chosen=pins[chest].Locker;
            yield return ClickAt(CheckPin(Sign.Chest,chosen.Id));
            VerifyShift(markedLocker==chosen,"Fundlot setzen");
            yield return GalleryFrame(dir,"04-Fundorte.png",report);
            yield return ClickAt(ModeTab(false).center);
            yield return ClickAt(FilterTab((int)MapLayer.Groves).center);
            int flower=pins[NearestPin()].Slot;
            yield return ClickAt(CheckPin(Sign.Bloom,flower));
            VerifyShift(markedLocker==null && flowerTarget==flower && padMarker<0,"Blütenziel");
            yield return GalleryFrame(dir,"05-Blueten.png",report);
            yield return ClickAt(FilterTab((int)MapLayer.Pastilles).center);
            for(int i=0;i<Economy.PocketSites;i++) CheckPin(Sign.Pastille,i);
            yield return ClickAt(CheckPin(Sign.Pastille,2));
            VerifyShift(pocketTarget==2 && waypoint==findSites[2],"Pastille anpeilen");
            yield return GalleryFrame(dir,"06-Pastillen.png",report);
            yield return ClickAt(ModeTab(true).center);
            yield return ClickAt(FocusGoal.center);
            yield return AtlasGesture(start,start+new Vector2(59,19),PadKey.A);
            var viewBeforeFilm=atlas;
            VerifyShift(atlas3D && mapZoom>2 && mapYaw< -30,"Vergrößertes Siegel in 3D");
            yield return ClickAt(new Vector2(atlasSide.x+107,atlasSide.yMax-138));
            VerifyShift(page==Page.Handbook && LessonWax==PocketWax.Bell && strip && !relief.Picture,"Von Karte zum Glockenwachs");
            ToggleHandbook();yield return null;yield return null;
            VerifyShift(AtlasOpen && filter==MapLayer.Pastilles && pocketTarget==2 && !strip,"Rückkehr zur Karte");
            VerifyShift(atlas3D && relief.Picture && atlas.Centre==viewBeforeFilm.Centre &&
                atlas.Face==viewBeforeFilm.Face && atlas.Scale==viewBeforeFilm.Scale,"Kartenausschnitt nach dem Film");
            yield return GalleryFrame(dir,"06a-Zurueck-vom-Film.png",report);
            yield return ClickAt(ModeTab(false).center);
            yield return ClickAt(MapControl(2).center);
            VerifyShift(Vector2.Distance(atlas.Pin(rig.transform.position),atlasArea.center)<1,"Auf Spieler zentrieren");
            yield return GalleryFrame(dir,"07-Giesshof.png",report);
            yield return ClickAt(FocusGoal.center);
            VerifyShift(Vector2.Distance(atlas.Pin(waypoint.Value),atlasArea.center)<1,"Auf Ziel zentrieren");
            yield return ClickAt(new Vector2(atlasSide.x+113,atlasSide.yMax-23));
            VerifyShift(!waypoint.HasValue && pocketTarget<0 && padMarker<0 && markedLocker==null,"Ziel löschen");
            yield return ClickAt(ModeTab(true).center);
            ToggleOrdersKey(true);
            VerifyShift(page==Page.Game && !relief.Picture,"Kartenkamera freigeben");
            ToggleOrdersKey(true);
            yield return null; yield return null;
            VerifyShift(!atlas3D && mapZoom==1 && filter==MapLayer.Overview && field.Revision==revision,"Neue Karte im Überblick");
            sampledSteadyUi=true;
            TurnMap(true);
            VerifyShift(!mapTurning && mapPitch==35 && mapYaw== -23,"Ruhige Ansicht ohne Kamerafahrt");
            TurnMap(false);sampledSteadyUi=false;
            VerifyShift(!mapTurning && mapPitch==67 && mapYaw==0,"Ruhige Übersicht");
            gamepad.Clear();
            yield return AtlasFormats(dir,report);
            sampledSteadyUi=null;
            ToggleOrdersKey(true);gamepad.Clear();
            report.AppendLine("Übersicht, 3D, Drehung, Verschieben, Zoom, Filter, Zielwechsel, Rückkehr aus dem Film. "+
                "Keine laufende zweite Kamera im Spiel.");
            EndSession();
        }
    }
}
