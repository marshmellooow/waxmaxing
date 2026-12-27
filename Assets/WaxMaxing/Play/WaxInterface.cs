using UnityEngine;

namespace WaxMaxing.Play
{
    // Artwork for the IMGUI casting dies is authored in Tools/Art/WaxInterfaceArt.py.
    internal static class WaxInterface
    {
        static GUIStyle enamel, pour, honeyKey, kilnKey, inkWell;
        static Texture2D liquid, meniscus, dies, stampTools;
        static int hoverControl, hoverFrame;
        static readonly GUIContent keyLabel=new GUIContent();
        static float hoverAt;
        // Local gallery input for a fixed pointer across all IMGUI passes of a captured frame.
        internal static (string label,float entered,bool down)? sampledKey;
        static readonly Color Engraving = new Color32(140, 92, 62, 255);
        static readonly Color BrightCut = new Color32(221, 155, 84, 255);
        static readonly Color PressedTint = new Color(.90f,.82f,.76f,1);
        static readonly Color LitTint = new Color(1.12f,1.10f,1.07f,1);
        static readonly Rect LeftCap = new Rect(0, 0, .5f, 1);
        static readonly Rect RightCap = new Rect(.5f, 0, .5f, 1);

        // The pivot is in canvas coordinates. Apply its rotation before the screen scale.
        public static void RotateAbout(Vector2 pivot,float degrees)
        {
            var rotation=Quaternion.AngleAxis(degrees,Vector3.forward);
            GUI.matrix=GUI.matrix * Matrix4x4.TRS(pivot,rotation,Vector3.one) * Matrix4x4.Translate(-pivot);
        }

        static Texture2D Art(string name)
        {
            return Resources.Load<Texture2D>("WaxInterface/" + name);
        }

        static GUIStyle Slice(string name, int left, int right, int top, int bottom)
        {
            var style = new GUIStyle { border = new RectOffset(left, right, top, bottom) };
            style.normal.background = Art(name);
            return style;
        }

        static void Load()
        {
            if (enamel != null) return;
            enamel = Slice("EnamelPlate", 20, 20, 15, 20);
            pour = Slice("PourPlate", 46, 49, 25, 20);
            honeyKey = Slice("HoneyKey", 20, 20, 12, 13);
            kilnKey = Slice("KilnKey", 20, 20, 12, 13);
            inkWell = Slice("InkWell", 9, 9, 7, 7);
            liquid = Art("Liquid");
            meniscus = Art("Meniscus");
            dies = Art("Dies");
            stampTools = Art("StampTools");
        }

        public static void Panel(Rect r, bool poured = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            Load();
            (poured ? pour : enamel).Draw(r, false, false, false, false);
        }

        public static void Well(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            Load();
            inkWell.Draw(r, false, false, false, false);
        }

        public static void Rule(Rect r)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0) return;
            var color = GUI.color;
            r.height = Mathf.Max(1, r.height);
            GUI.color = color * Engraving;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color * BrightCut;
            r.width = Mathf.Min(14, r.width);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color;
        }

        public static bool Button(Rect r, string label, bool primary, GUIStyle style, bool still, string icon=null)
        {
            // Let IMGUI own hit testing and scroll-view clipping. Only the face of the key moves.
            int control=GUIUtility.GetControlID(label.GetHashCode(),FocusType.Passive,r);
            bool clicked = PadPointer.Button(r);
            ButtonFace(r,label,primary,style,still,control,icon);
            return clicked;
        }

        public static void ButtonFace(Rect r,string label,bool primary,GUIStyle style,bool still,int control,string icon=null,bool inside=true)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Load();
                bool hovered = inside && GUI.enabled && r.Contains(PadPointer.Position);
                bool pressed = hovered && (PadPointer.Pressing || GUIUtility.hotControl != 0 && Input.GetMouseButton(0));
                float elapsed=0;
                if(sampledKey.HasValue && sampledKey.Value.label==label)
                {
                    var sample=sampledKey.Value;
                    hovered=sample.entered>=0;
                    pressed=hovered && sample.down;
                    elapsed=sample.entered;
                }
                else if(hovered)
                {
                    if(hoverControl!=control || Time.frameCount-hoverFrame>1) hoverAt=Time.unscaledTime;
                    hoverControl=control; hoverFrame=Time.frameCount;
                    elapsed=Time.unscaledTime-hoverAt;
                }
                float warm=still?1:Mathf.SmoothStep(0,1,elapsed/.17f);
                var face = r;
                var color = GUI.color;
                if (pressed)
                {
                    if(!still) { face.y += 2; face.height -= 2; }
                    GUI.color = color * PressedTint;
                }
                else if (hovered)
                {
                    if(!still) face.y -= warm*1.5f;
                    GUI.color = color * Color.Lerp(Color.white,LitTint,warm);
                }
                (primary ? honeyKey : kilnKey).Draw(face, false, false, false, false);
                GUI.color = color;
                keyLabel.text=label;
                float measured=style.CalcSize(keyLabel).x;
                float diameter=Mathf.Min(34,face.height-14);
                bool showIcon=icon!=null && face.width>diameter+33+measured*13/Mathf.Max(13,style.fontSize);
                if(showIcon)
                {
                    Seal(new Rect(face.x+12,face.center.y-diameter*.5f,diameter,diameter),icon);
                }
                if(hovered)
                {
                    // A bead spreads into a line at the lower lip of the warmed key.
                    float width=Mathf.Lerp(3,Mathf.Min(face.width*.45f,92),warm);
                    var edge=new Rect(face.center.x-width*.5f,face.yMax-8,width,2);
                    GUI.DrawTexture(edge,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                        primary?new Color32(255,241,179,225):new Color32(255,193,106,225),0,1);
                }
                face.y -= 1;
                if(showIcon && face.width-measured<(diameter+19)*2)
                    face.xMin+=diameter+10;
                // Reserve the rim on both sides even with a long key binding,
                // a full pad at the far corner of the map or a six-digit score.
                float available=face.width-19;
                int normal=style.fontSize;
                if(measured<=available || normal<=12) GUI.Label(face,keyLabel,style);
                else
                {
                    try
                    {
                        style.fontSize=Mathf.Clamp(Mathf.FloorToInt(normal*available/measured),12,normal);
                        while(style.fontSize>12 && style.CalcSize(keyLabel).x>available) style.fontSize--;
                        GUI.Label(face,keyLabel,style);
                    }
                    finally { style.fontSize=normal; }
                }
            }
        }

        public static void Meter(Rect r, float fraction, float time, bool still)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            Load();
            // Short HUD channels can be slimmer than the borders of a nine-sliced frame.
            // Size the round bezel and the inner bead to the actual channel at every scale.
            float inset=Mathf.Min(2.4f,Mathf.Min(r.height*.16f,r.width*.16f));
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(181,129,76,255),0,r.height/2);
            var well=new Rect(r.x+inset*.55f,r.y+inset*.55f,r.width-inset*1.1f,r.height-inset*1.1f);
            GUI.DrawTexture(well,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(52,32,34,255),0,well.height/2);
            if(fraction<=0) return;
            float room=r.width-inset*2, innerHeight=r.height-inset*2;
            float fillWidth=Mathf.Min(room,Mathf.Max(Mathf.Min(2.5f,innerHeight),room*Mathf.Clamp01(fraction)));
            // At the first shaving a round bead grows in both dimensions before it stretches.
            innerHeight=Mathf.Min(innerHeight,fillWidth);
            float cap=innerHeight*.5f;
            float x=r.x+inset, y=r.center.y-innerHeight*.5f, body=fillWidth-2*cap;
            var wax=new Rect(x,y,fillWidth,innerHeight);
            GUI.DrawTexture(wax,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color32(246,172,66,255),0,cap);
            if (body > 0)
            {
                float wavelength = innerHeight * 5.33f;
                float drift = still ? 0 : -Mathf.Repeat(time * .066f, 1);
                var uv = new Rect(drift, 0, body / wavelength, 1);
                GUI.DrawTextureWithTexCoords(new Rect(x + cap, y, body, innerHeight), liquid, uv);
            }
            GUI.DrawTextureWithTexCoords(new Rect(x, y, cap, innerHeight), meniscus, LeftCap);
            GUI.DrawTextureWithTexCoords(new Rect(x + fillWidth - cap, y, cap, innerHeight), meniscus, RightCap);
        }

        public static void Seal(Rect r, string icon)
        {
            if (Event.current.type != EventType.Repaint) return;
            Load();
            int index;
            switch (icon)
            {
                case "fire": index = 1; break;
                case "coin": index = 2; break;
                case "tool": index = 3; break;
                case "crew": index = 4; break;
                case "gear": index = 5; break;
                case "pad": index = 6; break;
                case "flag": index = 7; break;
                case "pack": index = 8; break;
                case "jet": index = 9; break;
                case "back": index = 10; break;
                case "mark": index = 11; break;
                case "play": index = 12; break;
                case "boot": index = 13; break;
                default: index = 0; break;
            }
            float side = Mathf.Min(r.width, r.height);
            var stamp = new Rect(r.center.x - side / 2, r.center.y - side / 2, side, side);
            var uv = new Rect(index % 4 * .25f, (3 - index / 4) * .25f, .25f, .25f);
            GUI.DrawTextureWithTexCoords(stamp, dies, uv);
        }

        static void ToolInk(Vector2 center,float width,float height,int cell)
        {
            if(width<.1f || height<.1f) return;
            var rect=new Rect(center.x-width*.5f,center.y-height*.5f,width,height);
            GUI.DrawTextureWithTexCoords(rect,stampTools,new Rect(cell/3f+.001f,0,1f/3f-.002f,1));
        }

        public static void PourDrop(Vector2 landing,float size,float phase)
        {
            if(Event.current.type!=EventType.Repaint || phase<0 || phase>=1) return;
            Load();
            float swell=Mathf.SmoothStep(0,1,phase/.35f);
            float fall=Mathf.Clamp01((phase-.35f)/.65f);
            float width=size*Mathf.Lerp(.64f,.8f,swell)*Mathf.Lerp(1,.77f,fall)*swell;
            var point=landing+Vector2.up*(-size*1.55f*(1-fall*fall));
            ToolInk(point,width,size*swell*(1+fall*.45f),1);
        }

        // The socket is the resting seal. The handle moves above it and lifts to reveal the impression.
        public static void Impression(Rect socket,string mark,float phase)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(phase>=1) { Seal(socket,mark); return; }
            Load();
            float side=Mathf.Min(socket.width,socket.height);
            Vector2 center=socket.center;
            PourDrop(center,side*.57f,phase/.26f);
            float poured=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.38f,phase));
            float imprint=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,.71f,phase));
            if(imprint<1) ToolInk(center,side*poured,side*Mathf.Lerp(.65f,.96f,imprint)*poured,2);
            if(imprint>0)
            {
                var previous=GUI.color;
                GUI.color=new Color(previous.r,previous.g,previous.b,previous.a*imprint);
                Seal(socket,mark);
                GUI.color=previous;
            }
            if(phase>.48f && phase<.84f)
            {
                float flight=Mathf.InverseLerp(.48f,.84f,phase);
                for(int i=0;i<3;i++)
                {
                    float spread=(i==1?.34f:i==0?-1:1)*side*(.28f+flight*.44f);
                    float rise=(i==1?.61f:.38f)*4*flight*(1-flight);
                    var at=center+new Vector2(spread,-rise*side);
                    float drop=side*(1-flight)*(i==1?.14f:.2f);
                    ToolInk(at,drop,drop*(1.2f-.45f*flight),1);
                }
            }
            if(phase<.24f || phase>=.91f) return;
            float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.49f,phase));
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,.88f,phase));
            float fade=Mathf.InverseLerp(.24f,.32f,phase)*(1-Mathf.InverseLerp(.76f,.91f,phase));
            float compress=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.48f,.60f,phase));
            var handle=center+new Vector2(0,-side*(.78f-.51f*down+.52f*lift));
            var color=GUI.color;
            GUI.color=new Color(color.r,color.g,color.b,color.a*fade);
            ToolInk(handle,side*(1.16f+.08f*compress),side*(1.16f-.12f*compress),0);
            GUI.color=color;
        }
    }
}
