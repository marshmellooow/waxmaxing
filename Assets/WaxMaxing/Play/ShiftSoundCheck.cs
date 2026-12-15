using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator FoleyFrames(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && TemporaryRadio && AudioListener.volume==0,
                "Klangprüfung braucht einen stummen, isolierten Spieler");
            yield return StartQuarryCheck();
            surface.Flush();
            yield return sound.CheckFoley(report);
            var point=rig.Eye.transform.position+rig.Eye.transform.forward*1.1f;
            for(int i=0;i<16;i++)
            {
                surface.FeedbackAt(point.x,point.y,point.z,i%4,i%6,local:false);
                surface.FeedbackAt(point.x,point.y,point.z,0,1,local:true);
            }
            var emitters=surface.GetComponent<WaxContactEffects>().GetComponentsInChildren<AudioSource>();
            int near=emitters.Count(s=>s.clip && s.priority==84);
            int distant=emitters.Count(s=>s.clip && s.priority==170);
            VerifyShift(near==4 && distant>=1 && distant<=6 && emitters.Length==10,
                "Getrennte Stimmen für eigene und fremde Schnitte");
            report.AppendLine("Gleichzeitige Kontakte im Koop. Eigene Stimmen "+near+", fremde Stimmen "+distant+".");
            SetPage(Page.Settings);settingsTab=1;settingsScroll=Vector2.zero;
            VerifyShift(!ShiftPrefs.HasKey(WorkshopAudio.FeedbackKey),"Kein Eintrag durch Abspielen");
            float fx=surface.EffectsVolume, music=radio.Volume;
            yield return GalleryFrame(dir,"01-Ton.png",report);
            yield return PadClick(596,414);
            VerifyShift(WorkshopAudio.Feedback==0 && surface.EffectsVolume==fx && radio.Volume==music,
                "Menüregler getrennt von Werkzeugen und Musik");
            sound.CheckHintMute();
            yield return PadClick(737,414);
            VerifyShift(Mathf.Abs(WorkshopAudio.Feedback-.5f)<.015f && surface.EffectsVolume==fx && radio.Volume==music,
                "Menüregler per Controller");
            ShiftPrefs.DeleteKey(WorkshopAudio.FeedbackKey);
            SetPage(Page.Game); gamepad.Clear();
            report.AppendLine("Menüs und Hinweise getrennt auf 0 % und 50 % geregelt. Werkzeuge und Musik blieben unverändert.");
            yield return RadioFrames(dir,report);
            VerifyShift(AudioListener.volume==0 && !ShiftPrefs.HasKey(WorkshopAudio.FeedbackKey) &&
                !ShiftPrefs.HasKey("audio.music"),"Stummer Durchlauf ohne gespeicherte Lautstärke");
            EndSession();
        }
    }

    public sealed partial class WorkshopAudio
    {
        static void CheckSound(bool ok,string message)
        {
            if(!ok || AudioListener.volume!=0) throw new InvalidOperationException(message);
        }

        internal IEnumerator CheckFoley(StringBuilder report)
        {
            CheckSound(stock.Count>=141 && machine && machine.loop && machine.clip==stock["machine"],
                "Werkklang und Ofen");
            CheckSound(Mathf.Abs(stock["button"].length-.175f)<.004f &&
                Mathf.Abs(stock["bloom"].length-.74f)<.004f,
                "Kurzer Menüklick und leiser Belohnungsklang");
            var anthemClip=stock["sunrise"];
            CheckSound(anthemClip.channels==2 && anthemClip.samples==stock["lift"].samples &&
                Mathf.Abs(anthemClip.length-9.78f)<.001f,"Abspannmusik und Triebwerk laufen synchron");
            report.AppendLine("Kurzer Menüklick, leise Belohnung und 9,78 Sekunden synchronisierte Startmusik geprüft.");
            foreach(var pair in stock)
            {
                var clip=pair.Value;
                CheckSound(clip && clip.frequency==32000 && clip.length>.08f &&
                    clip.loadState!=AudioDataLoadState.Failed,"Werkklang "+pair.Key);
            }
            for(int i=0;i<6;i++) for(int j=0;j<6;j++)
            {
                var clip=Resources.Load<AudioClip>("Abbau/Wachskontakt "+i+"-"+j);
                CheckSound(clip && clip.channels==1 && clip.length>.13f,"Werkzeug "+i+" Bewegung "+j);
            }
            foreach(string name in new[]{"full","hard","button","hover","mulde","ready","chain","die","gear","ritzen"})
            {
                CheckSound(takes.TryGetValue(name,out var bank),"Varianten "+name);
                var a=bank.Next(); var b=bank.Next(); var c=bank.Next();
                CheckSound(a!=b && b!=c && a!=c,"Drei verschiedene Aufnahmen "+name);
            }
            foreach(var src in foley) { src.Stop(); src.clip=null; }
            Array.Clear(busyUntil,0,busyUntil.Length);
            for(int j=0;j<24;j++) Cue("full");
            CheckSound(foley.Count(s=>s.clip)==1,"Nur eine Warnung bei gedrückter Taste");
            CutSucceeded();
            Cue("full");
            CheckSound(foley.Count(s=>s.clip)==2 && foley[HintStart].clip!=foley[HintStart+1].clip,
                "Neuer Versuch nach erfolgreichem Schnitt");
            KeySound(true);
            for(int j=0;j<20;j++) KeySound(false);
            CheckSound(foley.Count(s=>s.clip)==3,"Kein Hover direkt nach einem Klick");
            Cue("coin");var first=coins.clip;
            for(int j=0;j<40;j++) Cue("coin");
            CheckSound(first && coins.clip==first,"Münzen als Gruppe");
            Cue("upgrade");Cue("upgrade");Cue("study");Cue("order");
            var owned=foley[RewardStart].clip;
            CheckSound(owned==stock["upgrade"] && !PlayStock("cup",bus:Bus.Reward) &&
                foley[RewardStart].clip==owned,"Belegten Klang nicht abschneiden");
            Cue("aufstieg"); Cue("fundsignal");
            CheckSound(foley[MilestoneVoice].clip==stock["aufstieg"] && foley[MilestoneVoice].isPlaying &&
                stock["fundsignal"] && foley[RewardStart].clip==owned,"Stufenklang hat eine eigene Stimme");
            DriveMotor(0,.84f,.72f);
            Pour(true,.55f,true);
            yield return new WaitForSecondsRealtime(.32f);
            CheckSound(traction.isPlaying && shaving.isPlaying && liquidSource.isPlaying &&
                liquidSource.clip==stock["wachsstrom"] && liquidSource.volume>0,"Mischen bei stummem Listener");
            Pour(true,.81f,false);
            CheckSound(liquidSource.clip==stock["metallstrom"] && liquidSource.isPlaying,"Fließender Wechsel der Schmelze");
            EndPour();DriveMotor(-1,0,0);
            yield return new WaitForSecondsRealtime(.6f);
            CheckSound(!liquidSource.isPlaying && !traction.isPlaying && !shaving.isPlaying,"Auslauf der Schleifen");
            report.AppendLine(stock.Count+" Werkklänge, 36 Werkzeugkontakte, Variationen, Warnpause, Kasse, Stimmenlimit, Guss und Fahrt geprüft.");
        }

        internal void CheckHintMute()
        {
            Cue("hard"); Cue("fan"); MixSoundscape();
            CheckSound(foley.Skip(HintStart).All(s=>s.volume==0) && coins.volume==0 &&
                foley.Take(HintStart).Any(s=>s.clip && s.volume>0),"Getrennter Kanal für Hinweise");
        }
    }
}
