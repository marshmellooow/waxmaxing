using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Revierzeichen.cs builds this 8 x 8 sheet. Keep the same reading order.
        enum Sign
        {
            Map, Cube, Locate, Fit, Plus, Minus, North, Pointer,
            Fire, Bloom, Chest, Pastille, Pad, Motor, Flag, Person,
            Coins, Bag, Tools, Skills, Book, Film, List, Star,
            Play, Pause, Replay, Close, Back, Check, Arrow, Erase,
            Drag, Wheel, Orbit, Route, Compass, Clock, Eye, Layers,
            Bolt, Bell, Glide, Split, Speed, Hold, Rocket, Lift,
            Send, CompassRose, Help, Settings, Touch, Jobs, Auto, Warning,
            Save, Zoom, Grid, Home, Crew, Link, Sun, Drop
        }
        Texture2D signs;
        readonly GUIContent glyphCaption=new GUIContent();
        GUIStyle signLabel,signNumber,signDark,signHint,signFoot,signValue,signRight,signMint,signEm,signCentre,signHot;
        static readonly Color32 PressInk=new Color32(32,27,34,255),PlateBlue=new Color32(27,52,61,255),
            JadeInk=new Color32(16,54,55,255),SeaGlass=new Color32(105,241,207,255),
            Brass=new Color32(250,186,78,255),Silk=new Color32(255,245,218,255),DullInk=new Color32(201,184,167,255);

        void SignStyles()
        {
            if(signLabel!=null) return;
            signs=Resources.Load<Texture2D>("WaxInterface/Revierzeichen");
            signLabel=Label(text.font,17,Silk,true);
            signValue=Label(text.font,16,Silk,true);
            guideSmall=Label(text.font,14,Silk,true);
            signRight=Label(text.font,16,Silk,true,TextAnchor.MiddleRight);
            signNumber=Label(text.font,15,PressInk,true,TextAnchor.MiddleCenter);
            signCentre=Label(text.font,15,Silk,true,TextAnchor.MiddleCenter);
            signDark=Label(text.font,17,Dark,true);
            signHint=Label(text.font,14,DullInk);
            signFoot=Label(text.font,14,Gold,true);
            signMint=Label(text.font,15,SeaGlass,true);
            signEm=Label(text.font,22,Silk,true);
            signHot=Label(text.font,15,Gold,true,TextAnchor.MiddleRight);
        }
        void Glyph(Rect r,Sign sign,Color tint)
        {
            if(Event.current.type!=EventType.Repaint) return;
            SignStyles();
            if(!signs) return;
            int k=(int)sign;
            var old=GUI.color;
            GUI.color=old*tint;
            GUI.DrawTextureWithTexCoords(r,signs,new Rect((k%8)*.125f,(7-k/8)*.125f,.125f,.125f));
            GUI.color=old;
        }
        void Glyph(float x,float y,float side,Sign sign,Color tint)
        { Glyph(new Rect(x,y,side,side),sign,tint); }

        // Both pointer paths go through the same hit target and release semantics.
        bool IconKey(Rect r,Sign sign,string label=null,bool active=false,bool subtle=false,bool alignLeft=false)
        {
            bool pressed=PadPointer.Button(r);
            KeySoundAt(r,pressed);
            if(Event.current.type!=EventType.Repaint) return pressed;
            SignStyles();
            bool hover=GUI.enabled && r.Contains(PadPointer.Position);
            bool down=hover && (PadPointer.Pressing || GUIUtility.hotControl!=0 && Input.GetMouseButton(0));
            Color key=active?(hover?new Color32(255,211,117,255):Brass):
                hover?new Color32(116,73,55,255):subtle?new Color32(55,37,42,134):new Color32(71,45,43,255);
            Color edge=active?new Color32(255,222,141,255):hover?Brass:subtle?new Color32(0,0,0,0):new Color32(137,90,67,255);
            var old=GUI.color;
            if(!GUI.enabled) GUI.color=old*new Color(1,1,1,.48f);
            if(!subtle || hover || active) CastFace(r,edge,10);
            if(down && !StillWax) r.y+=1;
            CastFace(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),key,9);
            float s=Mathf.Min(label==null?22:23,r.height-12);
            float x=r.center.x-s*.5f;
            if(label!=null)
            {
                var style=active?signDark:signLabel;
                glyphCaption.text=label;
                float size=style.CalcSize(glyphCaption).x;
                x=alignLeft?r.x+14:Mathf.Max(r.x+7,r.center.x-(s+9+size)*.5f);
                Write(x+s+9,r.y,r.xMax-x-s-14,r.height,label,style);
            }
            Glyph(x,r.center.y-s*.5f,s,sign,active?PressInk:hover?Silk:Gold);
            GUI.color=old;
            return pressed;
        }

        void KeySoundAt(Rect r,bool click)
        {
            if(!sound || opening!=null || visualCheck || !GUI.enabled) return;
            if(click) sound.KeySound(true);
            else if(Event.current.type==EventType.Repaint && r.Contains(PadPointer.Position))
            {
                if(Time.frameCount-lastHoveredFrame>1 || lastHovered!=r) sound.KeySound(false);
                lastHoveredFrame=Time.frameCount; lastHovered=r;
            }
        }
    }
}
