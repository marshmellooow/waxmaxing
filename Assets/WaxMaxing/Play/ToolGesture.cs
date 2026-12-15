using UnityEngine;

namespace WaxMaxing.Play
{
    internal readonly struct ToolGesture
    {
        public readonly float Duration;
        public float ContactTime => Duration*.44f;
        readonly Vector3 contact, release, edge, finish;

        ToolGesture(float seconds,Vector3 contact,Vector3 release,Vector3 edge,Vector3 finish)
        {
            Duration=seconds;
            this.contact=contact; this.release=release; this.edge=edge; this.finish=finish;
        }

        static readonly ToolGesture[] Gestures={
            // Handle travel in metres, followed by the cutting angle and the release angle.
            new ToolGesture(.31f,new Vector3(-.134f,.139f,.069f),new Vector3(-.111f,.064f,.022f),new Vector3(-18,-11,15),new Vector3(-6,-17,8)),
            new ToolGesture(.42f,new Vector3(-.145f,.072f,.141f),new Vector3(.016f,.026f,-.073f),new Vector3(-23,-11,-9),new Vector3(-14,6,13)),
            new ToolGesture(.52f,new Vector3(-.102f,.046f,.127f),new Vector3(-.068f,.086f,-.055f),new Vector3(-17,-6,-7),new Vector3(-26,-14,-23)),
            new ToolGesture(.36f,new Vector3(-.145f,.059f,.080f),new Vector3(-.117f,.049f,.060f),new Vector3(-9,-6,34),new Vector3(-4,3,20)),
            new ToolGesture(.46f,new Vector3(-.088f,.070f,.101f),new Vector3(-.121f,.031f,.060f),new Vector3(-18,-15,-4),new Vector3(4,-18,-8)),
            new ToolGesture(.60f,new Vector3(-.016f,.036f,.041f),new Vector3(.011f,.026f,-.019f),new Vector3(-9,-14,5),new Vector3(-8,11,-5))
        };

        public static ToolGesture For(int tool) => Gestures[Mathf.Clamp(tool,0,Gestures.Length-1)];

        public const float FanContact=.155f, FanDuration=.52f;

        // A shared draw across the body. Keep contact timing identical in first and third person.
        public static void Rake(float time,out Vector3 offset,out Vector3 angle)
        {
            float wind=Mathf.SmoothStep(0,1,time/.095f);
            float drive=Mathf.SmoothStep(0,1,(time-.095f)/.15f);
            float cut=Mathf.Sin(drive*Mathf.PI);
            float release=1-Mathf.SmoothStep(0,1,(time-.26f)/.26f);
            offset=new Vector3(.087f*wind-.325f*drive,.051f*wind+.048f*cut,-.068f*wind+.193f*cut+.058f*drive)*release;
            angle=new Vector3(8*wind-34*cut,22*wind-54*drive,-29*wind+55*drive)*release;
        }

        public void Sample(float elapsed,out Vector3 offset,out Vector3 angle)
        {
            float t=elapsed/Duration;
            // A short counter-movement sets the tool, contact carries the load, then the wrist
            // releases and returns home. Neighbouring intervals share their endpoint and tangent.
            float wind=Mathf.SmoothStep(0,1,t/.16f);
            float bite=Mathf.SmoothStep(0,1,(t-.16f)/.28f);
            float peel=Mathf.SmoothStep(0,1,(t-.44f)/.30f);
            float rest=Mathf.SmoothStep(1,0,(t-.74f)/.26f);
            float first=Mathf.Lerp(-.27f*wind,1,bite)*(1-peel)*rest;
            float last=peel*rest;
            offset=contact*first+release*last;
            angle=edge*first+finish*last;
        }
    }
}
