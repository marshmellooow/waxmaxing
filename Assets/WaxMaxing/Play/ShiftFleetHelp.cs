using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool fleetHelp;

        void PilotMeter(float x,float y,string title,long gathered,int target)
        {
            Write(x,y,182,23,title,signValue);
            Write(x+181,y,202,23,Gathered(gathered,target),rightValue);
            StudyBar(new Rect(x,y+26,384,8),gathered,target,HotWax);
        }

        void FleetHelpStep(float x,float y,Sign sign,string title,string hint,bool ready)
        {
            var r=new Rect(x,y,439,90);
            WaxInterface.Well(r);
            CastFace(Square(new Vector2(x+34,y+33),41),ready?JadeInk:PlateBlue,21);
            Glyph(x+22,y+21,24,sign,ready?Mint:Brass);
            Write(x+69,y+9,328,30,title,hudTitle);
            Glyph(x+400,y+15,21,ready?Sign.Check:Sign.Layers,ready?Mint:Brass);
            Write(x+69,y+38,353,43,hint,hudDetail);
        }

        void DrawFleetHelp()
        {
            SignStyles();SkillStyles();PrepareGoldInk();
            const int width=954,height=608;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(31,21,28,119));
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            Glyph(x+30,y+27,43,Sign.Auto,HotWax);
            Write(x+89,y+18,810,50,"Wann fahren die Maschinen selbst?",heading);
            Write(x+90,y+66,833,25,"Ein Auftrag startet den Autopiloten. Du kannst im Revier weiterarbeiten.",signValue);
            float left=x+27,top=y+113;
            var sheet=new Rect(left,top,438,396);
            GUI.DrawTexture(sheet,planPaper);
            var shot=motorYard?.Print(0);
            if(shot) GUI.DrawTexture(new Rect(left+229,top+9,195,126),shot,ScaleMode.ScaleToFit,true);
            Write(left+20,top+23,231,32,"Autopilot",paperHead);
            Write(left+20,top+56,216,44,economy.HasPilot?"Freigeschaltet":"Zwei Wege zum Ziel",paperBody);
            long count=economy.MotorWax;
            Write(left+20,top+131,395,32,"Stufe 2 und 600 WU per Fahrzeug",paperHead);
            Write(left+20,top+173,235,26,"Über alle Fahrten",paperBody);
            Write(left+259,top+173,170,26,Gathered(count,Economy.PilotWu),paperBody);
            StudyBar(new Rect(left+21,top+207,391,12),count,Economy.PilotWu,HotWax);
            Write(left+20,top+233,402,26,economy.Phase>=3?"Fahrzeugmenge ab Stufe 3 freiwillig":
                economy.PilotRemainingWu>0?"Noch "+economy.PilotRemainingWu+" WU mit dem Honigdachs abbauen":
                economy.Phase>=2?"Beide Ziele erreicht":"Fahrzeugziel erreicht. Jetzt fehlt Stufe 2.",paperBody);
            CastFace(new Rect(left+20,top+281,395,1),DraftInk,.5f);
            Write(left+20,top+299,390,34,"Oder Stufe 3 erreichen",paperHead);
            Write(left+20,top+338,395,28,"Das reicht auch ohne eine einzige Fahrt.",paperBody);
            float right=x+486;
            bool available=economy.HasPilot && economy.MotorPool;
            FleetHelpStep(right,top,Sign.Motor,"Selbst fahren   ·   Stufe 1",
                "Fuhrpark aktivieren. Das Schild schabt in Fahrt, die Fräse gräbt im Stand.",economy.FleetAvailable);
            FleetHelpStep(right,top+102,Sign.Locate,"Autopilot für ein Feld",
                "Fahrzeug und Tagebau wählen. Feld empfehlen lassen und „Tagebau starten“ drücken.",available);
            FleetHelpStep(right,top+204,Sign.Auto,"Abbauplan für mehrere Felder",
                "Der Host wählt ein Ziel und teilt Fahrzeuge ein. Die Flotte sucht selbst neue Flächen.",available);
            FleetHelpStep(right,top+306,Sign.Send,"Werkpost",
                "Sie holt die Ladung ab. Ist sie aus, bleiben volle Maschinen stehen.",economy.MotorPool && economy.FreightOn);
            WaxInterface.Rule(new Rect(x+27,y+525,897,2));
            if(IconKey(new Rect(x+29,y+541,236,44),Sign.Layers,"Zur Forschung"))
            { OpenResearchGuide(); return; }
            if(available && IconKey(new Rect(x+284,y+541,269,44),Sign.Auto,
                !owner || economy.Plan.Active?"Abbauplan ansehen":"Abbauplan erstellen",true))
            { fleetHelp=false; ShowExtraction(); return; }
            if(IconKey(new Rect(x+697,y+541,228,44),Sign.Back,"Zum Fuhrpark",!available)) fleetHelp=false;
        }
    }
}
