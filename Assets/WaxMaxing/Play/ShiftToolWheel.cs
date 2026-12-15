using UnityEngine;
using WaxMaxing.Domain;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly UpgradeId[] ToolPlans={UpgradeId.None,UpgradeId.Scraper,UpgradeId.Shovel,
            UpgradeId.Lighter,UpgradeId.HotTool,UpgradeId.Flame};
        static readonly string[] ToolUses={"Helles Wachs","Dünne Scheiben","Breiter Schnitt",
            "Honigwachs wärmen","Bis Salbeiwachs","Bis Salbeiwachs"};
        const float WheelTap=.17f;
        bool toolDial,dialFromPad;
        int previousTool,hoverTool=-1;
        float dialStart,lastAimed;
        Vector2 toolAim;
        Texture2D toolSector,toolIcons;
        GUIStyle dialName,dialUse,dialHint;
        bool ShowToolWheel=>hoverTool>=0 || Time.unscaledTime-dialStart>=WheelTap;

        void ResetToolBelt()
        {
            CancelToolWheel();
            previousTool=Mathf.Max(0,selected-1);
        }

        void CancelToolWheel()
        {
            if(!toolDial) return;
            toolDial=false;
            hoverTool=-1; toolAim=Vector2.zero;
            waitForWorkRelease=true;
        }

        void BeginToolWheel(bool pad)
        {
            toggled=false;
            rig.CancelWork();
            gamepad.StopFeedback();
            dialFromPad=pad;
            toolDial=true; hoverTool=-1; toolAim=Vector2.zero;
            dialStart=Time.unscaledTime; lastAimed=-10;
        }

        static int ToolDirection(Vector2 aim,int current)
        {
            if(aim.sqrMagnitude<.045f) return -1;
            float bearing=Mathf.Atan2(aim.x,aim.y)*Mathf.Rad2Deg;
            // Keep the pointer steady at a boundary between two tools.
            if(current>=0 && Mathf.Abs(Mathf.DeltaAngle(current*60,bearing))<34) return current;
            return (Mathf.FloorToInt((bearing+30)/60)+6)%6;
        }

        void AimToolWheel(Vector2 aim)
        {
            toolAim=Vector2.ClampMagnitude(aim,1);
            int next=ToolDirection(toolAim,hoverTool);
            if(next>=0) lastAimed=Time.unscaledTime;
            // The stick often springs back a frame before LB is released.
            if(next<0 && dialFromPad && Time.unscaledTime-lastAimed<.135f) return;
            hoverTool=next;
        }

        void ReleaseToolWheel(float held)
        {
            int tier=economy.Get(net.LocalPlayerId).ToolTier;
            int pick=hoverTool;
            if(pick<0 && held<WheelTap)
                pick=dialFromPad?(selected+tier)%(tier+1):previousTool;
            CancelToolWheel();
            if(pick<0 || pick>tier) return;
            Equip(pick);
            if(pick==1 && GuidedTutorialActive && tutorialStep==TutorialStep.Wheel)
                SaveTutorialStep(TutorialStep.TryTool);
        }

        bool ReadToolWheel()
        {
            if(!visualCheck && !Application.isFocused) { CancelToolWheel();return false; }
            var key=WorkerRig.Bind("ToolWheel");
            if(!toolDial)
            {
                bool pad=gamepad.Press(PadKey.LB) && !gamepad.InMenu;
                if(!pad && !Input.GetKeyDown(key)) return false;
                BeginToolWheel(pad);
            }
            if(CancelKey || gamepad.Press(PadKey.B) || dialFromPad && !gamepad.Connected)
            { CancelToolWheel(); return true; }
            float held=Time.unscaledTime-dialStart;
            bool pressing=dialFromPad?gamepad.Using(PadKey.LB):Input.GetKey(key);
            if(dialFromPad)
            {
                if(held>=WheelTap && pressing) AimToolWheel(gamepad.Look);
            }
            else
            {
                var delta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
                if(delta.sqrMagnitude>0) AimToolWheel(toolAim+delta*.14f);
                if(Input.mouseScrollDelta.y!=0)
                {
                    int count=economy.Get(net.LocalPlayerId).ToolTier+1;
                    int from=hoverTool<0||hoverTool>=count?selected:hoverTool;
                    int next=(from+(Input.mouseScrollDelta.y>0?1:count-1))%count;
                    AimToolWheel(ToolVector(next));
                }
            }
            if(!pressing) ReleaseToolWheel(held);
            return true;
        }

        static Vector2 ToolVector(int index)
        {
            float angle=index*(Mathf.PI/3);
            return new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
        }

        void DrawToolIcon(Vector2 center,int index,float size,Color tint)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!toolIcons) toolIcons=Resources.Load<Texture2D>("WaxPrint/Werkzeugrad");
            if(!toolIcons) { Glyph(Square(center,size*.64f),Sign.Tools,tint); return; }
            var saved=GUI.color;
            GUI.color=saved*tint;
            var crop=new Rect(index%3/3f+.001f,index<3?.501f:.001f,1f/3-.002f,.498f);
            GUI.DrawTextureWithTexCoords(Square(center,size),toolIcons,crop);
            GUI.color=saved;
        }

        void DrawToolBelt(float x,float y,PlayerAccount a)
        {
            var key=ActionHint("ToolWheel");
            if(LineSize(key+" halten",briefKey)<76) key+=" halten";
            float w=Mathf.Clamp(KeyWidth(key),28,84);
            CastFace(new Rect(x+12,y+9,w,24),KeyFace,7);
            Write(x+12,y+9,w,24,key,briefKey);
            float left=x+w+23,step=(x+284-left)/6;
            for(int i=0;i<6;i++)
            {
                var center=new Vector2(left+step*(i+.5f),y+21);
                if(i>a.ToolTier)
                {
                    CastFace(Square(center,10),FineGold,5);
                    CastFace(Square(center,7),KeyFace,4);
                    continue;
                }
                bool picked=i==selected;
                CastFace(Square(center,28),picked?Brass:KeyFace,8);
                if(picked) CastFace(Square(center,24),JadeInk,6);
                DrawToolIcon(center,i,picked?26:24,picked?Color.white:new Color(.89f,.85f,.81f));
            }
            Write(x+279,y+7,44,28,(a.ToolTier+1)+" / 6",briefRight);
            Fill(new Rect(x+14,y+41,SatchelWidth-28,1),FineGold);
        }

        // One small antialiased 60-degree plate is reused in all six positions.
        // RGB stores the pressed edge, alpha follows the two arcs and the gap.
        static Texture2D ToolPlate()
        {
            const int w=520,h=316;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
                { name="Messingsegment", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            var ink=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float dx=Mathf.Abs(x+.5f-w*.5f)*.5f,dy=98+(y+.5f)*.5f;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float edge=Mathf.Min(Mathf.Min(252-r,r-119),.5f*dy-.8660254f*dx-2);
                if(edge<-.6f) continue;
                float light=edge<1.6f?1f:edge<3.2f?.40f:.64f+.22f*((r-119)/133);
                byte tone=(byte)(light*255);
                ink[y*w+x]=new Color32(tone,tone,tone,(byte)(255*Mathf.Clamp01(edge+.5f)));
            }
            tex.SetPixels32(ink);
            tex.Apply(false,true);
            return tex;
        }

        string ToolRequirement(int tool,PlayerAccount a)
        {
            if(tool<=a.ToolTier)
                return tool==5 && a.Owns(UpgradeId.FinalHeat)?"Auch Tiefenwachs":ToolUses[tool];
            var plan=ShopCatalog.Find(ToolPlans[tool]);
            if(plan.Prerequisite!=UpgradeId.None && !a.Owns(plan.Prerequisite))
                return "Zuerst "+ShopCatalog.Find(plan.Prerequisite).Name;
            if(plan.RequiredPhase>economy.Phase)
                return "Forschungsstufe "+plan.RequiredPhase;
            return plan.Price.ToString("N0",WorkshopCulture)+" Münzen";
        }

        void DrawToolWheel()
        {
            if(Event.current.type!=EventType.Repaint) return;
            CompactStyles();
            if(!toolSector) toolSector=ToolPlate();
            if(dialName==null)
            {
                dialName=Label(heading.font,23,Silk,true,TextAnchor.MiddleCenter);
                dialUse=Label(text.font,16,Silk,false,TextAnchor.MiddleCenter);
                dialHint=Label(text.font,15,SeaGlass,true,TextAnchor.MiddleCenter);
            }
            var a=economy.Get(net.LocalPlayerId);
            var c=new Vector2(canvasW*.5f,canvasH*.5f-3);
            var old=GUI.matrix;
            float open=StillWax?1:Mathf.SmoothStep(0,1,(Time.unscaledTime-dialStart)/.145f);
            float scale=Mathf.Lerp(.91f,1,open);
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.072f,.049f,.077f,.52f));
            GUI.matrix=old*Matrix4x4.TRS(c,Quaternion.identity,new Vector3(scale,scale,1))*Matrix4x4.Translate(-c);
            var face=GUI.matrix;
            CastFace(Square(c+Vector2.up*5,525),new Color32(23,14,20,160),263);
            CastFace(Square(c,522),BronzeRim,261);
            CastFace(Square(c,517),Gold,259);
            CastFace(Square(c,513),PressInk,257);
            for(int i=0;i<6;i++)
            {
                bool focus=hoverTool==i,held=selected==i,locked=i>a.ToolTier;
                var dir=ToolVector(i); dir.y=-dir.y;
                Color fill=focus?(locked?new Color32(166,109,75,255):new Color32(255,195,91,255)):
                    held?new Color32(44,118,116,255):locked?new Color32(63,49,53,255):new Color32(112,69,55,255);
                WaxInterface.RotateAbout(c,i*60);
                GUI.DrawTexture(new Rect(c.x-130,c.y-256,260,158),toolSector,ScaleMode.StretchToFill,true,0,fill,0,0);
                GUI.matrix=face;
                float size=focus?106:98;
                var seat=c+dir*184;
                DrawToolIcon(seat+new Vector2(1,4),i,size,new Color(0,0,0,.49f));
                DrawToolIcon(seat,i,size,locked && !focus?new Color(.62f,.55f,.52f,.76f):Color.white);
                var number=c+dir*254;
                if(locked) StateRivet(number,false,false);
                else
                {
                    CastFace(Square(number,30),PressInk,15);
                    CastFace(Square(number,26),held?SeaGlass:focus?HotCore:Brass,13);
                    Write(number.x-14,number.y-14,28,28,(i+1).ToString(),signNumber);
                }
            }
            CastFace(Square(c,233),BronzeRim,117);
            CastFace(Square(c,228),new Color32(36,28,31,255),114);
            CastFace(Square(c,215),FineGold,108);
            CastFace(Square(c,213),new Color32(36,29,32,255),107);
            int focusTool=hoverTool<0?selected:hoverTool;
            bool available=focusTool<=a.ToolTier;
            Write(c.x-100,c.y-73,200,25,"WERKZEUG   "+(a.ToolTier+1)+" / 6",briefKey);
            Write(c.x-107,c.y-43,214,36,ToolNames[focusTool],dialName);
            Write(c.x-106,c.y-5,212,26,ToolRequirement(focusTool,a),dialUse);
            Fill(new Rect(c.x-60,c.y+31,120,1),FineGold);
            string state=!available?"Gesperrt":focusTool==selected?"In der Hand":"Loslassen";
            Write(c.x-86,c.y+39,172,26,state,available?dialHint:briefKey);
            if(hoverTool>=0)
            {
                var point=c+new Vector2(toolAim.x,-toolAim.y).normalized*118;
                WaxInterface.RotateAbout(point,Mathf.Atan2(toolAim.x,toolAim.y)*Mathf.Rad2Deg);
                Glyph(Square(point,29),Sign.Pointer,available?SeaGlass:Gold);
            }
            GUI.matrix=old;
            if(recordingWorkshop) return;
            string guide=dialFromPad?"Rechten Stick bewegen    ·    LB loslassen    ·    B abbrechen":
                "Maus bewegen    ·    "+ActionHint("ToolWheel")+" loslassen    ·    Esc abbrechen";
            if(GuidedTutorialActive && tutorialStep==TutorialStep.Wheel)
                guide="Handschaber oben rechts   ·   "+(dialFromPad?"LB":ActionHint("ToolWheel"))+" loslassen";
            float width=LineSize(guide,briefCentre)+52;
            HudPlate(new Rect(c.x-width*.5f,c.y+286,width,42),true);
            Write(c.x-width*.5f,c.y+286,width,42,guide,briefCentre);
        }
    }
}
