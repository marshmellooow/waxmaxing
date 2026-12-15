using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Inspect the assets inside the shipped player as well as the raw
        // files. A sync conflict can otherwise leave an old cut at the name
        // actually requested by Resources.Load and the new one beside it.
        static void CheckRecordings(StringBuilder report)
        {
            var expected=new System.Collections.Generic.Dictionary<string,float> {{"Eilschicht",90}};
            foreach(var station in Werksprogramm.Records)
                foreach(var record in station)
                    expected.Add(record.file,record.seconds);
            var clips=Resources.LoadAll<AudioClip>("Werksradio");
            if(clips.Length!=25 || expected.Count!=25)
                throw new IOException("Unerwartete Zahl von Radioaufnahmen: "+clips.Length);
            float duration=0;
            foreach(var clip in clips)
            {
                if(!expected.TryGetValue(clip.name,out float seconds) ||
                   clip.frequency!=44100 || clip.channels!=2 || clip.loadType!=AudioClipLoadType.Streaming ||
                   Mathf.Abs(clip.length-seconds)>.055f)
                    throw new IOException("Abweichende Musikdatei: "+clip.name+" · "+clip.frequency+" Hz · "+clip.length+" s · "+clip.loadType);
                expected.Remove(clip.name);
                duration+=clip.length;
            }
            if(expected.Count!=0 || Mathf.Abs(duration-3608.45f)>.25f)
                throw new IOException("Abweichende Gesamtlänge der Musik: "+duration);

            foreach(bool tape in new[]{false,true})
            {
                var visited=new System.Collections.Generic.HashSet<string>();
                int station=0, side=0;
                for(int n=0;n<(tape?24:21);n++)
                {
                    if(!visited.Add(Werksprogramm.Records[station][side].file) ||
                       !tape && station==Werksprogramm.Tape)
                        throw new IOException("Ungültige Senderfolge bei Lied "+n);
                    var next=WorkshopReceiver.Following(station,side,true,tape);
                    if(next.station==station) throw new IOException("Senderwechsel ausgeblieben.");
                    station=next.station; side=next.side;
                }
                if(station!=0 || side!=0) throw new IOException("Senderfolge beginnt nicht erneut beim ersten Titel.");
                for(int channel=0;channel<Werksprogramm.Names.Length;channel++)
                {
                    int saved=WorkshopReceiver.SavedChannel(channel,tape,true);
                    if(saved!=(!tape && channel==Werksprogramm.Tape?0:channel))
                        throw new IOException("Gespeicherter Sender nicht wiederhergestellt.");
                    if(channel==Werksprogramm.Tape && !tape) continue;
                    var row=Werksprogramm.Records[channel];
                    for(int i=0;i<row.Length;i++)
                    {
                        var next=WorkshopReceiver.Following(channel,i,false,tape);
                        if(next.station!=channel || next.side!=(i+1)%row.Length)
                            throw new IOException("Ungültige Titelfolge auf "+Werksprogramm.Names[channel]);
                    }
                }
            }
            if(WorkshopReceiver.SavedChannel(-1,false,true)!=-1 || WorkshopReceiver.SavedChannel(-1,true,false)!=0 ||
               WorkshopReceiver.SavedChannel(99,true,true)!=0) throw new IOException("Gespeicherter Radiozustand fehlerhaft.");
            report.AppendLine("Musik im Windows-Spiel geprüft. 25 Stereo-Streams mit 44,1 kHz und "+duration.ToString("0.00",WorkshopCulture)+
                " Sekunden. Einzelne Sender, gespeicherte Frequenzen und Rundlauf mit 21 und 24 Titeln geprüft.");
        }

        IEnumerator EveningMusic(string folder,StringBuilder report,float top,bool pointer)
        {
            // Operate both frequencies using the real pad pointer on the 720p player.
            if(pointer) yield return PadClick(520,top+350);
            else TuneRadio(Werksprogramm.LoFi);
            yield return new WaitForSecondsRealtime(.52f);
            if(radio.Station!=Werksprogramm.LoFi || radio.Tracks!=6 || radio.Voice.clip.name!="Magnetband" ||
               !radio.Voice.isPlaying || radio.Voice.time<.05f || radio.Voice.time>1.5f)
                throw new IOException("Lo-Fi beginnt nicht mit Bernstein auf Band.");
            if(pointer) padCursor=new Vector2(1088,630);
            yield return GalleryFrame(folder,"04-LoFi.png",report);
            if(pointer) yield return PadClick(715,top+265);
            else radioShelf=radio.Station;
            if(radioShelf!=Werksprogramm.LoFi) throw new IOException("Lo-Fi-Titelliste blieb geschlossen.");
            if(pointer) padCursor=new Vector2(1088,630);
            yield return GalleryFrame(folder,"05-LoFi-Lieder.png",report);
            if(pointer) yield return PadClick(640,340);
            else { radio.PlaySong(radioShelf,2); radioShelf=-1; }
            yield return new WaitForSecondsRealtime(.43f);
            if(radioShelf!=-1 || radio.CurrentTitle!="Regen am Gießhof" || radio.Side!=2 ||
               !radio.Voice.isPlaying || radio.Voice.clip.name!="Dachrinne")
                throw new IOException("Dritter Titel aus der Lo-Fi-Liste fehlt.");
            if(pointer) yield return PadClick(869,top+265);
            else radio.NextSong();
            yield return new WaitForSecondsRealtime(.39f);
            if(radio.CurrentTitle!="Zwei Stück Zucker") throw new IOException("Nächster Titel auf Lo-Fi fehlt.");
            if(pointer) yield return PadClick(758,top+350);
            else TuneRadio(Werksprogramm.Jazz);
            yield return new WaitForSecondsRealtime(.51f);
            if(radio.Station!=Werksprogramm.Jazz || radio.Tracks!=6 || !radio.Voice.isPlaying ||
               radio.Voice.clip.name!="NachAcht" || radio.Voice.time<.05f || radio.Voice.time>1.5f)
                throw new IOException("Jazz beginnt nicht mit Bernstein nach acht.");
            if(pointer) padCursor=new Vector2(1088,630);
            yield return GalleryFrame(folder,"06-Jazz.png",report);
            if(pointer) yield return PadClick(715,top+265);
            else radioShelf=radio.Station;
            if(radioShelf!=Werksprogramm.Jazz) throw new IOException("Jazz-Titelliste blieb geschlossen.");
            if(pointer) padCursor=new Vector2(1088,630);
            yield return GalleryFrame(folder,"07-Jazz-Lieder.png",report);
            if(!eveningSleeve || eveningSleeve.width<256 || eveningSleeve.height!=eveningSleeve.width)
                throw new IOException("Spätschicht-Cover fehlt in der Titelliste.");
            // Browsing is pinned to the original station while the mix advances.
            radio.AllStations=true; radio.NextSong();
            if(radioShelf!=Werksprogramm.Jazz || radio.Station==radioShelf)
                throw new IOException("Senderwechsel hat die geöffnete Titelliste verstellt.");
            if(pointer) yield return PadClick(640,499);
            else {radio.PlaySong(radioShelf,5);radioShelf=-1;}
            radio.AllStations=false;
            yield return new WaitForSecondsRealtime(.47f);
            if(radioShelf!=-1 || radio.Side!=5 || !radio.Voice.isPlaying || radio.Voice.clip.name!="Fruehlicht")
                throw new IOException("Letzte Aufnahme im Jazzprogramm fehlt.");
            radio.Voice.time=radio.Voice.clip.length-2.27f;
            float until=Time.realtimeSinceStartup+3;
            while(radio.Side!=0 && Time.realtimeSinceStartup<until) yield return null;
            if(radio.Station!=Werksprogramm.Jazz || radio.Side!=0 || radio.Voice.clip.name!="NachAcht")
                throw new IOException("Jazzsender springt am Ende nicht zum ersten Stück.");
            yield return new WaitForSecondsRealtime(1.55f);
            TuneRadio(Werksprogramm.Tape);
            radio.PlaySong(Werksprogramm.Tape,0);
            if(radio.Station!=Werksprogramm.Jazz) throw new IOException("Kanal 108 vor Kassettenfund spielbar.");
            TuneRadio(Werksprogramm.LoFi);
            if(radio.CurrentTitle!="Zwei Stück Zucker") throw new IOException("Lo-Fi hat den letzten Titel vergessen.");
            if(pointer) yield return PadClick(715,top+265);
            else radioShelf=radio.Station;
            CloseRadio();
            if(page!=Page.Radio || radioShelf!=-1) throw new IOException("Zurück aus der Liste verließ das Radio.");
            report.AppendLine("Lo-Fi und Jazz ab Spielstart. Direktauswahl, Zurück, Titelspeicher, Senderwechsel bei geöffneter Liste und automatischer Neustart nach sechs Stücken bestanden. Menüeingaben über Pad "+pointer+".");
        }

        IEnumerator RadioFrames(string dir,StringBuilder report)
        {
            if(!playing || !visualCheck || !TemporaryRadio || !radio)
                throw new InvalidOperationException("Radioprüfung benötigt eine isolierte gerenderte Schicht.");
            CheckRecordings(report);
            var folder=Path.Combine(dir,"Werksradio"); Directory.CreateDirectory(folder);
            var body=rig.GetComponent<CharacterController>();
            var hand=rig.Eye.transform.Find("Werkzeughand").gameObject;
            var startPage=page; int channel=radio.Station; float level=radio.Volume;
            bool wasEnabled=body.enabled,wasShown=hand.activeSelf,closeup=galleryCloseup;
            var oldFeet=rig.transform.position; var oldBody=rig.transform.rotation;
            var oldHead=rig.Eye.transform.localPosition; var oldAim=rig.Eye.transform.localRotation;
            float oldFov=rig.Eye.fieldOfView;
            try
            {
                SetPage(Page.Game); radio.SetVolume(.48f); TuneRadio(0);
                body.enabled=false; hand.SetActive(false); galleryCloseup=true;
                rig.transform.position=WorkshopReceiver.Place+new Vector3(-.46f,.04f,2.05f);
                rig.Eye.transform.position=rig.transform.position+Vector3.up*1.49f;
                rig.Eye.transform.LookAt(WorkshopReceiver.Place+Vector3.up*1.08f); rig.Eye.fieldOfView=54;
                if(!RadioInReach(rig.transform.position)) throw new IOException("Der Empfänger ist außer Reichweite.");
                yield return GalleryFrame(folder,"01-Empfaenger.png",report);
                TuneRadio(Werksprogramm.LoFi);
                yield return GalleryFrame(folder,"08-LoFi-am-Wagen.png",report);
                TuneRadio(Werksprogramm.Jazz);
                yield return GalleryFrame(folder,"09-Jazz-am-Wagen.png",report);
                TuneRadio(0);
                galleryCloseup=false; OpenRadio();
                if(page!=Page.Radio) throw new IOException("Senderwahl blieb geschlossen.");
                var reportNames=new string[3];
                for(int i=0;i<reportNames.Length;i++)
                {
                    TuneRadio(i);
                    float deadline=Time.realtimeSinceStartup+6;
                    while(!(radio.Voice && radio.Voice.isPlaying && radio.Voice.time>.06f && radio.Voice.volume>.44f)
                          && Time.realtimeSinceStartup<deadline) yield return null;
                    var voice=radio.Voice;
                    if(!voice || !voice.clip || !voice.isPlaying || voice.loop || voice.clip.channels!=2 ||
                        voice.clip.length<100 || voice.volume<.44f || radio.Station!=i || voice.time<=.06f ||
                        (i>0 && voice.time>1.5f))
                        throw new IOException("Wiedergabeprüfung fehlgeschlagen für "+WorkshopReceiver.Names[i]);
                    reportNames[i]=voice.clip.name+" ("+voice.clip.length.ToString("0.0",WorkshopCulture)+" s)";
                    if(i==1) yield return GalleryFrame(folder,"02-Senderwahl.png",report);
                }
                radio.SetVolume(0); yield return null; yield return null;
                if(!radio.Silent || !radio.Voice.isPlaying) throw new IOException("Stummregler unterbricht die Sendung.");
                radio.SetVolume(.24f); yield return null; yield return null;
                if(!Mathf.Approximately(radio.Voice.volume,.24f)) throw new IOException("Lautstärke folgt dem Regler nicht.");
                TuneRadio(-1); yield return new WaitForSecondsRealtime(.55f);
                if(radio.Station!=-1 || !radio.Silent || !radio.Stopped) throw new IOException("Empfänger bleibt eingeschaltet.");
                TuneRadio(radio.LastStation); yield return new WaitForSecondsRealtime(.48f);
                if(radio.Station!=2 || !radio.Voice.isPlaying || radio.Voice.time>1.5f)
                    throw new IOException("Einschalten verstellt die Frequenz oder überspringt das Intro.");
                float top=CanTunePirate?86:111.5f;
                bool pointer=proofTarget && Screen.width==1280 && Screen.height==720;
                radio.Voice.time=27;
                yield return new WaitForSecondsRealtime(.16f);
                if(radio.Voice.time<20) throw new IOException("Ausgangsposition im Titel fehlt.");
                if(pointer) yield return PadClick(582,top+265);
                else radio.RestartSong();
                yield return new WaitForSecondsRealtime(.42f);
                if(!radio.Voice.isPlaying || radio.Side!=0 || radio.Station!=2 || radio.Voice.time>1.5f ||
                   radio.Voice.time<.05f || !Mathf.Approximately(radio.Voice.volume,.24f))
                    throw new IOException("Von vorn hat Titel, Sender oder Pegel verstellt.");
                if(TapeKnown || radio.Pirate) throw new IOException("Leeres Prüfprofil hat das Piratenband.");
                // Seek into the actual end of the streamed record. Let the mixer turn the
                // page and measure both buses during the equal-power fade.
                var previous=radio.Voice;
                previous.time=previous.clip.length-2.46f;
                float until=Time.realtimeSinceStartup+3.1f;
                while(radio.Side==0 && Time.realtimeSinceStartup<until) yield return null;
                if(radio.Side!=1 || radio.CurrentTitle!="Blau hinter Glas") throw new IOException("Kein automatischer Titelwechsel.");
                int overlap=0;
                while(previous.isPlaying && Time.realtimeSinceStartup<until)
                {
                    if(radio.Voice.isPlaying && previous.volume>.025f && radio.Voice.volume>.025f)
                    {
                        float power=previous.volume*previous.volume+radio.Voice.volume*radio.Voice.volume;
                        if(Mathf.Abs(power-.24f*.24f)>.003f) throw new IOException("Pegelsprung beim automatischen Titelwechsel.");
                        overlap++;
                    }
                    yield return null;
                }
                if(previous.isPlaying || overlap<2 || !radio.Voice.isPlaying) throw new IOException("Überblendung fehlt.");
                yield return EveningMusic(folder,report,top,pointer);
                radio.PlaySong(0,0);
                if(pointer) yield return PadClick(431,top+(CanTunePirate?512:461));
                else radio.AllStations=true;
                if(!radio.AllStations) throw new IOException("Senderfolge ließ sich nicht umstellen.");
                var heard=new System.Collections.Generic.HashSet<string>();
                for(int n=0;n<21;n++)
                {
                    if(pointer && n==0) yield return PadClick(868,top+265);
                    else radio.NextSong();
                    yield return new WaitForSecondsRealtime(.42f);
                    if(!radio.Voice.isPlaying || radio.Voice.clip.channels!=2 ||
                        radio.Voice.time<.04f || !heard.Add(radio.Voice.clip.name) || radio.Station==Werksprogramm.Tape)
                        throw new IOException("Doppelter oder falscher Radiosender bei "+n+" · "+radio.CurrentTitle);
                    if(n==0) yield return GalleryFrame(folder,"03-Durchlauf.png",report);
                }
                if(radio.Voice.clip.name!="Bernstein" || heard.Count!=21)
                    throw new IOException("Rundlauf endete an der falschen Stelle.");
                radio.AllStations=false;
                TuneRadio(0); TuneRadio(2); TuneRadio(1);
                yield return new WaitForSecondsRealtime(.45f);
                int streams=0;
                foreach(var src in radio.GetComponents<AudioSource>())
                    if(src.isPlaying && src.clip && src.clip.length>80) streams++;
                if(streams!=1 || !radio.Voice.isPlaying || radio.Station!=1 || radio.Voice.time>1.4f)
                    throw new IOException("Schneller Senderwechsel hinterlässt mehrere Musikspuren.");
                CloseRadio();
                if(page!=Page.Game) throw new IOException("Rückkehr vom Werksradio zum Abbau fehlgeschlagen.");
                report.AppendLine("Werksradio im Gießhof · "+string.Join(", ",reportNames)+
                    ". 21 Titel ohne Wiederholung, Kanal 108 noch gesperrt. "+overlap+
                    " Bilder mit gleichmäßiger Überblendung. Liedanfang, Von vorn, schneller Senderwechsel, Stumm und Aus bestätigt.");
            }
            finally
            {
                radio.SetVolume(level); TuneRadio(channel); SetPage(startPage);
                rig.transform.SetPositionAndRotation(oldFeet,oldBody);
                rig.Eye.transform.SetLocalPositionAndRotation(oldHead,oldAim); rig.Eye.fieldOfView=oldFov;
                body.enabled=wasEnabled; hand.SetActive(wasShown); galleryCloseup=closeup;
            }
        }
    }
}
