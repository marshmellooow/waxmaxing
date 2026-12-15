using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Transform benchFlame;
        CandleMould candleGlass;
        bool castingLight,lightHand,lightAssist;
        float lightAmount,lightTilt,lightTravel,lightClock,lightTarget,lightAim,lightRest;
        bool LightPending=>requestSent>=0 && Time.unscaledTime-requestSent<6;
        Rect PourPanel=>new Rect(canvasW*.5f+6,canvasH*.5f-238,468,476);

        void BeginLightPour()
        {
            if(castingLight || LightPending || !turntable || !working.Valid || working.Bits==priorCast ||
                !economy.MayCast(commission) || economy.Lantern(commission).Bits!=priorCast) return;
            if(!candleGlass) candleGlass=CandleMould.Create(site,turntable,modelCandle,benchFlame);
            castingLight=true;
            castNotice=null;turning=-1;
            lightAmount=lightTilt=lightTravel=lightClock=lightRest=lightAim=lightTarget=0;
            lightHand=lightAssist=false;
            turnTool.gameObject.SetActive(false);
            candleGlass.Open();
            sound.Cue("sample");
        }
        void EndLightPour()
        {
            if(!castingLight) return;
            if(candleGlass) candleGlass.Close();
            castingLight=lightHand=lightAssist=false;
            if(sound) sound.EndPour();
        }

        void AdvanceLightPour(float dt)
        {
            if(requestSent>=0)
            {
                if(!LightPending)
                {
                    EndLightPour();
                    castNotice="Keine Bestätigung. Du kannst es erneut versuchen.";
                    requestSent=-10;
                }
                return;
            }
            if(economy.Lantern(commission).Bits!=priorCast || !economy.MayCast(commission))
            {
                EndLightPour();
                return;
            }
            if(lightAmount>=1)
            {
                lightRest+=dt;
                if(lightRest>=(StillWax?.16f:.65f)) CommitLight();
                return;
            }
            if(!visualCheck && !Application.isFocused) lightAssist=lightHand=false;
            if(!visualCheck && lightHand && !(menuCursor?gamepad.Held(WorkshopPad.Key.A):Input.GetMouseButton(0))) lightHand=false;
            bool steady=StillWax;
            bool open=lightHand || lightAssist;
            lightTilt=Mathf.MoveTowards(lightTilt,open?1:0,dt*(steady?40:4.7f));
            lightAim=Mathf.MoveTowards(lightAim,lightHand?lightTarget:0,dt*4);
            float old=lightTravel;
            const float speed=5.8f;
            lightTravel=open && lightTilt>.72f?Mathf.Min(1,lightTravel+dt*speed):0;
            if(lightTravel>=1)
                lightAmount=Mathf.Min(1,lightAmount+Mathf.Max(0,dt-(1-old)/speed)/candleGlass.Duration);
            lightClock+=dt;
            candleGlass.Pose(lightAmount,lightTilt,lightTravel,steady?0:lightClock,lightAim,TurnedLight.Pigment[working.Ground]);
            sound.Pour(lightTravel>0,lightAmount,true);
            if(lightAmount<1) return;
            lightHand=lightAssist=false;
            sound.EndPour();
            candleGlass.Close();
            if(!steady) modelCandle.Ignite();
        }

        void LightPourInput(Rect grip)
        {
            var e=PadPointer.Current;
            if(e.type==EventType.MouseUp || e.type==EventType.MouseLeaveWindow) lightHand=false;
            if(e.type==EventType.Used || e.type==EventType.Layout || e.type==EventType.Ignore) return;
            var point=e.mousePosition;
            float centre=canvasW*.5f-240;
            var area=new Rect(centre-178,canvasH*.5f-300,356,548);
            bool onWax=area.Contains(point);
            if(!onWax && !grip.Contains(point)) {lightHand=false;return;}
            if(e.type==EventType.MouseDown && e.button==0)
            {
                lightHand=true;lightAssist=false;e.Use();
            }
            if(lightHand) lightTarget=onWax?Mathf.Clamp((centre-point.x)*.012f,-.72f,.72f):0;
        }

        void DrawLightPour()
        {
            var panel=PourPanel;
            float x=panel.x+28,y=panel.y,w=panel.width-56;
            var grip=new Rect(x,y+265,w,57);
            bool ready=lightAmount>=1;
            if(!ready) LightPourInput(grip);
            WaxInterface.Panel(panel,true);
            WaxLettering.Draw(WaxLabel.Tallicht,new Rect(x,y+20,w,68));
            WaxInterface.Rule(new Rect(x,y+95,w,2));
            Write(x+3,y+108,w-6,29,LightPlaces[commission],hudTitle);
            Write(x+3,y+108,w-6,29,(commission+1)+"  /  6",rightValue);
            string hint=ready?"Der Docht sitzt. Gleich leuchtet dein Tallicht.":
                lightAssist?"Du kannst die Kanne jederzeit übernehmen.":
                (gamepad.Active?"Halte A":"Halte die linke Maustaste")+" auf der Glasform oder der Taste unten. Loslassen pausiert den Guss.";
            Write(x+3,y+146,w-6,57,hint,dialogue);
            Write(x+3,y+204,w-6,24,ready?"DOCHT EINSETZEN":lightAssist?"AUTOMATISCHER GUSS":"WACHS IN DER FORM",caption);
            Write(x+3,y+204,w-6,24,Mathf.FloorToInt(lightAmount*100)+" %",rightValue);
            Meter(new Rect(x,y+232,w,18),lightAmount);
            if(ready)
            {
                Write(x,y+276,w,44,LightPending?"Guss wird gesichert …":"Die Glasform hebt sich.",quiet);
                return;
            }
            WaxInterface.Button(grip,lightHand?"Zum Pausieren loslassen":"Zum Gießen halten",true,press,StillWax,"fire");
            if(Button(x,y+333,w,46,lightAssist?"Pausieren":lightAmount>0?"Fertig gießen":"Automatisch füllen"))
            {
                lightAssist=!lightAssist;lightHand=false;
            }
            WaxInterface.Rule(new Rect(x,y+394,w,2));
            if(MenuButton(x,y+408,w,44,lightAmount>0?"Guss verwerfen und bearbeiten":"Zurück zum Entwurf","back"))
                EndLightPour();
        }
    }
}
