using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        int NearestWick()
        {
            if(wickBeds==null) return -1;
            int local=WickGuideIndex();
            if(local>=0) return local;
            int choice=-1;
            float best=float.MaxValue;
            for(int i=0;i<wickBeds.Length;i++)
            {
                var state=economy.Wick(i);
                if(state.Phase==WickPhase.Spent) continue;
                float distance=(rig.transform.position-WickTarget(i,state)).sqrMagnitude;
                if(distance>=best) continue;
                best=distance;choice=i;
            }
            return choice;
        }

        Vector3 WickTarget(int index,WickVein state)
        {
            var path=wickBeds[index];
            path.Settle();
            return state.Phase<WickPhase.Fork?path.Root:
                state.Phase==WickPhase.Fork?path.Knot:path.End(state.Long);
        }

        void TrackWickRoute()
        {
            if(wickRoute<0) return;
            if(wickBeds==null) { ClearDestination(); return; }
            var state=economy.Wick(wickRoute);
            if(state.Phase==WickPhase.Spent) { ClearDestination(); return; }
            waypoint=WickTarget(wickRoute,state);
            destinationLabel=state.Phase<WickPhase.Fork?"Dochtader":
                state.Phase==WickPhase.Fork?"Dochtgabel":"Honigwachsband";
        }

        string WorkshopSubtitle(int k)
        {
            if(chapter==WheelChapter)
            {
                if(k<22) return ActionHint("ToolWheel")+"   Gedrückt halten";
                if(k<45) return gamepad.Active?"Rechter Stick nach rechts oben":"Maus nach rechts oben bewegen";
                if(k<66) return ActionHint("ToolWheel")+"   Loslassen";
                return gamepad.Active?"LB   Kurz antippen":"Zum Zurückwechseln "+ActionHint("ToolWheel")+" kurz antippen";
            }
            string key=ActionHint("Use");
            if(k<12) return ActionHint("Work")+"   Wachs am Docht abschaben";
            if(k<26) return key+"   Docht anzünden";
            if(k<43) return "Auf einen der beiden Ringe zielen";
            if(k<58) return key+"   18 WU wählen";
            return k<78?"Der Glut folgen":key+"   Honigwachs nehmen";
        }

        void WorkshopSteps(int current)
        {
            bool wheel=chapter==WheelChapter;
            if(IconKey(FilmStep(0),wheel?Sign.Hold:Sign.Fire,wheel?"Öffnen":"Anzünden",current==0,true)) GoToStep(0);
            if(IconKey(FilmStep(1),Sign.Locate,wheel?"Wählen":"Ring wählen",current==1,true)) GoToStep(1);
            if(IconKey(FilmStep(2),wheel?Sign.Back:Sign.Drop,wheel?"Zurückwechseln":"Einsammeln",current==2,true)) GoToStep(2);
        }
    }
}
