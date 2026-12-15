using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        WorkshopReceiver radio;
        Page radioBack;
        GUIStyle stationStyle,trackStyle,frequencyStyle;
        int radioShelf=-1;
        bool TemporaryRadio=>visualCheck || smoke || shiftCheck || scaleCheck || campaignCheck || crewCheck || benchmarking;
        string ReceiverKey=>"radio.sender."+localSeat;

        void InitRadio()
        {
            var receiver=new GameObject("Werksradio auf dem Werkzeugwagen");
            receiver.transform.SetParent(site.transform,false);
            radio=receiver.AddComponent<WorkshopReceiver>();
            rememberedTape=!TemporaryRadio && ShiftPrefs.GetInt(ReceiverKey+".kassette",0)==1;
            radio.Pirate=rememberedTape;
            radio.Build(site,TemporaryRadio,TemporaryRadio?0:ShiftPrefs.GetInt(ReceiverKey,0),
                TemporaryRadio?0:ShiftPrefs.GetInt(ReceiverKey+".zuletzt",0));
            radio.AllStations=!TemporaryRadio && ShiftPrefs.GetInt(ReceiverKey+".rundlauf",0)==1;
            InitSpotify();
        }

        bool RadioInReach(Vector3 feet)=>radio && Near(feet,WorkshopReceiver.Place+Vector3.up*1.18f);

        void OpenRadio()
        {
            if(!radio || page==Page.Radio) return;
            radioShelf=-1;
            radioBack=page;
            SetPage(Page.Radio);
        }

        void CloseRadio()
        {
            if(radioShelf>=0) { radioShelf=-1; return; }
            if(!TemporaryRadio && !developerTest) ShiftPrefs.Save();
            SetPage(radioBack);
        }

        void TuneRadio(int channel)
        {
            if(!radio || channel==Werksprogramm.Tape && !TapeKnown) return;
            pirateTuning=false;
            radio.Pirate=TapeKnown;
            radio.Tune(channel);
            StoreRadio();
        }

        void StoreRadio()
        {
            if(TemporaryRadio || developerTest) return;
            ShiftPrefs.SetInt(ReceiverKey,radio.Station);
            ShiftPrefs.SetInt(ReceiverKey+".zuletzt",radio.LastStation);
            ShiftPrefs.Save();
        }

        void RadioSettingsButton(float y)
        {
            if(!radio) return;
            int channel=radio.Station;
            Write(7,y,271,42,"Werksradio",text);
            if(Button(301,y,362,42,channel<0?"Aus · Senderwahl":WorkshopReceiver.Names[channel]+" · Senderwahl")) OpenRadio();
        }

        void BeginPirateTune()
        {
            if(!CanTunePirate || !radio) return;
            pirateTuning=!pirateTuning;
            if(!pirateTuning) return;
            if(radio.Station<0) radio.Tune(radio.LastStation);
            nextBeat=0;SetPage(Page.Game);
            Say("Auf 108 MHz eingerastet · folge der Nadel und grabe an der stärksten Stelle.");
        }

        static string TrackClock(float time)
        {
            int seconds=Mathf.FloorToInt(time);
            return (seconds/60)+":"+(seconds%60).ToString("00");
        }

        // Keep the list on the selected station even if the current record
        // ends during browsing. Only an explicit selection changes playback.
        Texture2D eveningSleeve;

        void ShowSongList()
        {
            var records=Werksprogramm.Records[radioShelf];
            bool evening=radioShelf==Werksprogramm.LoFi || radioShelf==Werksprogramm.Jazz;
            if(evening && !eveningSleeve) eveningSleeve=Resources.Load<Texture2D>("Werksradio/Spaetschicht");
            float height=144+records.Length*53, width=evening?870:690;
            float left=evening?338:21;
            Rect panel=new Rect((canvasW-width)*.5f,(canvasH-height)*.5f,width,height);
            GUI.BeginGroup(panel); PadPointer.Group(panel);
            WaxInterface.Well(new Rect(0,0,width,height));
            Write(34,12,206,51,"Titelliste",heading);
            WaxLettering.Draw(WaxLabel.Duenenfunk+radioShelf,new Rect((width-226)*.5f,10,226,55));
            float total=0;
            foreach(var record in records) total+=record.seconds;
            Write(width-220,15,186,46,records.Length+" Lieder  ·  "+TrackClock(Mathf.Round(total)),rightValue);
            Fill(new Rect(27,72,width-54,2),LedgerBronze);
            if(evening && eveningSleeve)
            {
                Fill(new Rect(30,89,300,300),new Color32(33,18,17,255));
                Fill(new Rect(27,86,300,300),LedgerBronze);
                GUI.DrawTexture(new Rect(29,88,296,296),eveningSleeve);
            }
            for(int i=0;i<records.Length;i++)
            {
                var item=records[i];
                float row=83+i*53;
                bool selected=radio.Station==radioShelf && radio.Side==i;
                Write(left,row,52,43,(i+1).ToString("00"),stationStyle);
                if(Button(left+59,row,width-left-159,44,item.title,selected))
                {
                    pirateTuning=false;
                    radio.PlaySong(radioShelf,i);
                    StoreRadio();
                    radioShelf=-1;
                    break;
                }
                Write(width-98,row,64,43,TrackClock(Mathf.Round(item.seconds)),rightValue);
            }
            if(MenuButton((width-298)*.5f,height-56,298,43,"Zurück zum Radio","back")) radioShelf=-1;
            GUI.EndGroup(); PadPointer.EndGroup();
        }

        void RadioStation(float x, float width, int id)
        {
            if(Button(x,329,width,42,WorkshopReceiver.Names[id],radio.Station==id)) TuneRadio(id);
        }

        void DrawRadio()
        {
            if(!radio || !radio.Scale) return;
            if(stationStyle==null)
            {
                stationStyle=new GUIStyle(quiet){fontSize=17};
                stationStyle.normal.textColor=LedgerHoney;
                frequencyStyle=new GUIStyle(text){fontSize=19,alignment=TextAnchor.MiddleCenter};
                frequencyStyle.normal.textColor=WorkshopReceiver.DialInk;
                trackStyle=new GUIStyle(heading){fontSize=25,alignment=TextAnchor.MiddleCenter};
            }
            LedgerStyles();
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.08f,.067f,.057f,.61f));
            if(radioShelf==Werksprogramm.Tape && !TapeKnown) radioShelf=-1;
            if(radioShelf>=0) { ShowSongList(); return; }
            bool extra=TapeKnown || CanTunePirate;
            float height=extra?548:497;
            float x=(canvasW-720)*.5f,y=(canvasH-height)*.5f;
            GUI.BeginGroup(new Rect(x,y,720,height));
            PadPointer.Group(new Rect(x,y,720,height));
            GUI.DrawTexture(new Rect(0,0,720,326),radio.Scale);
            int channel=radio.Station;
            for(int i=0;i<WorkshopReceiver.NewFrequencies.Length;i++)
            {
                float pos=WorkshopReceiver.Dial[Werksprogramm.LoFi+i];
                Write(pos-40,65,80,26,WorkshopReceiver.NewFrequencies[i],frequencyStyle);
                Fill(new Rect(pos-16,99,33,1),new Color32(148,115,72,255));
            }
            float marker=WorkshopReceiver.Dial[radio.LastStation];
            var red=new Color32(183,64,44,255);
            Fill(new Rect(marker-1.5f,96,3,28),red);
            Fill(new Rect(marker-5,95,10,4),red);
            if(channel<0) Write(250,158,414,29,"EMPFANG AUS",stationStyle);
            else
            {
                WaxLettering.Draw(WaxLabel.Duenenfunk+channel,new Rect(359,153,196,37));
                Write(583,157,72,29,(radio.Side+1)+" / "+radio.Tracks,stationStyle);
            }
            Write(245,185,421,39,radio.CurrentTitle,trackStyle);
            if(channel>=0 && radio.Voice && radio.Voice.clip)
            {
                var span=radio.Voice.clip.length;
                float current=radio.Voice.time;
                Write(246,157,110,29,TrackClock(current)+" / "+TrackClock(Mathf.Round(span)),stationStyle);
                float fraction=Mathf.Clamp01(current/span);
                Fill(new Rect(272,226,366,3),LedgerBronze);
                Fill(new Rect(272,226,366*fraction,3),LedgerHoney);
            }
            if(channel>=0)
            {
                if(Button(241,248,122,34,"Von vorn")) radio.RestartSong();
                if(Button(367,248,134,34,"Titelliste")) radioShelf=channel;
                if(Button(505,248,167,34,"Nächstes Lied")) radio.NextSong();
            }
            else Write(241,247,431,36,"Zum Einschalten Sender wählen",quiet);
            WaxInterface.Well(new Rect(20,318,680,height-318));
            RadioStation(34,148,0);
            RadioStation(189,102,Werksprogramm.LoFi);
            RadioStation(298,126,1);
            RadioStation(431,96,Werksprogramm.Jazz);
            RadioStation(534,152,2);
            Write(46,386,178,38,"Lautstärke",text);
            var slide=new Rect(206,392,331,28);
            float level=radio.Volume;
            float next=PadPointer.Slider(slide,level,0,1,ledgerThumb);
            if(!Mathf.Approximately(next,level)) radio.SetVolume(next);
            WaxInterface.Meter(new Rect(218,398,307,15),next,Time.unscaledTime,StillWax);
            float thumb=218+Mathf.Clamp01(next)*307;
            Lozenge(new Rect(thumb-6,393,12,25),LedgerBronze);
            Lozenge(new Rect(thumb-3,395,6,20),LedgerCream);
            Write(548,385,118,38,Mathf.RoundToInt(next*100)+" %",rightValue);
            float buttons=439;
            if(extra)
            {
                Fill(new Rect(40,430,640,1),LedgerBronze);
                Write(37,439,306,35,TapeKnown?"PIRATENBAND  ·  108 MHz":"UNBEKANNTER RUF  ·  108 MHz",stationStyle);
                if(TapeKnown && CanTunePirate)
                {
                    if(Button(350,438,151,37,"Kanal 108",channel==Werksprogramm.Tape)) TuneRadio(Werksprogramm.Tape);
                    if(Button(512,438,166,37,pirateTuning?"Peilung beenden":"Signal anpeilen",pirateTuning)) BeginPirateTune();
                }
                else if(Button(408,438,270,37,TapeKnown?"Kanal 108 spielen":pirateTuning?"Peilung beenden":"Signal anpeilen",channel==Werksprogramm.Tape || pirateTuning))
                {if(TapeKnown) TuneRadio(Werksprogramm.Tape);else BeginPirateTune();}
                buttons+=51;
            }
            if(Button(34,buttons,233,43,radio.AllStations?"Folge · alle Sender":"Folge · dieser Sender",radio.AllStations))
            {
                radio.AllStations=!radio.AllStations;
                if(!TemporaryRadio && !developerTest) ShiftPrefs.SetInt(ReceiverKey+".rundlauf",radio.AllStations?1:0);
            }
            if(Button(275,buttons,175,43,channel<0?"Einschalten":"Ausschalten")) TuneRadio(channel<0?radio.LastStation:-1);
            if(MenuButton(458,buttons,228,43,radioBack==Page.Settings?"Zurück zum Ton":"Zurück zum Abbau","back",true)) CloseRadio();
            GUI.EndGroup();
            PadPointer.EndGroup();
        }
    }
}
