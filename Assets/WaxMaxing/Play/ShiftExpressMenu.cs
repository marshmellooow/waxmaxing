using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static string Points(int n) { return n.ToString("N0",WorkshopCulture); }
        static string RaceTime(double seconds)
        {
            int t=Mathf.CeilToInt((float)seconds);
            return (t/60).ToString()+":"+(t%60).ToString("00");
        }
        void DrawSprintBook(float x,float y)
        {
            GUI.DrawTexture(new Rect(x,y,436,410),planPaper,ScaleMode.StretchToFill);
            Write(x+24,y+14,389,39,"90 Sekunden im Kerzental",paperHead);
            string[] steps={"Triff die Leuchtringe","Halte die Serie","Liefere frisches Wachs"};
            string[] tips={"Ein Schnitt im Ring gibt 100 Punkte.\nDer nächste Ring leuchtet sofort auf.",
                "Triff alle 6,5 Sekunden einen Ring.\nIn Serie gibt es bis zu 500 Punkte.",
                "Jede WU am Ofen gibt 20 Punkte.\nJeder Fächerschnitt bringt 60 extra."};
            for(int i=0;i<3;i++)
            {
                float ry=y+63+i*108;
                CastFace(new Rect(x+22,ry,390,1.3f),new Color32(145,102,57,125),.5f);
                BookPrint(new Rect(x+23,ry+23,59,59),i==0?2:i==1?1:0);
                Write(x+99,ry+9,301,27,steps[i],paperHead);
                Write(x+99,ry+40,310,64,tips[i],paperBody);
            }
            float rhs=x+456;
            Write(rhs,y,424,35,"Dein Rekord",planHeadline);
            Write(rhs,y+6,420,26,Points(highScore)+" Punkte",rightValue);
            int best=ExpressShift.Medal(highScore);
            for(int i=1;i<=3;i++)
            {
                float a=rhs+(i-1)*144;
                WaxInterface.Well(new Rect(a,y+54,136,127));
                WaxInterface.Seal(new Rect(a+45,y+66,46,46),best>=i?"flag":"lock");
                Write(a+7,y+116,122,25,Medals[i],keycap);
                Write(a+7,y+145,122,24,Points(Thresholds[i]),keycap);
            }
            if(sprint!=null)
            {
                string run=Racing?"Noch "+RaceTime(sprint.Remaining):Medals[ExpressShift.Medal(sprint.Points)];
                Write(rhs,y+203,422,30,(recordBeaten?"Neuer Rekord":run)+"   ·   "+Points(sprint.Points)+" Punkte",hudTitle);
                Write(rhs,y+238,422,26,sprint.Rings+" Ringe   /   längste Serie "+sprint.Longest+"   /   "+sprint.Fans+" Fächer",small);
                Write(rhs,y+266,422,26,Wu(sprint.Banked)+" WU eingeliefert",small);
            }
            else
            {
                Write(rhs,y+197,423,35,"Eine Runde auf Zeit",hudTitle);
                Write(rhs,y+238,416,72,"Folge Melli zum ersten Ring. Für eine gute Serie brauchst du Platz im Rucksack. Leere ihn vor dem Start.",hudDetail);
            }
            if(Racing)
            {
                if(Button(rhs,y+343,188,51,"Abbrechen")) DropSprint();
                if(Button(rhs+201,y+343,223,51,"Weiterspielen",true)) SetPage(Page.Game);
            }
            else if(GuidedTutorialActive)
                Write(rhs,y+345,420,32,"Schließe zuerst das Tutorial ab.",small);
            else
            {
                if(developerTest) Write(rhs,y+302,422,30,"Testschicht ohne Rekordwertung",caption);
                if(Button(rhs,y+343,424,51,sprint==null?"Eilschicht starten":"Noch eine Runde",true)) StartSprint();
            }
        }

        void DrawRaceTracker()
        {
            PrepareGoldInk();
            float x=canvasW-322,y=RightHudTop;
            WaxInterface.Panel(new Rect(x,y,300,116));
            if(!Racing)
            {
                WaxInterface.Impression(new Rect(x+15,y+18,46,46),"flag",StillWax?1:Mathf.Clamp01((Time.unscaledTime-finishAt)*2));
                Write(x+70,y+11,220,23,recordBeaten?"NEUER REKORD":"EILSCHICHT BEENDET",caption);
                Write(x+70,y+34,217,33,Points(sprint.Points)+" Punkte",hudTitle);
                Write(x+18,y+74,274,27,Medals[ExpressShift.Medal(sprint.Points)]+"   /   "+ActionHint("Orders")+"   Noch eine Runde",small);
                return;
            }
            Write(x+18,y+10,140,24,cup!=null?"SPIELER "+(cup.Finished+1)+"  /  "+cup.Count:trial?"ZEITRENNEN":"EILSCHICHT",caption);
            Write(x+132,y+10,148,24,RaceTime(sprint.Remaining),rightValue);
            Write(x+17,y+33,195,34,Points(sprint.Points)+" Punkte",hudTitle);
            bool bonus=Time.unscaledTime-scoreAt<.96f;
            Write(x+194,y+37,87,27,bonus?"+"+sprint.LastBonus:"× "+sprint.Multiplier,rightValue);
            Meter(new Rect(x+18,y+72,264,11),(float)(sprint.Window/ExpressShift.ChainWindow));
            Write(x+18,y+84,266,25,sprint.Combo>0?"Serie "+sprint.Combo+"   ·   "+sprint.Window.ToString("0.0",WorkshopCulture)+" s":
                trial?"Triff den leuchtenden Ring":ActionHint("Orders")+"   Gussbuch",small);
            if(sprint.Elapsed<.64)
            {
                float cx=canvasW*.5f,cy=canvasH*.32f;
                WaxInterface.Panel(new Rect(cx-65,cy-31,130,62));
                string n=sprint.Elapsed<0?Math.Ceiling(-sprint.Elapsed).ToString():"Los!";
                var size=amountInk.fontSize;
                var color=amountInk.normal.textColor;
                amountInk.fontSize=32;
                amountInk.normal.textColor=Mint;
                Write(cx-55,cy-25,110,50,n,amountInk);
                amountInk.fontSize=size;
                amountInk.normal.textColor=color;
            }
        }
    }
}
