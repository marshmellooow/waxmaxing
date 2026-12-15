using System;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        StudioOpening opening;
        bool pausedForOpening;
        double openingTime;

        void BeginOpening()
        {
            try { opening=new StudioOpening(StillWax); }
            catch(Exception e)
            {
                // Optional artwork must never block access to a saved workshop.
                Debug.LogWarning("Vorspann übersprungen. "+e.Message);
                return;
            }
            Cursor.visible=false;
            openingTime=Time.unscaledTimeAsDouble;
            pausedForOpening=!AudioListener.pause;
            if(pausedForOpening) AudioListener.pause=true;
        }

        void TickOpening()
        {
            if(samplingOpening) return;
            bool skip=false;
            if(!visualCheck && Application.isFocused)
            {
                skip=Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Escape) ||
                    Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                gamepad.Poll(true,skip);
                skip|=gamepad.Cancel || gamepad.Press(WorkshopPad.Key.A);
            }
            // The first player delta can include time spent initializing Unity.
            double now=Time.unscaledTimeAsDouble;
            opening.Advance((float)(now-openingTime),page==Page.Title,skip);
            openingTime=now;
        }

        void FinishOpening()
        {
            if(opening==null) return;
            if(visualCheck && !samplingOpening) openingRan=opening.Done && page==Page.Title;
            opening.Dispose();
            opening=null;
            // A press queued before the last repaint must not reach the menu on release.
            PadPointer.Cancel();
            padEventPending=false;
            padClick=-1;
            if(pausedForOpening) AudioListener.pause=false;
            pausedForOpening=false;
            Cursor.visible=!gamepad.Active;
        }
    }
}
