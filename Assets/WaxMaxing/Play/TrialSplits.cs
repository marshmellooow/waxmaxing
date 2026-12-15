using System;
using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // In a loan trial points can only change on a ring hit. This recovers
    // splits from both current and older saved runs, without resaving them.
    internal sealed class TrialSplits
    {
        internal readonly struct Hit
        {
            public readonly float Time;
            public readonly int Gain,Series;
            internal Hit(float time,int gain,int series) { Time=time; Gain=gain; Series=series; }
        }
        readonly List<Hit> hits=new List<Hit>(64);
        internal int Count => hits.Count;
        internal Hit this[int i]=>hits[i];
        internal TrialSplits(TrialEcho line)
        {
            int score=0,streak=0;
            float last=-100;
            for(int i=0;i<=TrialEcho.LastFrame;i++)
            {
                int next=line.Frame(i).Score;
                if(next==score) continue;
                float at=TrialEcho.FrameTime(i);
                // The score also disambiguates a combo reset at the 10 Hz boundary.
                int gain=next-score;
                if(gain<2*ExpressShift.ChargePerRing || at-last>ExpressShift.ChainWindow+.099)
                    streak=0;
                hits.Add(new Hit(at,gain,++streak));
                last=at;
                score=next;
            }
        }

        internal int Passed(float seconds)
        {
            int lo=0,hi=hits.Count;
            while(lo<hi)
            {
                int mid=(lo+hi)>>1;
                if(hits[mid].Time<=seconds) lo=mid+1;
                else hi=mid;
            }
            return lo;
        }

        internal float Skip(float time,bool forward)
        {
            // Leave enough lead-in to see the approach and the start of the stroke.
            const float lead=.47f;
            int k=forward?Passed(time+lead+.035f):Passed(time+lead-.035f)-1;
            return k<0?0:k>=Count?ExpressShift.Seconds:Mathf.Max(0,hits[k].Time-lead);
        }

        internal static string Gap(float own,float rival)
        {
            int tenths=Mathf.RoundToInt((own-rival)*10);
            if(tenths==0) return "zeitgleich";
            return (Math.Abs(tenths)/10f).ToString("F1",System.Globalization.CultureInfo.GetCultureInfo("de-DE"))+
                (tenths>0?" s zurück":" s vorn");
        }
    }
}
