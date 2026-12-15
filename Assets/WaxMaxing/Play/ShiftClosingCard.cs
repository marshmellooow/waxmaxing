using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Drawing a card never awards a completion. The provider reads the
        // cached result and the feedback target opens only on an explicit click.
        partial void ClosingStatistics(ref string line);
        partial void ClosingFeedback(bool open,ref bool available,ref string status);

        const string ClosingNote="Ich habe WaxMaxing komplett per Vibe Coding mit KI entwickelt. "+
            "Mein Respekt gilt den Entwicklerinnen und Entwicklern, die an jedem Detail feilen, bis sich selbst ein Sprung richtig anfühlt.";
        GUIStyle closingNoteStyle;
        bool confirmClosingExit;

        void DrawClosingCard(float phase)
        {
            SignStyles();
            if(closingNoteStyle==null)
                closingNoteStyle=new GUIStyle(Label(text.font,16,Paper,false,TextAnchor.UpperLeft)){wordWrap=true};

            // Keep the ship and the sky above the card in the final shot.
            const float width=950, height=304;
            float x=(canvasW-width)*.5f,y=canvasH-height-20+14*(1-Mathf.SmoothStep(0,1,phase*3));
            bool preview=rehearsalView;
            bool team=!preview && (networked || peers.Count>0);
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            WaxInterface.Impression(new Rect(x+24,y+17,54,54),"flag",phase);
            Write(x+90,y+11,566,42,team?"Ihr habt das Schiff gestartet!":"Du hast das Schiff gestartet!",heading);
            if(!preview && CanWear(CrownHat))
            {
                Glyph(x+663,y+23,23,Sign.Sun,Gold);
                Write(x+690,y+19,231,31,"Sonnenkrone in der Umkleide",signHot);
            }

            string line=preview?"F8   ·   Generalprobe ohne Speichern oder Wertung":
                developerTest?"Testschicht   ·   Ohne Wertung":
                (team?"Koop-Schicht":QuarryName(quarryNumber))+"   ·   Deine Werkstatt bleibt geöffnet.";
            if(!preview && !developerTest && economy.Completed) ClosingStatistics(ref line);
            Write(x+91,y+50,830,23,line,signMint);
            WaxInterface.Rule(new Rect(x+28,y+78,894*Mathf.SmoothStep(0,1,phase*2),2));

            Write(x+30,y+88,507,29,"Danke, dass du bis hierher getestet hast!",hudTitle);
            Write(x+30,y+122,505,81,ClosingNote,closingNoteStyle);
            ClosingLedger(new Rect(x+551,y+90,371,109),preview);
            if(preview)
            {
                if(IconKey(new Rect(x+28,y+233,256,47),Sign.Back,"Zurück   ·   Esc")) CloseFinalePreview();
                else if(MenuButton(x+596,y+233,326,47,"Wiederholen   ·   "+ActionHint("Ready"),"play",true))
                    PlayFinalePreview();
                return;
            }
            ClosingActions(x,y);
        }

        void ClosingLedger(Rect r,bool preview)
        {
            WaxInterface.Well(r);
            float x=r.x+15,y=r.y+8,w=r.width-30;
            if(preview)
            {
                Glyph(x,y+6,30,Sign.Film,Brass);
                Write(x+39,y+6,w-39,30,"Vorschau der Abschlusskarte",signLabel);
                Write(x,y+39,w,49,"Deine Bilanz erscheint hier, wenn du das Schiff in deinem Revier startest.",hudDetail);
                return;
            }
            string cargo=(economy.Delivered/1000d).ToString("N0",WorkshopCulture)+" WU geliefert   ·   "+
                economy.Sweeps.ToString("N0",WorkshopCulture)+" Fächer";
            string hand=ElapsedLabel(activeSeconds)+"   ·   "+(handWax/1000d).ToString("N2",WorkshopCulture)+" WU von Hand";
            Write(x,y,w,21,economy.Stamps+" Stempel   ·   "+economy.Blossoms+(economy.Blossoms==1?" Blüte":" Blüten")+
                "   ·   "+LightsInValley+(LightsInValley==1?" Tallicht":" Tallichter"),signFoot);
            Write(x,y+20,w,24,cargo,LineSize(cargo,signLabel)<=w?signLabel:guideSmall);
            Write(x,y+48,w,21,"Deine letzte Schicht",signFoot);
            Write(x,y+68,w,24,hand,LineSize(hand,signLabel)<=w?signLabel:guideSmall);
        }

        void ClosingActions(float x,float y)
        {
            float row=y+233;
            if(confirmClosingExit)
            {
                Write(x+30,row,461,47,"Die Koop-Schicht für alle beenden?",hudTitle);
                if(IconKey(new Rect(x+511,row,183,47),Sign.Back,"Abbrechen")) confirmClosingExit=false;
                else if(IconKey(new Rect(x+704,row,218,47),Sign.Home,"Koop beenden",true))
                {
                    confirmClosingExit=false;
                    LeavePresentation();
                    EndSession();
                }
                return;
            }
            bool available=false;
            string status=null;
            ClosingFeedback(false,ref available,ref status);
            if(string.IsNullOrEmpty(status))
                status=available?"Was hat dir Spaß gemacht? Wo bist du hängen geblieben?":"Zurzeit ist kein Feedbackformular hinterlegt.";
            Write(x+30,y+204,890,23,status,signHint);
            GUI.enabled=available;
            bool feedback=IconKey(new Rect(x+28,row,196,47),Sign.Link,"Feedback geben",available);
            GUI.enabled=true;
            if(feedback && available) ClosingFeedback(true,ref available,ref status);
            else if(IconKey(new Rect(x+234,row,169,47),Sign.Crew,"Gruppenfoto")) OpenPhoto();
            else if(IconKey(new Rect(x+413,row,174,47),Sign.Home,"Hauptmenü"))
            {
                if(owner && networked && peers.Count>0) confirmClosingExit=true;
                else { LeavePresentation(); EndSession(); }
            }
            else if(IconKey(new Rect(x+597,row,325,47),Sign.Play,"Im Revier weiterspielen",true))
                LeavePresentation();
        }
    }
}
