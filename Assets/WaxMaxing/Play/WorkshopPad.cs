using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WaxMaxing.Play
{
    // One pad drives the local seat. Optional Windows input, never a global cursor
    // or a simulated OS key. At rest an absent device is checked once per second.
    internal sealed class WorkshopPad
    {
        [Flags] internal enum Key : uint
        {
            Up=1,Down=2,Left=4,Right=8,Menu=16,Select=32,LS=64,RS=128,
            LB=256,RB=512,A=4096,B=8192,X=16384,Y=32768,LT=65536,RT=131072
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct State
        {
            public uint Sequence;
            public ushort Buttons;
            public byte L,R;
            public short LX,LY,RX,RY;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rumble { public ushort Low,High; }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [DllImport("XInput1_4.dll",EntryPoint="XInputGetState")]
        static extern uint Read(uint index,out State state);
        [DllImport("XInput1_4.dll",EntryPoint="XInputSetState")]
        static extern uint Vibrate(uint index,ref Rumble state);
#endif

        Key held,down,up;
        int port=-1;
        float retryAt,low,high,timer;
        bool unavailable,vibrating;
        public bool Connected { get; private set; }
        public bool Active { get; private set; }
        public bool InMenu { get; private set; }
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Held(Key k) => (held&k)!=0;
        public bool Press(Key k) => (down&k)!=0;
        public bool Release(Key k) => (up&k)!=0;
        public bool Cancel => Press(Key.Menu) || InMenu && Press(Key.B);
        internal bool HasInput=>Connected && (held!=0 || down!=0 || Move.sqrMagnitude>.00001f || Look.sqrMagnitude>.00001f);
        public bool Using(Key key) => !InMenu && Held(key);
        public int Wheel => InMenu?0:Press(Key.RB)?1:Press(Key.LB)?-1:0;

        static Vector2 Stick(short x,short y,float zone)
        {
            var v=new Vector2(x/32767f,y/32767f);
            float mag=v.magnitude;
            return mag<=zone?Vector2.zero:v*(Mathf.Clamp01((mag-zone)/(1-zone))/mag);
        }

        public void Sample(State next,bool menu,bool mouse)
        {
            Connected=true;
            InMenu=menu;
            Key now=(Key)next.Buttons;
            if(next.L>=(Held(Key.LT)?44:92)) now|=Key.LT;
            if(next.R>=(Held(Key.RT)?44:92)) now|=Key.RT;
            down=now&~held; up=held&~now; held=now;
            Move=Stick(next.LX,next.LY,.214f);
            Look=Stick(next.RX,next.RY,.188f);
            if(down!=0 || Move.sqrMagnitude>.001f || Look.sqrMagnitude>.001f) Active=true;
            else if(mouse) Active=false;
        }

        public void Clear()
        {
            StopFeedback();
            Connected=Active=InMenu=false; port=-1;
            down=held=up=0; Look=Move=Vector2.zero;
        }

        public void Poll(bool menu,bool mouse)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(unavailable || !Application.isFocused) { if(Connected) Clear(); return; }
            float now=Time.unscaledTime;
            if(port<0 && now<retryAt) return;
            try
            {
                if(port<0)
                {
                    retryAt=now+1;
                    for(int i=0;i<4;i++)
                        if(Read((uint)i,out var state)==0) { port=i; Sample(state,menu,mouse); break; }
                    return;
                }
                if(Read((uint)port,out var data)!=0) { Clear(); retryAt=now+1; return; }
                Sample(data,menu,mouse);
                if(menu || now>=timer) StopFeedback();
                if(mouse && !Active) StopFeedback();
            }
            catch(Exception e) when(e is DllNotFoundException || e is EntryPointNotFoundException)
            { unavailable=true; port=-1; Clear(); }
#endif
        }

        void Motors(float body,float edge)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(port<0 || unavailable) return;
            var pair=new Rumble{Low=(ushort)(Mathf.Clamp01(body)*65535),High=(ushort)(Mathf.Clamp01(edge)*65535)};
            try { Vibrate((uint)port,ref pair); }
            catch(Exception e) when(e is DllNotFoundException || e is EntryPointNotFoundException)
            { unavailable=true; }
#endif
        }

        public void StopFeedback()
        {
            if(vibrating) Motors(0,0);
            low=high=timer=0; vibrating=false;
        }
        public void Impact(float body,float edge,float length)
        {
            if(!Active || port<0 || InMenu || !Application.isFocused || ShiftPrefs.GetInt("pad.motor",0)!=1) return;
            low=Mathf.Max(low,body); high=Mathf.Max(high,edge);
            timer=Mathf.Max(timer,Time.unscaledTime+length);
            vibrating=true; Motors(low,high);
        }

        public void Apply(ref WorkerRig.Motion control,float dt)
        {
            if(InMenu || !Connected || !Active) return;
            control.Move=Vector2.ClampMagnitude(control.Move+Move,1);
            control.Brake|=Move.y<-.55f;
            control.Jump|=Press(Key.A); control.Burn|=Held(Key.A);
            float speed=Mathf.Clamp(ShiftPrefs.GetFloat("pad.speed",1),.35f,2.4f);
            float accel=Mathf.Lerp(.29f,1,Look.magnitude);
            float vertical=ShiftPrefs.GetInt("pad.invert",0)==1?-.82f:.82f;
            control.Look+=new Vector2(Look.x,Look.y*vertical)*(speed*accel*192*Mathf.Min(dt,.07f));
        }

        public bool Action(string action)
        {
            if(InMenu || !Active) return false;
            bool extra=Held(Key.Select);
            switch(action)
            {
                case "Work":return Press(Key.RT);
                case "Fan":return Press(Key.LT);
                case "Orders":return !extra && Press(Key.Y);
                case "Garage":return extra && Press(Key.Y);
                case "Forge":return !extra && Press(Key.Right);
                case "Chart":return !extra && Press(Key.Up);
                case "Skills":return !extra && Press(Key.Left);
                case "Dispatch":return !extra && Press(Key.Down);
                case "Use":return Press(Key.X);
                case "Pocket":return !extra && Press(Key.B);
                case "PocketInfo":return extra && Press(Key.B);
                case "View":return Press(Key.LS);
                case "Ping":return Press(Key.RS);
                case "Boost":return extra && Press(Key.Left);
                case "Ready":return extra && Press(Key.Up);
                case "NextPad":return extra && Press(Key.Right);
                case "PlacePad":return extra && Press(Key.Down);
                default:return false;
            }
        }

        public static string Hint(string action)
        {
            switch(action)
            {
                case "Jump":return "A";
                case "ToolWheel":return "LB";
                case "Work":return "RT";
                case "Fan":return "LT";
                case "Orders":return "Y";
                case "Garage":return "View + Y";
                case "Chart":return "↑";
                case "Forge":return "→";
                case "Dispatch":return "↓";
                case "Skills":return "←";
                case "View":return "LS";
                case "Use":return "X";
                case "Pocket":return "B";
                case "PocketInfo":return "View + B";
                case "Ping":return "RS";
                case "Boost":return "View + ←";
                case "Ready":return "View + ↑";
                case "PlacePad":return "View + ↓";
                case "NextPad":return "View + →";
                default:return "LS";
            }
        }
    }
}
