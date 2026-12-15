using System;
using System.Diagnostics;

namespace WaxMaxing.World
{
    // Only the opt-in standalone benchmark enables these main-thread counters.
    public static class WaxMeasurements
    {
        public static bool Enabled;
        public struct Frame
        {
            public double DensityMs, MeshMs, ColliderMs;
            public int MeshPeak, ColliderPeak;
        }
        static Frame frame;
        public static long Start() { return Enabled ? Stopwatch.GetTimestamp() : 0; }
        static double Ms(long start) { return (Stopwatch.GetTimestamp()-start)*(1000.0/Stopwatch.Frequency); }
        public static void Density(long start) { if(start!=0) frame.DensityMs+=Ms(start); }
        public static void Mesh(long start) { if(start!=0) frame.MeshMs+=Ms(start); }
        public static void Collider(long start) { if(start!=0) frame.ColliderMs+=Ms(start); }
        public static void Queue(int meshes,int colliders)
        {
            if(!Enabled) return;
            frame.MeshPeak=Math.Max(frame.MeshPeak,meshes);
            frame.ColliderPeak=Math.Max(frame.ColliderPeak,colliders);
        }
        public static Frame ConsumeFrame() { var value=frame; frame=default(Frame); return value; }
    }
}
