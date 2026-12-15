using System;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly FullScreenMode[] DisplayModes = {FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen};
        static readonly string[] DisplayNames = {"Fenster", "Randlos", "Exklusiv"};
        static readonly int[] FrameLimits = {30, 45, 60, 72, 90, 120, 144};
        const string ShowFpsKey="graphics.showFps";
        bool showFps;
        int fpsFrames;
        float fpsSeconds;
        string fpsLabel;
        float RightHudTop => showFps?48:20;
        bool throttled;
        int foregroundSync,foregroundRate,backgroundRate;

        void PaceWindow(bool focused)
        {
            if(focused)
            {
                if(!throttled) return;
                QualitySettings.vSyncCount=foregroundSync;
                Application.targetFrameRate=foregroundRate;
                throttled=false;
                return;
            }
            if(playing && (page==Page.Game || page==Page.Driving)) SetPage(trial?Page.TrailPause:Page.Pause);
            int limit=networked || page==Page.Connecting || page==Page.Launch?30:12;
            if(!throttled)
            {
                foregroundSync=QualitySettings.vSyncCount;
                foregroundRate=Application.targetFrameRate;
                QualitySettings.vSyncCount=0;
                throttled=true;
            }
            else if(limit==backgroundRate) return;
            Application.targetFrameRate=backgroundRate=limit;
        }

        void SampleFps(float seconds)
        {
            fpsSeconds+=seconds;
            fpsFrames++;
            if(fpsSeconds<.5f) return;
            fpsLabel=Mathf.RoundToInt(fpsFrames/fpsSeconds)+" FPS";
            fpsSeconds=0; fpsFrames=0;
        }

        void DrawFps()
        {
            if(!showFps || fpsLabel==null || Event.current.type!=EventType.Repaint) return;
            var badge=new Rect(canvasW-113,8,91,29);
            WaxInterface.Well(badge);
            GUI.Label(badge,fpsLabel,keycap);
        }

        static void ApplyFramePacing()
        {
            SetFramePacing(ShiftPrefs.GetInt("graphics.vsync",0)==1,ShiftPrefs.GetInt("graphics.fps",60));
        }
        static void SetFramePacing(bool sync,int limit)
        {
            QualitySettings.vSyncCount=sync?1:0;
            Application.targetFrameRate=Array.IndexOf(FrameLimits,limit)>=0?limit:60;
        }

        static void SetDisplayMode(FullScreenMode mode)
        {
            var monitor=Screen.mainWindowDisplayInfo;
            int w=monitor.width>0?monitor.width:Screen.currentResolution.width;
            int h=monitor.height>0?monitor.height:Screen.currentResolution.height;
            if(mode==FullScreenMode.Windowed)
            {
                w=Math.Min(w,ShiftPrefs.GetInt("graphics.windowWidth",1280));
                h=Math.Min(h,ShiftPrefs.GetInt("graphics.windowHeight",720));
            }
            Screen.SetResolution(w,h,mode);
        }

        static void RestoreDisplay(string[] args)
        {
            ApplyFramePacing();
            if(!ShiftPrefs.HasKey("graphics.mode") || Array.IndexOf(args,"-screen-fullscreen")>=0 ||
               Array.IndexOf(args,"-screen-width")>=0 || Array.IndexOf(args,"-window-mode")>=0) return;
            var saved=(FullScreenMode)ShiftPrefs.GetInt("graphics.mode");
            if(Array.IndexOf(DisplayModes,saved)>=0 && Screen.fullScreenMode!=saved) SetDisplayMode(saved);
        }

        void DisplayOptions()
        {
            Write(7,0,238,42,"Bildschirmmodus",text);
            for(int i=0;i<DisplayModes.Length;i++)
            {
                var mode=DisplayModes[i];
                if(!Button(230+i*147,0,140,41,DisplayNames[i],Screen.fullScreenMode==mode) || Screen.fullScreenMode==mode) continue;
                if(Screen.fullScreenMode==FullScreenMode.Windowed)
                {
                    ShiftPrefs.SetInt("graphics.windowWidth",Screen.width);
                    ShiftPrefs.SetInt("graphics.windowHeight",Screen.height);
                }
                ShiftPrefs.SetInt("graphics.mode",(int)mode);
                SetDisplayMode(mode); ShiftPrefs.Save();
            }
            int old=ShiftPrefs.GetInt("graphics.vsync",0);
            Toggle(55,"Vertikale Synchronisation (VSync)","graphics.vsync",false);
            if(old!=ShiftPrefs.GetInt("graphics.vsync",0)) { ApplyFramePacing(); ShiftPrefs.Save(); }
            Write(7,110,218,42,"Bildrate (FPS)",text);
            if(QualitySettings.vSyncCount>0)
                Write(230,110,440,42,"Mit der Bildwiederholrate des Monitors synchronisiert",small);
            else for(int i=0;i<FrameLimits.Length;i++)
            {
                int fps=FrameLimits[i];
                if(!Button(230+i*63,110,57,41,fps.ToString(),Application.targetFrameRate==fps)) continue;
                ShiftPrefs.SetInt("graphics.fps",fps); ApplyFramePacing(); ShiftPrefs.Save();
            }
            bool enabled=Toggle(165,"FPS anzeigen",ShowFpsKey,false);
            if(enabled!=showFps)
            {
                showFps=enabled;
                fpsFrames=0; fpsSeconds=0; fpsLabel=null;
                ShiftPrefs.Save();
            }
        }
    }
}
