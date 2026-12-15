using UnityEngine;

namespace WaxMaxing.Play
{
    // IMGUI's OS hot control only belongs to the physical mouse. Track a separate
    // press for the pad so switching devices can never release a real mouse click.
    internal static class PadPointer
    {
        static readonly Event pointer=new Event();
        static bool live,inside;
        static int held,ordinal;
        static EventType kind;
        static Vector2 screen,local;
        public static Vector2 Position => live?local:Event.current.mousePosition;
        public static Event Current => live?pointer:Event.current;
        public static bool Pressing => live && held!=0;

        public static void Begin(Vector2 p,Vector2 movement,int button,EventType action)
        {
            live=inside=true; ordinal=0; kind=action;
            screen=local=p;
            pointer.type=action==EventType.Ignore?EventType.Repaint:action;
            pointer.button=Mathf.Max(0,button);
            pointer.mousePosition=p;
            pointer.delta=movement;
            pointer.clickCount=1;
        }
        public static void End()
        {
            if(kind==EventType.MouseUp) held=0;
            live=false;
        }
        public static void Cancel() { live=false; held=0; }
        public static void Group(Rect view,Vector2 scroll=default)
        {
            if(!live) return;
            inside=view.Contains(screen);
            local=screen-view.position+scroll;
        }
        public static void EndGroup() { inside=true; local=screen; }

        static bool Hit(Rect r)
        {
            if(!live) return false;
            int id=++ordinal;
            if(!inside || !GUI.enabled || kind==EventType.Ignore || pointer.button!=0 ||
               pointer.type==EventType.Used || !r.Contains(local)) return false;
            if(kind==EventType.MouseDown) { held=id; pointer.Use(); }
            if(kind!=EventType.MouseUp || held!=id) return false;
            held=0; pointer.Use(); return true;
        }

        public static bool Button(Rect r) => GUI.Button(r,GUIContent.none,GUIStyle.none) || Hit(r);
        public static bool Link(Rect r,string value,GUIStyle style) => GUI.Button(r,value,style) || Hit(r);

        public static float Slider(Rect r,float value,float min,float max,GUIStyle thumb)
        {
            float v=GUI.HorizontalSlider(r,value,min,max,GUIStyle.none,thumb);
            if(!live) return v;
            int id=++ordinal;
            if(!inside || !GUI.enabled || kind==EventType.Ignore || pointer.type==EventType.Used || pointer.button!=0)
                return v;
            var at=local;
            if(kind==EventType.MouseDown && r.Contains(at)) held=id;
            if(held!=id) return v;
            if(kind==EventType.MouseUp) held=0;
            pointer.Use();
            return Mathf.Lerp(min,max,Mathf.InverseLerp(r.x+11,r.xMax-11,at.x));
        }

        public static float Scroll(float value,float maximum)
        {
            if(!live || kind!=EventType.ScrollWheel) return value;
            return Mathf.Clamp(value+pointer.delta.y*20,0,maximum);
        }
    }
}
