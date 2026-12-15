using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        WaxMill mill;
        int localBand,rollingTool;
        float rollClock,bandAt,releasedAt;
        bool RollReady => localBand==RollingPass.Threshold && selected==rollingTool;

        void ResetRolling()
        {
            mill=null; localBand=0; rollingTool=-1; rollClock=0; bandAt=releasedAt=-10;
        }

        void UpdateRolling()
        {
            float dt=networked || page==Page.Game?Time.unscaledDeltaTime:0;
            rollClock+=dt;
            if(localBand!=0 && rollClock-bandAt>(localBand==RollingPass.Threshold?RollingPass.FullTime:RollingPass.Window))
                localBand=0;
            if(mill) mill.Animate(rollClock,dt);
        }

        void ShowRoll(string maker,Vector3 at,int material,int tool,int band,bool sweep)
        {
            if(!GoldEnabled || trial || string.IsNullOrEmpty(maker) || Application.isBatchMode) return;
            if(maker==net.LocalPlayerId && (tool!=3 || sweep))
            {
                if(band==RollingPass.Released)
                {
                    handRolls++;
                    sound.Cue("peel");
                    Record("Rollschnitt");
                    releasedAt=rollClock;
                    gamepad.Impact(.66f,.49f,.193f);
                }
                else if(band==RollingPass.Threshold && localBand!=band)
                {
                    sound.Cue("spool");
                    Teach(Lesson.Roll);
                }
                else if(band==4 && localBand<band) sound.Cue("curl");
                localBand=sweep?0:band;
                rollingTool=tool;
                bandAt=rollClock;
            }
            if(!garden || StillWax || (rig.transform.position-at).sqrMagnitude>196 || band<2 && !mill) return;
            if(!mill) mill=garden.gameObject.AddComponent<WaxMill>();
            mill.Touch(maker,ContactSource(maker)??at+Vector3.back,at,material,tool,band,rollClock);
        }
    }
}
