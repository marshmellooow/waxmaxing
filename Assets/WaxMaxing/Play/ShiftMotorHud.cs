using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void DrawMotorHud()
        {
            if(watchSlot<0 || economy==null) return;
            CompactStyles();
            var m=economy.Motor(watchSlot);
            float x=20,y=RightHudTop;
            var colour=FleetPaint[watchSlot];
            bool rolling=!watchOnly && m.Runup>0;
            HudPlate(new Rect(x,19,307,rolling?116:94),true);
            Glyph(x+14,34,25,watchOnly?m.Pilot==null?Sign.Auto:Sign.Eye:Sign.Motor,colour);
            Write(x+48,30,146,30,m.Name,shortGoal);
            Write(x+182,30,110,30,SpeedLabel(motorRate[watchSlot]),signRight);
            Glyph(x+16,64,21,Sign.Bag,Silk);
            Write(x+47,59,190,28,Wu(m.Stored)+" / "+Weight(m.Capacity),signValue);
            if(economy.FreightOn) Glyph(x+270,63,21,Sign.Send,Mint);
            TrackLine(new Rect(x+16,91,275,10),m.Stored/(float)m.Capacity,m.Full?Gold:colour);
            if(rolling)
            {
                Glyph(x+16,109,17,Sign.Speed,colour);
                Write(x+40,104,121,26,m.FlowBonus==0?"Tempo halten":"+"+m.FlowBonus+" % Abtrag",briefDetail);
                TrackLine(new Rect(x+166,114,124,6),m.Runup/50f,colour);
            }
            float mapX=canvasW-244;
            var map=new Rect(mapX+9,y+9,206,123.6f);
            HudPlate(new Rect(mapX,y,224,175));
            if(OverviewReady(map)) DrivingInset(map,m);
            if(m.GoldLine && m.GateMs>0) DrawGoldLine(m,19,(mapX+328)*.5f);
            int layer=field.MotorLayer(m.X,m.Z,out float below);
            Glyph(mapX+12,y+143,19,Sign.Map,Gold);
            float edge=HintCap(mapX+36,y+140,ActionHint("Chart"));
            string siteName=layer<0?"Grund":layer==0?"Hell":layer==1?"Honig":layer==2?"Salbei":"Tiefe";
            Write(edge,y+139,mapX+208-edge,27,siteName+"   "+below.ToString("0.#",WorkshopCulture)+" m",briefRight);

            float bottom=canvasH-125;
            HudPlate(new Rect(20,bottom,318,105));
            DrawMotorGauge(new Vector2(74,bottom+52),m);
            DrawVelocity(new Vector2(74,bottom+52),m);
            bool autopilot=watchOnly && m.Pilot==null && m.Job!=MotorJob.None;
            string state=m.LiftMs>0?"Im Anflug":m.Full?"Behälter voll":m.HardStop?"Harte Schicht":
                m.Paused || PlanOnHold(m)?"Pausiert":autopilot?"Autopilot aktiv":
                !m.Blade?"Schild oben":m.Milling?"Tiefenfräse":m.Turbo?"Schub aktiv":"Schild unten";
            Write(134,bottom+11,196,29,state,shortGoal);
            string sub=autopilot && m.Full?(economy.FreightOn?"Werkpost unterwegs":"Werkpost ausgeschaltet"):
                watchOnly?autopilot?JobName(m.Job)+"   "+m.Percent+" %":"Mitfahrt":
                m.Full?economy.FreightOn?"Werkpost unterwegs":ActionHint("Dispatch")+"   Entladen":
                economy.Phase==1?"Honig   "+Gathered(economy.Extracted(1),380):
                !economy.HasPilot?"Autopilot   "+Gathered(economy.MotorWax,Economy.PilotWu):"Schubreserve";
            Write(134,bottom+39,198,26,sub,briefDetail);
            float fuel=autopilot?m.Percent*.01f:economy.Phase==1?Mathf.Clamp01(economy.Extracted(1)/380000f):
                !economy.HasPilot?economy.MotorWax/(float)(Economy.PilotWu*Economy.Wu):m.Charge/3000f;
            TrackLine(new Rect(134,bottom+72,184,10),fuel,colour);
            MotorKeys(m);
        }

        void DrivingInset(Rect map,WaxMotor m)
        {
            if(Event.current.type!=EventType.Repaint) return;
            MapPaper(map,true);
            DrawWorkingArea(m,Mint);
            if(m.GoldLine && m.GateMs>0)
            {
                var gate=KeepPin(FleetPin(m.GateX,m.GateZ),map,7);
                MapSymbol(gate,GarageBase,7,true);
                MapSymbol(gate,Gold,5,true);
            }
            for(int i=0;i<3;i++)
            {
                var other=economy.Motor(i);
                if(i==watchSlot || other.UnlockPhase>economy.Phase) continue;
                MapSymbol(KeepPin(FleetPin(other.X,other.Z),map,6),FleetPaint[i],4);
            }
            var point=KeepPin(FleetPin(m.X,m.Z),map,12);
            if(driveWaypoint.HasValue)
            {
                var p=driveWaypoint.Value;
                Vector3 v=p-new Vector3(m.X,p.y,m.Z);
                if(v.sqrMagnitude<2.25f) driveWaypoint=null;
                else
                {
                    var flag=KeepPin(FleetPin(p.x,p.z),map,11);
                    MapLine(point,flag,Mint,false,true);
                    CastFace(Square(flag,21),PlateBlue,11);
                    Glyph(Square(flag,14),Sign.Flag,Gold);
                }
            }
            DrawMapArrow(point,m.Heading,23);
        }

        void DrawMapArrow(Vector2 point,float yaw,float diameter)
        {
            CastFace(Square(point,diameter+2),Paper,diameter);
            CastFace(Square(point,diameter),JadeInk,diameter);
            var matrix=GUI.matrix;
            WaxInterface.RotateAbout(point,yaw);
            Glyph(Square(point,diameter*.82f),Sign.Pointer,SeaGlass);
            GUI.matrix=matrix;
        }
        void MotorKeys(WaxMotor m)
        {
            bool extended=motorHelp && !watchOnly;
            string help=gamepad.Active?"RB":"F1";
            string garage=gamepad.Active?"B":ActionHint("Garage");
            float width=watchOnly?378:extended?568:434;
            float height=extended?179:53;
            float x=canvasW-width-20,y=canvasH-height-20;
            HudPlate(new Rect(x,y,width,height));
            float Row(float left,float top,string key,string title)
            {
                float e=HintCap(left,top,key);
                float size=LineSize(title,briefDetail)+3;
                Write(e,top,size,25,title,briefDetail);
                return e+size+13;
            }
            float row=y+height-39;
            float left=x+13;
            if(watchOnly) left=Row(left,row,ActionHint("View"),"Ansicht");
            else
            {
                left=Row(left,row,help,extended?"Schließen":"Tasten");
                if(!extended)
                {
                    if(m.HardStop) left=Row(left,row,ActionHint("Fan"),"Anheben");
                    else if(m.Full) left=Row(left,row,ActionHint("Dispatch"),"Entladen");
                    else if(!m.Blade) left=Row(left,row,ActionHint("Fan"),"Senken");
                    else if(m.GoldLine) left=Row(left,row,ActionHint("Forge"),"Spur aus");
                    else left=Row(left,row,ActionHint("Work"),"Fräsen");
                }
            }
            left=Row(left,row,garage,"Fuhrpark");
            Row(left,row,ActionHint("Use"),"Zurück");
            if(!extended) return;
            string move=gamepad.Active?"LS":ActionHint("Forward")+ActionHint("Left")+ActionHint("Back")+ActionHint("Right");
            Row(x+13,y+11,move,"Fahren");
            Row(x+206,y+11,ActionHint("Fan"),"Schild");
            Row(x+361,y+11,ActionHint("Jump"),"Schub");
            Row(x+13,y+47,ActionHint("Work"),"Fräsen");
            Row(x+206,y+47,ActionHint("View"),"Ansicht");
            Row(x+361,y+47,ActionHint("Dispatch"),"Entladen");
            Row(x+13,y+83,ActionHint("Forge"),m.GoldLine?"Goldspur beenden":"Goldspur starten");
            Row(x+206,y+83,ActionHint("Chart"),"Karte");
            Glyph(x+366,y+86,19,Sign.Send,economy.FreightOn?Mint:Muted);
            Write(x+392,y+83,161,25,economy.FreightOn?"Werkpost aktiv":"Werkpost aus",briefDetail);
            WaxInterface.Rule(new Rect(x+14,y+122,width-28,1));
        }

        void DrawGoldLine(WaxMotor m,float y,float middle)
        {
            float left=middle-175;
            HudPlate(new Rect(left,y,350,112),true);
            float dx=m.GateX-m.X,dz=m.GateZ-m.Z;
            float distance=Mathf.Sqrt(dx*dx+dz*dz);
            float angle=Mathf.DeltaAngle(m.Heading,Mathf.Atan2(dx,dz)*Mathf.Rad2Deg);
            string direction=Mathf.Abs(angle)<10?"Geradeaus":Mathf.Abs(angle)>145?"Wenden":angle>0?"Rechts":"Links";
            Write(left+18,y+10,185,24,"GOLDSPUR   /   "+m.Streak+(m.Streak==1?" TOR":" TORE"),caption);
            Write(left+180,y+10,151,24,"Bestwert   "+m.BestStreak,rightValue);
            Write(left+18,y+35,187,28,!m.Blade?"Schild senken":direction+"  "+Mathf.RoundToInt(distance)+" m",hudTitle);
            bool bonus=m.GoldMs>0;
            Write(left+200,y+36,131,26,bonus?"+50 %   ·   "+((m.GoldMs+999)/1000)+" s":"3 Tore  ·  +50 %",rightValue);
            for(int i=0;i<3;i++)
            {
                bool hit=i<m.Streak%3 || (bonus && m.Streak%3==0);
                CastFace(new Rect(left+17+107*i,y+71,102,9),hit?Gold:new Color32(121,85,50,255),4);
            }
            CastFace(new Rect(left+17,y+88,316,5),GarageBase,2);
            CastFace(new Rect(left+17,y+88,316*m.GateMs/WaxMotor.GateDuration,5),m.GateMs<1600?MapRed:Mint,2);
        }

        static void DrawMotorGauge(Vector2 center,WaxMotor motor)
        {
            CastFace(Square(center,92),new Color32(188,119,63,255),46);
            CastFace(Square(center,86),GarageBase,43);
            float ratio=Mathf.Clamp01(Mathf.Abs(motor.Speed)/(1.58f*motor.MaxSpeed));
            for(int i=0;i<=24;i++)
            {
                float unit=i/24f,angle=(-126+252*unit)*Mathf.Deg2Rad;
                var tick=center+new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*36;
                float size=i%4==0?5:3;
                CastFace(Square(tick,size),unit<=ratio?FleetPaint[motor.Slot]:new Color32(114,78,56,255),size*.5f);
            }
        }

        void DrawVelocity(Vector2 center,WaxMotor m)
        {
            string digits=Mathf.RoundToInt(Mathf.Abs(m.Speed)*3.6f).ToString();
            float width=hudTitle.CalcSize(new GUIContent(digits)).x;
            Write(center.x-width*.5f,center.y-21,width+1,28,digits,hudTitle);
            Write(center.x-37,center.y+4,74,22,"km/h",keycap);
        }
    }
}
