using System;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Count confirmed personal yields. The furnace, other players and automatic
        // presses have their own production figures and never inflate this receipt.
        readonly int[] harvestSeconds=new int[60];
        readonly int[] harvestBars=new int[20];
        double activeSeconds;
        long handWax;
        int handHits,handFans,handRolls;
        GUIStyle sheetFine,sheetValue,sheetRight;

        void BeginTimesheet()
        {
            Array.Clear(harvestSeconds,0,harvestSeconds.Length);
            activeSeconds=0;
            handWax=0;
            handHits=handFans=handRolls=0;
        }

        void AdvanceTimesheet(float dt)
        {
            int before=(int)activeSeconds;
            activeSeconds+=dt;
            int after=(int)activeSeconds;
            for(int i=Math.Max(before+1,after-59);i<=after;i++) harvestSeconds[i%60]=0;
        }

        void TallyCut(int amount,bool sweep)
        {
            handWax+=amount;
            handHits++;
            if(sweep) handFans++;
            harvestSeconds[(int)activeSeconds%60]+=amount;
        }

        int CollectBars(out int peak)
        {
            peak=1;
            int sum=0;
            for(int i=0;i<20;i++)
            {
                int first=(int)activeSeconds+1+i*3;
                int wax=harvestSeconds[first%60]+harvestSeconds[(first+1)%60]+harvestSeconds[(first+2)%60];
                harvestBars[i]=wax;
                peak=Math.Max(peak,wax);
                sum+=wax;
            }
            return sum;
        }

        static string ElapsedLabel(double seconds)
        {
            var t=TimeSpan.FromSeconds(seconds);
            return ((int)t.TotalHours).ToString("00")+":"+t.Minutes.ToString("00")+":"+t.Seconds.ToString("00");
        }

        void DrawTimesheet(float x,float y)
        {
            PrepareGoldInk(); SkillStyles();
            if(sheetFine==null)
            {
                sheetFine=Label(text.font,13,DraftInk,true);
                sheetValue=Label(text.font,23,DraftInk,true);
                sheetRight=Label(text.font,16,DraftInk,true,TextAnchor.MiddleRight);
            }
            WaxInterface.Panel(new Rect(x,y,424,466),true);
            BookPrint(new Rect(x+32,y+26,53,53),1);
            Write(x+96,y+19,213,42,"Schichtzettel",heading);
            if(IconKey(new Rect(x+308,y+28,94,46),Sign.Eye,"Foto")) { OpenPhoto(); return; }
            Write(x+102,y+60,279,22,(developerTest?"Testschicht":QuarryName(quarryNumber))+"   /   "+economy.Stamps+" Stempel",caption);
            GUI.DrawTexture(new Rect(x+21,y+99,382,267),planPaper);
            float a=x+43,b=a+206;
            Write(a,y+117,185,20,"DEIN ABBAU",sheetFine);
            Write(b,y+117,132,20,"AKTIVE ZEIT",sheetFine);
            Write(a,y+137,197,35,(handWax/1000d).ToString("#,0.##",WorkshopCulture)+" WU",sheetValue);
            Write(b,y+137,133,35,ElapsedLabel(activeSeconds),sheetValue);
            Fill(new Rect(a,y+181,338,1),DraftInk);
            int sum=CollectBars(out int peak);
            Write(a,y+186,209,26,"Letzte 60 Spielsekunden",paperBody);
            Write(a+209,y+186,129,26,(sum/1000d).ToString("#,0.##",WorkshopCulture)+" WU",sheetRight);
            for(int i=0;i<harvestBars.Length;i++)
            {
                float barX=a+17*i;
                Fill(new Rect(barX,y+221,14,55),new Color32(109,55,26,28));
                if(harvestBars[i]==0) continue;
                float height=Mathf.Max(2,55f*harvestBars[i]/peak);
                CastFace(new Rect(barX,y+276-height,14,height),harvestBars[i]==peak?
                    new Color32(180,81,31,255):new Color32(40,105,95,255),2);
            }
            Fill(new Rect(a,y+285,338,1),DraftInk);
            Write(a,y+294,130,21,"SCHNITTE",sheetFine);
            Write(a+130,y+294,100,21,"FÄCHER",sheetFine);
            Write(a+238,y+294,105,21,"DAVON ROLLEN",sheetFine);
            Write(a,y+313,122,32,handHits.ToString("N0",WorkshopCulture),sheetValue);
            Write(a+130,y+313,105,32,handFans.ToString("N0",WorkshopCulture),sheetValue);
            Write(a+238,y+313,105,32,handRolls.ToString("N0",WorkshopCulture),sheetValue);
            if(!owner)
            {
                WaxInterface.Seal(new Rect(x+36,y+391,40,40),"crew");
                Write(x+87,y+387,299,48,"Der Host sichert eure Schicht.",text);
                return;
            }
            double ago=Time.realtimeSinceStartupAsDouble-savedAt;
            string state=saveError?"Sicherung fehlgeschlagen":saving!=null?"Wird gespeichert …":
                savedAt<0?"Noch nicht gespeichert":ago<3?"Gerade gespeichert":"Vor "+(int)ago+" s gespeichert";
            Write(x+29,y+386,187,23,"SPIELSTAND",caption);
            Write(x+29,y+410,190,25,state,small);
            if(IconKey(new Rect(x+210,y+389,190,49),Sign.Save,"Jetzt speichern") && Save()) sound.Cue("die");
        }
    }
}
