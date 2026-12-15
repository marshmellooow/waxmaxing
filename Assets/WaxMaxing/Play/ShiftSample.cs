using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        ForgeSample forgeSample;
        bool tryingBlade,probeDown,probeOver;
        Vector3 probeAt;
        float lastProbeSound=-10;
        void TryBlade()
        {
            if(tryingBlade || forgeWaiting || forgeShape.IsEmpty || !(ForgeEditing || forgeAcknowledged)) return;
            FinishStroke();
            if(!forgeSample) forgeSample=ForgeSample.Create(site);
            ForgeBed.Probe(true);
            forgeSample.Place(ForgeBed.transform,forgeShape);
            tryingBlade=true;
            probeDown=probeOver=false;
        }
        void EndSample()
        {
            if(!tryingBlade) return;
            tryingBlade=probeDown=probeOver=false;
            if(forgeSample) forgeSample.gameObject.SetActive(false);
            if(ForgeBed) ForgeBed.Probe(false);
        }
        void AdvanceSample()
        {
            if(!visualCheck && !Application.isFocused) {probeDown=probeOver=false;}
            if(!visualCheck && probeDown && !(menuCursor?gamepad.Held(WorkshopPad.Key.A):Input.GetMouseButton(0))) probeDown=false;
            if(!probeOver) {forgeSample.Lift();return;}
            int load=economy.Get(net.LocalPlayerId).EdgeBudget(0,forgeSample.Hits+1);
            if(!forgeSample.Drag(probeAt,probeDown,PourStep,load,StillWax)) return;
            ForgeBed.Chip(probeAt);
            if(Time.unscaledTime-lastProbeSound>=.117f)
            {
                lastProbeSound=Time.unscaledTime;
                sound.Cue("lathe");
            }
        }
        void ProbeInput(Rect panel,Event e)
        {
            if(e.type==EventType.MouseUp || e.type==EventType.MouseLeaveWindow) probeDown=false;
            if(e.type==EventType.Used || e.type==EventType.Layout || e.type==EventType.Ignore) return;
            probeOver=BedPosition(panel,e.mousePosition,ForgeFrame.Face,out probeAt);
            if(probeOver && e.type==EventType.MouseDown && e.button==0) {probeDown=true;e.Use();}
        }
        void DrawSample(Rect panel)
        {
            ProbeInput(panel,PadPointer.Current);
            float x=panel.x+18,y=panel.y,w=panel.width-36;
            WaxInterface.Panel(panel,true);
            WaxLettering.Draw(forgeAtKiln?WaxLabel.Klingenguss:WaxLabel.Kuehlrahmen,new Rect(x,y+15,w,57));
            WaxInterface.Rule(new Rect(x+1,y+80,w-2,2));
            Write(x+3,y+98,w-6,24,"PROBESCHNITT",caption);
            Write(x+3,y+131,w-6,67,(gamepad.Active?"Halte A":"Halte die linke Maustaste")+" und ziehe deine Klinge über das Probewachs.",forgeCopy);
            Write(x+3,y+206,w-6,22,"ABGETRAGEN",caption);
            Write(x,y+206,w-3,22,Wu(forgeSample.Removed)+" WU",rightValue);
            Write(x+3,y+231,w-6,23,"Revier und Tasche bleiben unverändert.",small);
            if(Button(x,y+277,w,48,"Frisches Wachs")) {forgeSample.Fresh();return;}
            if(Button(x,y+338,w,53,forgeAcknowledged?"Zurück zur Klinge":"Zurück zum Entwurf",true)) EndSample();
        }
    }
}
