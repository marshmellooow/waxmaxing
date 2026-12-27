using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const float QuarryPitch=61;
        readonly Dictionary<int,DateTime> quarrySaves=new Dictionary<int,DateTime>();
        readonly List<int> quarryRows=new List<int>();
        // At most seven keys intersect the 336-unit view, including both partial rows.
        readonly (int slot,string text)[] quarryLabels=new (int,string)[7];
        readonly HashSet<int> testSlots=new HashSet<int>();
        int quarryNumber=1,nextQuarry,mouseQuarryRow,padQuarryRow;
        Vector2 quarryScroll;
        QuarryRemoval removal;

        static string QuarryName(int number) { return "Revier "+number.ToString("00",CultureInfo.InvariantCulture); }
        string QuarryDate(int number) => quarrySaves[number].ToLocalTime().ToString("dd.MM.yyyy   ·   HH:mm",CultureInfo.InvariantCulture);

        string QuarryPath(int number)
        {
            if(number==1) return Path.Combine(profile,"Werkstatt.wax");
            return Path.Combine(profile,"Reviere",number.ToString(CultureInfo.InvariantCulture)+".wax");
        }
        void SelectQuarry(int number)
        {
            quarryNumber=number;
            savePath=QuarryPath(number);
        }
        void ScanQuarries()
        {
            quarrySaves.Clear(); testSlots.Clear();
            quarryRows.Clear(); nextQuarry=0;
            Array.Clear(quarryLabels,0,quarryLabels.Length);
            mouseQuarryRow=padQuarryRow=-1;
            try { ReadQuarryFiles(); }
            catch { quarrySaves.Clear(); testSlots.Clear(); throw; }
            quarryRows.AddRange(quarrySaves.Keys);
            quarryRows.Sort();
        }
        void ReadQuarryFiles()
        {
            string original=QuarryPath(1);
            if(File.Exists(original+".probe") || File.Exists(original+".probe.bak")) testSlots.Add(1);
            if(File.Exists(original) || File.Exists(original+".bak"))
                quarrySaves[1]=File.GetLastWriteTimeUtc(File.Exists(original)?original:original+".bak");
            string folder=Path.Combine(profile,"Reviere");
            if(!Directory.Exists(folder)) return;
            foreach(var entry in new DirectoryInfo(folder).EnumerateFiles("*.wax*"))
            {
                string file=entry.Name;
                if(file.EndsWith(".bak",StringComparison.OrdinalIgnoreCase)) file=Path.GetFileNameWithoutExtension(file);
                bool probe=file.EndsWith(".probe",StringComparison.OrdinalIgnoreCase);
                if(probe) file=Path.GetFileNameWithoutExtension(file);
                if(!file.EndsWith(".wax",StringComparison.Ordinal)) continue;
                string stem=Path.GetFileNameWithoutExtension(file);
                if(!int.TryParse(stem,NumberStyles.None,CultureInfo.InvariantCulture,out int number) ||
                    number<2 || stem!=number.ToString(CultureInfo.InvariantCulture)) continue;
                if(probe) { testSlots.Add(number); continue; }
                // NTFS directory entries can lag writes through another hard link.
                // A vanished file can retain its old timestamp even after Refresh.
                entry.Refresh();
                var date=entry.LastWriteTimeUtc;
                if(!entry.Exists) date=File.GetLastWriteTimeUtc(entry.FullName);
                if(!quarrySaves.TryGetValue(number,out var prior) || date>prior) quarrySaves[number]=date;
            }
        }
        bool TryScanQuarries()
        {
            try { ScanQuarries(); return true; }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Revierliste: "+e.Message);
                Say("Die Spielstände sind gerade nicht lesbar. Prüfe den Zugriff auf den Spielordner.");
                return false;
            }
        }
        void RestoreQuarrySelection() { if(TryScanQuarries()) SelectLatestQuarry(); }
        void SelectLatestQuarry()
        {
            if(quarrySaves.Count==0)
            {
                SelectQuarry(Math.Max(1,NextQuarryNumber()));
                return;
            }
            int latest=quarryRows[0];
            foreach(int slot in quarryRows)
                if(quarrySaves[slot]>=quarrySaves[latest]) latest=slot;
            SelectQuarry(latest);
        }
        void OpenQuarries()
        {
            if(playing || lease!=null || networked) return;
            ClearFolio();
            if(!TryScanQuarries()) { SetPage(Page.Title); return; }
            if(!quarrySaves.ContainsKey(quarryNumber)) SelectLatestQuarry();
            int row=quarryRows.BinarySearch(quarryNumber);
            quarryScroll=new Vector2(0,Mathf.Max(0,row-4)*QuarryPitch);
            SetPage(Page.Quarries);
            SelectFolio(quarryNumber);
        }
        int NextQuarryNumber()
        {
            if(nextQuarry!=0) return nextQuarry;
            int next=1;
            while(quarrySaves.ContainsKey(next) || testSlots.Contains(next))
            {
                if(next==int.MaxValue) return nextQuarry=-1;
                next++;
            }
            return nextQuarry=next;
        }

        void AskToRemoveQuarry()
        {
            if(playing || page!=Page.Quarries || lease!=null || networked || sketch?.Snapshot==null ||
                sketch.Number!=browsing || !quarrySaves.ContainsKey(browsing)) return;
            try { sketch.Snapshot.CheckSnapshot(); removal=sketch.Snapshot; }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            { OpenQuarries(); Say("Das Revier wurde geändert oder ist geschützt. Die Liste wurde aktualisiert."); }
        }

        void RemoveQuarry()
        {
            var request=removal;
            removal=null;
            if(request==null || playing || networked || lease!=null || page!=Page.Quarries ||
                request.Slot!=browsing || !quarrySaves.ContainsKey(browsing)) return;
            try
            {
                request.Confirm();
                Say(QuarryName(request.Slot)+" gelöscht.");
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Revier löschen: "+e.Message);
                Say("Löschen nicht möglich. Das Revier ist geöffnet, geschützt oder wurde geändert.");
            }
            OpenQuarries();
        }

        void DrawRemoval(float x,float y)
        {
            var number=removal.Slot;
            Glyph(x+31,y+33,44,Sign.Warning,Gold);
            Write(x+96,y+18,798,50,QuarryName(number)+" löschen?",heading);
            Write(x+98,y+63,780,27,"Zuletzt gespeichert   "+QuarryDate(number),small);
            WaxInterface.Rule(new Rect(x+29,y+99,878,2));
            DrawFolio(x+31,y+118);
            float left=x+505;
            Write(left,y+138,391,37,"Das wird dauerhaft gelöscht",hudTitle);
            Write(left,y+191,393,31,"Welt und Fortschritt aller Mitspieler",text);
            Write(left,y+227,393,31,"Sicherungen dieses Reviers",text);
            if(testSlots.Contains(number)) Write(left,y+263,393,31,"Zugehörige F8-Testschicht",text);
            WaxInterface.Rule(new Rect(left,y+320,386,2));
            Write(left,y+345,385,29,"Dein Profil und alle anderen Reviere",small);
            Write(left,y+369,385,29,"bleiben erhalten.",small);
            if(number==quarryNumber)
                Write(left,y+434,389,39,quarrySaves.Count>1?"Danach wird das letzte Revier ausgewählt.":
                    "Das ist dein letzter Spielstand.",caption);
            WaxInterface.Rule(new Rect(x+29,y+515,878,2));
            if(Button(x+31,y+533,280,46,"Abbrechen",true)) { removal=null; return; }
            if(IconKey(new Rect(x+624,y+533,281,46),Sign.Erase,"Endgültig löschen")) RemoveQuarry();
        }

        static Rect QuarryKey(int row) => new Rect(4,row*QuarryPitch,383,51);

        (int slot,string text) QuarryLabel(int row)
        {
            int slot=quarryRows[row];
            ref var label=ref quarryLabels[row%quarryLabels.Length];
            if(label.slot!=slot) label=(slot,QuarryName(slot)+"      "+QuarryDate(slot));
            return label;
        }

        static (int first,int end) VisibleQuarryRows(float top,float height,int count)
        {
            int first=Mathf.FloorToInt(top/QuarryPitch);
            if(QuarryKey(first).yMax<=top) first++;
            return (first,Mathf.Min(count,Mathf.CeilToInt((top+height)/QuarryPitch)));
        }

        void DrawQuarryRows(Rect area)
        {
            bool inside=area.Contains(PadPointer.Position);
            // Read the press before the scroll view clips screen-space pad events.
            var input=PadPointer.Current;
            bool mouse=ReferenceEquals(input,Event.current);
            bool down=input.type==EventType.MouseDown && (!mouse || GUIUtility.hotControl==0);
            BeginLedgerScroll(area,Mathf.Max(1,quarryRows.Count)*QuarryPitch,ref quarryScroll);
            if(quarryRows.Count==0) Write(7,7,387,42,"Hier erscheinen deine Spielstände.",text);

            // One control for the list. Keep the original hit rectangle until release,
            // even when the row scrolls out of view or the other device takes over.
            ref int pressed=ref (mouse ? ref mouseQuarryRow : ref padQuarryRow);
            if(down)
                pressed=inside?Mathf.FloorToInt(PadPointer.Position.y/QuarryPitch):-1;
            bool valid=pressed>=0 && pressed<quarryRows.Count;
            var key=valid?QuarryKey(pressed):default;
            bool clicked=PadPointer.Button(key) && valid && inside;
            if(clicked) { KeySoundAt(key,true); SelectFolio(quarryRows[pressed]); }

            if(Event.current.type==EventType.Repaint)
            {
                var (first,end)=VisibleQuarryRows(quarryScroll.y,area.height,quarryRows.Count);
                bool still=StillWax;
                for(int i=first;i<end;i++)
                {
                    var r=QuarryKey(i);
                    var (slot,label)=QuarryLabel(i);
                    bool current=slot==browsing;
                    WaxInterface.ButtonFace(r,label,current,current?press:quiet,still,control:-slot,inside:inside);
                    if(inside && !clicked) KeySoundAt(r,false);
                }
            }
            GUI.EndScrollView(); PadPointer.EndGroup();
        }

        void DrawQuarries()
        {
            float x=(canvasW-936)*.5f,y=(canvasH-604)*.5f;
            WaxInterface.Panel(new Rect(x,y,936,604),true);
            if(removal!=null) { DrawRemoval(x,y); return; }
            WaxInterface.Seal(new Rect(x+24,y+25,58,58),"mark");
            Write(x+98,y+18,575,48,"Deine Reviere",heading);
            Write(x+99,y+62,560,29,"Jedes Revier ist ein eigener Spielstand für Solo und Koop.",small);
            WaxInterface.Rule(new Rect(x+29,y+99,878,2));
            LedgerStyles();
            Write(x+34,y+121,389,24,"REVIER    /    ZULETZT GESPEICHERT",caption);
            DrawQuarryRows(new Rect(x+27,y+158,414,336));
            DrawFolio(x+464,y+118);
            WaxInterface.Rule(new Rect(x+29,y+515,878,2));
            if(Button(x+31,y+533,157,46,"Zurück")) { SetPage(Page.Title); return; }
            bool available=sketch!=null && sketch.Error==null && previewMap;
            int next=NextQuarryNumber();
            if(next<1) Write(x+201,y+533,248,46,"Alle Plätze belegt",quiet);
            else if(IconKey(new Rect(x+201,y+533,248,46),Sign.Plus,"Neues Revier · "+next.ToString("00"),quarrySaves.Count==0))
            { CreateQuarry(false); return; }
            if(available)
            {
                if(Button(x+464,y+533,441,46,QuarryName(browsing)+" auswählen",true))
                { SelectQuarry(browsing); SetPage(Page.Title); }
            }
            else if(sketch!=null && sketch.Error!=null)
            {
                if(Button(x+464,y+533,441,46,"Erneut lesen"))
                { int retry=browsing; ClearFolio(); SelectFolio(retry); }
            }
            else Write(x+464,y+533,441,46,quarrySaves.Count==0?"Das erste Tal wartet auf dich.":"Karte wird vorbereitet …",quiet);
            // A completed preview must not shift the controls already under a press.
            float extra=browsing>=100000?52:0;
            if(sketch?.Snapshot!=null && IconKey(new Rect(x+660-extra,y+28,245+extra,46),Sign.Erase,QuarryName(browsing)+" löschen"))
                AskToRemoveQuarry();
        }
    }
}
