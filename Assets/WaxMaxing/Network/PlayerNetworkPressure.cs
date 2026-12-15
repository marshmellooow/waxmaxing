#if UNITY_EDITOR || (!WAX_M0 && !WAX_M1)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Network
{
    public sealed partial class PlayerNetworkCheck
    {
        readonly List<double> waxFrames=new List<double>();
        readonly Dictionary<string,int> pressureSlots=new Dictionary<string,int>();
        readonly Dictionary<string,int> heatByPlayer=new Dictionary<string,int>();
        readonly int[] padCuts=new int[4],padSamples=new int[4],padPatches=new int[4];
        bool pressure,publishingExpiry;
        int padMillis,gpuFrames;
        double nextHeat,gpuTotal,gpuMax;

        void ConfigurePressure()
        {
            pressure=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxCheckHeatPads")>=0;
            if(!pressure) return;
            if(!fullWorld || Play.Shift.Stage<5) throw new ArgumentException("Padlast benötigt die vollständige M5-/M6-Welt.");
            var path=Path.Combine(Arg("-waxCheckProfiles"),"0","Werkstatt.wax");
            economy=GameSave.Load(path).Game;
            if(economy.HostId!=net.LocalPlayerId || economy.PadLimit!=4 || economy.Get(net.LocalPlayerId).Inventory!=0 ||
                economy.Pads.Any(p=>p.Stored!=0)) throw new InvalidDataException("QA-Profil mit vier erworbenen, leeren Padplätzen und leerer Tasche erforderlich.");
            for(int slot=0;slot<4;slot++) MountPressurePad(slot,0);
            field.DeltaCommitted+=data=>{ if(publishingExpiry) net.PublishDelta(State(data,false)); };
        }
        int PressureSlot(string id)
        {
            if(pressureSlots.TryGetValue(id,out int slot)) return slot;
            slot=pressureSlots.Count; pressureSlots.Add(id,slot); return slot;
        }
        void MountPressurePad(int slot,int patch)
        {
            var pad=economy.Pads[slot];
            if(pad.Placed && !economy.PackPad(net.LocalPlayerId,slot)) throw new InvalidDataException("Pad konnte nicht umgesetzt werden.");
            int x=625+(patch%16)*500+(slot%2)*57, z=425+(patch/16%8)*500+(slot/2)*57;
            if(!economy.PlacePad(net.LocalPlayerId,slot,x,26,z,0)) throw new InvalidDataException("Padmontage gescheitert.");
            padPatches[slot]=patch;
        }
        void WarmSurface(string id)
        {
            int slot=PressureSlot(id);
            var pad=economy.Pads[slot];
            long start=WaxMeasurements.Start();
            var hit=field.Cut(pad.Xcm*.01f+.09f,.55f,pad.Zcm*.01f+.09f,0,-1,0,3,0);
            WaxMeasurements.Density(start);
            if(hit.Delta==null) { net.PublishDelta(State(Array.Empty<byte>(),false)); return; }
            if(measuring) { heatByPlayer.TryGetValue(id,out int n); heatByPlayer[id]=n+1; }
            surface.Feedback(hit,3); net.PublishDelta(State(hit.Delta,false,hit,3));
        }
        void AdvancePressureHeat(float dt)
        {
            publishingExpiry=true;
            try { field.AdvanceHeat(dt); } finally { publishingExpiry=false; }
        }
        void TickPressure(double now,int ms)
        {
            if(now>=nextHeat) { AdvancePressureHeat(.25f); nextHeat=now+.25; }
            padMillis+=Math.Min(ms,2000);
            while(padMillis>=250)
            {
                padMillis-=250;
                for(int slot=0;slot<4;slot++)
                {
                    var pad=economy.Pads[slot];
                    int patch=(int)(now/20);
                    if(padPatches[slot]!=patch && pad.Stored==0) MountPressurePad(slot,patch);
                    int budget=Math.Min(economy.PadRoom(slot),economy.PadRate/4);
                    if(budget<=0) continue;
                    var cut=Play.Shift.CutPad(field,pad,ref padSamples[slot],budget,economy.PadHardness,null);
                    if(cut.MilliWu<=0) continue;
                    economy.CreditPad(slot,cut.Material,cut.MilliWu);
                    if(measuring) padCuts[slot]++;
                    surface.Feedback(cut,1); net.PublishDelta(State(cut.Delta,false,cut,1));
                }
            }
        }
    }
}
#endif
