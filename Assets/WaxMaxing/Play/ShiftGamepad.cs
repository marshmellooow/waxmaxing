using UnityEngine;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        readonly WorkshopPad gamepad=new WorkshopPad();
        Vector2 padCursor,padMotion;
        bool cursorStarted,padEventPending;
        int padClick=-1;
        EventType padEvent;
        bool menuCursor => gamepad.Active && gamepad.InMenu && page!=Page.Game && page!=Page.Driving && page!=Page.Loading && page!=Page.Launch;
        bool CancelKey => Input.GetKeyDown(KeyCode.Escape) || gamepad.Cancel;
        bool Tapped(string action)
        {
            var key=WorkerRig.Bind(action);
            // Mouse buttons are available for remapping in play. In panels
            // they belong to the controls under the cursor.
            bool world=page==Page.Game || page==Page.Driving;
            if((world || key<KeyCode.Mouse0 || key>KeyCode.Mouse6) && Input.GetKeyDown(key)) return true;
            if(!gamepad.Active) return false;
            if(page==Page.Orders || page==Page.Pause || page==Page.MotorMap || page==Page.Garage)
            {
                if(action=="Chart") return gamepad.Press(PadKey.Up) && !gamepad.Held(PadKey.Select);
                if(action=="Orders") return gamepad.Press(PadKey.Y) && !gamepad.Held(PadKey.Select);
                if(action=="Garage") return gamepad.Press(PadKey.Y) && gamepad.Held(PadKey.Select);
            }
            return gamepad.Action(action);
        }
        string ActionHint(string action) => gamepad.Active?WorkshopPad.Hint(action):KeyName(WorkerRig.Bind(action));

        void ReadGamepad()
        {
            bool old=gamepad.Active;
            bool menu=page!=Page.Game && page!=Page.Driving;
            bool mouse=Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) ||
                Mathf.Abs(Input.GetAxisRaw("Mouse X"))+Mathf.Abs(Input.GetAxisRaw("Mouse Y"))>.15f ||
                Input.mouseScrollDelta.sqrMagnitude>0 || Input.anyKeyDown;
            gamepad.Poll(menu,mouse);
            if(old!=gamepad.Active)
            {
                if(menu) Cursor.visible=!gamepad.Active;
                if(old && !gamepad.Connected && playing && page==Page.Driving) SetPage(Page.Pause);
                if(old && !gamepad.Connected && playing && !networked && page==Page.Game)
                {
                    SetPage(trial?Page.TrailPause:Page.Pause);
                    Say("Controller getrennt. Du kannst mit Maus und Tastatur weiterspielen.");
                }
            }
            if(menu && gamepad.Active && rebind!=null && gamepad.Cancel) rebind=null;
            PadCursorStep(Time.unscaledDeltaTime);
        }

        void PadCursorStep(float seconds)
        {
            padEventPending=false;
            if(!menuCursor)
            {
                if(padClick>=0) { padEventPending=true; padEvent=EventType.MouseUp; }
                return;
            }
            if(!cursorStarted)
            {
                cursorStarted=true;
                padCursor=new Vector2(Screen.width*.5f,Screen.height*.5f);
            }
            float unit=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            var axis=gamepad.Move;
            axis.y=-axis.y;
            var before=padCursor;
            float dt=Mathf.Min(seconds,.065f);
            padCursor+=axis*(Mathf.Lerp(210,946,axis.magnitude)*unit*dt);
            padCursor.x=Mathf.Clamp(padCursor.x,3,Screen.width-3);
            padCursor.y=Mathf.Clamp(padCursor.y,3,Screen.height-3);
            padMotion=padCursor-before;
            if(padClick>=0)
            {
                padEvent=gamepad.Held(padClick==0?PadKey.A:PadKey.X)?EventType.MouseDrag:EventType.MouseUp;
                padEventPending=true;
            }
            else if(gamepad.Press(PadKey.A) || gamepad.Press(PadKey.X))
            {
                padClick=gamepad.Press(PadKey.A)?0:1;
                padEvent=EventType.MouseDown;
                padEventPending=true;
            }
            else if(Mathf.Abs(gamepad.Look.y)>.05f)
            {
                padEvent=EventType.ScrollWheel;
                padMotion=new Vector2(0,-gamepad.Look.y*dt*42);
                padEventPending=true;
            }
        }

        void PaintWithPointer()
        {
            var e=Event.current;
            if(opening!=null)
            {
                if(e.type!=EventType.Repaint) return;
                // Paint the real menu behind the opening, with no live pointer or button events.
                bool ready=page==Page.Title;
                if(ready) DrawInterface();
                opening.Draw(ready);
                return;
            }
            if(!menuCursor)
            {
                PadPointer.Cancel(); padClick=-1; padEventPending=false;
                DrawInterface();
                return;
            }
            if(e.type!=EventType.Repaint) { DrawInterface(); return; }
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            if(scale<=0) return;
            var action=padEventPending?padEvent:EventType.Ignore;
            padEventPending=false;
            PadPointer.Begin(padCursor/scale,padMotion/scale,padClick,action);
            try
            {
                DrawInterface();
                // Leave the label under the pointer readable, even on a single digit.
                var p=padCursor;
                var matrix=GUI.matrix;
                float r=(padClick<0?12:9)*scale;
                for(int i=0;i<4;i++)
                {
                    WaxInterface.RotateAbout(p,45+i*90);
                    CastFace(new Rect(p.x-6*scale,p.y+r-2.6f*scale,12*scale,5.2f*scale),Dark,2.6f*scale);
                    CastFace(new Rect(p.x-4.7f*scale,p.y+r-1.21f*scale,9.4f*scale,2.42f*scale),padClick<0?Paper:Mint,1.21f*scale);
                    GUI.matrix=matrix;
                }
                CastFace(new Rect(p.x-1.9f*scale,p.y-1.9f*scale,3.8f*scale,3.8f*scale),Dark,1.9f*scale);
                CastFace(new Rect(p.x-1.2f*scale,p.y-1.2f*scale,2.4f*scale,2.4f*scale),Gold,1.2f*scale);
            }
            finally
            {
                PadPointer.End();
                if(action==EventType.MouseUp) padClick=-1;
            }
        }
        void PadSettings()
        {
            Write(7,0,410,32,"Controller für Windows",hudTitle);
            Write(404,1,253,30,gamepad.Connected?"XInput verbunden":"Kein XInput-Gerät",rightValue);
            Slider(40,"Blickgeschwindigkeit","pad.speed",1,.35f,2.4f);
            Toggle(89,"Vertikalen Blick umkehren","pad.invert",false);
            Toggle(138,"Vibration beim Arbeiten","pad.motor",false);
            WaxInterface.Rule(new Rect(7,195,650,2));
            PadRow(211,"Linker Stick","Gehen / Cursor","Rechter Stick","Blick / Scrollen");
            PadRow(251,"A","Springen / Klick","X","Nutzen / Rechtsklick");
            PadRow(291,"RT  /  LT","Arbeiten / Fächern","LB  /  RB","Werkzeug wechseln");
            PadRow(331,"Y  /  B","Gussbuch / Pastille","Menü","Pause");
            PadRow(371,"LS  /  RS","Kamera / Markieren","B im Menü","Zurück");
            PadRow(411,"↑  /  ↓","Karte / Talpost","←  /  →","Skillbaum / Guss");
            Write(7,461,644,27,"VIEW GEDRÜCKT HALTEN",caption);
            PadRow(498,"↑  /  ↓","Bereit / Pad setzen","←  /  →","Boost / Pad wählen");
            PadRow(538,"Y  /  B","Fuhrpark / Pastillenfilm","RB in Fahrt","Fahrhilfe ohne View");
            PadRow(578,"LB halten","Werkzeugrad","Rechter Stick","Wählen im Rad");
        }

        void PadAddress(float x,float y)
        {
            // The join screen is the only menu requiring typed input. Keep
            // the text field available when the player switches to a keyboard.
            const float width=464;
            WaxInterface.Panel(new Rect(x,y,width,431),true);
            Write(x+24,y+22,width-48,36,relayLobby?"Code eingeben":"IPv4-Adresse eingeben",hudTitle);
            WaxInterface.Rule(new Rect(x+24,y+68,width-48,2));
            const string symbols="1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            string keys=relayLobby?symbols:"123456789.0";
            int columns=relayLobby?6:3;
            float h=relayLobby?44:65;
            float w=(width-42)/columns;
            for(int i=0;i<keys.Length;i++)
            {
                if(!Button(x+24+(i%columns)*w,y+84+i/columns*h,w-6,h-4,keys[i].ToString())) continue;
                if(!relayLobby && address=="127.0.0.1") address="";
                if(address.Length<(relayLobby?32:15)) address+=keys[i];
            }
            if(Button(x+24,y+360,198,46,"Letztes Zeichen") && address.Length>0)
                address=address.Substring(0,address.Length-1);
            if(Button(x+232,y+360,208,46,"Alles löschen")) address="";
        }

        void PadRow(float y,string a,string b,string c,string d)
        {
            WaxInterface.Well(new Rect(8,y,112,32));
            Write(8,y,112,32,a,keycap); Write(130,y,200,32,b,small);
            WaxInterface.Well(new Rect(341,y,112,32));
            Write(341,y,112,32,c,keycap); Write(464,y,207,32,d,small);
        }
    }
}
