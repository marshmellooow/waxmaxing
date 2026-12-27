using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Texture2D loadingPrint;
        GUIStyle loadingHeading;
        string loadingTitle="Die Werkstatt öffnet", loadingDetail="Werkhalle aufbauen";
        int completedSteps, loadingSteps=4, loadGeneration;
        bool connectionStarting, profileFailed;
        double connectDeadline;
        float? sampledLoadClock;

        void LoadStep(string title,string detail,int done,int total)
        {
            loadingTitle=title; loadingDetail=detail;
            completedSteps=done; loadingSteps=total;
        }

        void ClaimWorkshop()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            if(lease==null) lease=new FileStream(savePath+".session",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            owner=true;
        }
        void ReleaseWorkshop()
        {
            owner=false;
            lease?.Dispose(); lease=null;
        }

        // Deserialisation and wax generation only use domain data. Unity objects stay on the main thread.
        static (WaxField field,Economy accounts,bool recovered,CompletionRun run) ReadOwnerWorld(string path,string id,int seed)
        {
            if(!File.Exists(path) && !File.Exists(path+".bak"))
                return (NewField(seed),new Economy(id,Stage,seed),false,CompletionRun.Begin());
            var saved=GameSave.Load(path);
            if(saved.Game.HostId!=id) throw new IOException("Dieser Spielstand gehört einem anderen Profil.");
            var world=WaxField.Restore(saved.World);
            // Keep a permanent copy in the original format, separate from the rolling .bak.
            if(Stage>=6 && saved.Game.LoadedSchema<8 && !File.Exists(path+".vor-goldschicht"))
                File.Copy(saved.FromBackup?path+".bak":path,path+".vor-goldschicht",false);
            if(Stage>=6 && saved.Game.LoadedSchema==8 && !File.Exists(path+".vor-fahrspur"))
                File.Copy(saved.FromBackup?path+".bak":path,path+".vor-fahrspur",false);
            if(Stage>=6 && saved.Game.LoadedSchema==9 && !File.Exists(path+".vor-tallicht"))
                File.Copy(saved.FromBackup?path+".bak":path,path+".vor-tallicht",false);
            if(Stage>=6 && saved.Game.LoadedSchema==10 && !File.Exists(path+".vor-fuhrpark"))
                File.Copy(saved.FromBackup?path+".bak":path,path+".vor-fuhrpark",false);
            if(Stage>=6) world=world.UpgradeClassicBasin(saved.Game.Pads);
            return (world,saved.Game,saved.FromBackup,CompletionRun.Load(saved));
        }
        void ApplyOwnerWorld((WaxField field,Economy accounts,bool recovered,CompletionRun run) data)
        {
            SetWorld(data.field,data.accounts);
            currentRun=data.run;
            if(data.recovered) Say("Schicht aus Sicherung geladen.");
        }
        async Task<bool> ReadWorkshopAsync(int attempt,string heading)
        {
            ClaimWorkshop();
            string path=savePath, id=net.LocalPlayerId;
            int seed=NewWorldSeed();
            bool fresh=!File.Exists(path) && !File.Exists(path+".bak");
            LoadStep(heading,Stage>=6 && fresh?"Dünen und Wachsadern gießen":"Wachsschichten und Fortschritt laden",1,4);
            var state=await Task.Run(()=>ReadOwnerWorld(path,id,seed));
            if(!this || attempt!=loadGeneration) return false;
            LoadStep(heading,state.field.Dunes?"Schatztruhen und Gießhof einsetzen":"Werkzeuge und Fundstellen einsetzen",2,4);
            await Task.Yield();
            if(!this || attempt!=loadGeneration) return false;
            ApplyOwnerWorld(state);
            return true;
        }
        void BeginNewSoloShift()
        {
            if(page==Page.Title) CreateQuarry(true);
        }

        // The title shortcut enters the new world. The manager creates the
        // same save but leaves it selected for a solo or a hosted game.
        async void CreateQuarry(bool startSolo)
        {
            if(Stage<6 || playing || networked || lease!=null || page!=(startSolo?Page.Title:Page.Quarries)) return;
            int previous=quarryNumber, attempt=++loadGeneration;
            try
            {
                ScanQuarries();
                int slot=NextQuarryNumber();
                if(slot<1) { OpenQuarries(); Say("Alle Spielstände sind belegt. Lösche zuerst ein Revier."); return; }
                string title=QuarryName(slot)+" anlegen";
                SetPage(Page.Loading);
                LoadStep(title,"Neuen Spielstand vorbereiten",0,3);
                SelectQuarry(slot);
                ClaimWorkshop();
                string path=savePath, id=net.LocalPlayerId;
                int seed=NewWorldSeed();
                await Task.Yield();
                if(!this || attempt!=loadGeneration) return;
                LoadStep(title,"Dünen und Wachsadern gießen",1,3);
                var world=await Task.Run(()=>
                {
                    var terrain=NewField(seed);
                    var book=new Economy(id,Stage,seed);
                    var run=CompletionRun.Begin();
                    GameSave.WriteEncoded(path,book.Encode(),seed,terrain.Capture(),run.Encode(),createOnly:true);
                    return (terrain,book,run);
                });
                if(!this || attempt!=loadGeneration) return;
                if(!startSolo)
                {
                    ReleaseWorkshop(); SetPage(Page.Title);
                    Say(QuarryName(slot)+" angelegt. Spiele allein oder lade andere ein.");
                    return;
                }
                LoadStep(title,"Spielstand angelegt",3,3);
                SetWorld(world.terrain,world.book);
                currentRun=world.run;
                Enter(); SaveConfirmed();
            }
            catch(Exception e)
            {
                if(!this || attempt!=loadGeneration) return;
                ReleaseWorkshop(); SelectQuarry(previous); SetPage(Page.Title);
                Debug.LogWarning("Revier anlegen: "+e.Message);
                Say("Kein neues Revier angelegt. Prüfe freien Speicherplatz und Schreibzugriff.");
            }
        }

        async void BeginSoloShift()
        {
            if(page!=Page.Title || playing) return;
            int attempt=++loadGeneration;
            SetPage(Page.Loading);
            LoadStep("Deine Schicht beginnt","Spielstand öffnen",0,4);
            try
            {
                await Task.Yield();
                if(!this || attempt!=loadGeneration || !await ReadWorkshopAsync(attempt,"Deine Schicht beginnt")) return;
                LoadStep("Deine Schicht beginnt","Arbeitsplatz bereit",4,4);
                await Task.Yield();
                if(this && attempt==loadGeneration) Enter();
            }
            catch(Exception e)
            {
                if(!this || attempt!=loadGeneration) return;
                ReleaseWorkshop(); SetPage(Page.Title); Say("Schicht konnte nicht geöffnet werden. "+e.Message);
            }
        }
        void DrawLoading()
        {
            if(!loadingPrint) loadingPrint=Resources.Load<Texture2D>(Stage>=6?WaxSurface.BasinPrint:"WaxPrint/Schichtwechsel");
            if(loadingPrint) GUI.DrawTexture(new Rect(0,0,canvasW,canvasH),loadingPrint,ScaleMode.ScaleAndCrop);
            float x=Mathf.Clamp(canvasW*.045f,34,90), y=canvasH-244;
            if(wordmark) GUI.DrawTexture(new Rect(x,32,282,100),wordmark,ScaleMode.ScaleToFit);
            WaxInterface.Panel(new Rect(x,y,439,192),true);
            float now=sampledLoadClock??Time.unscaledTime;
            var die=new Rect(x+22,y+28,43,43);
            float cycle=Mathf.Repeat(now,1.2f)/1.2f;
            bool still=StillWax;
            var matrix=GUI.matrix;
            if(!still) WaxInterface.RotateAbout(die.center,14*Mathf.Sin(cycle*Mathf.PI*2));
            WaxInterface.Seal(die,"gear");
            GUI.matrix=matrix;
            if(loadingHeading==null) loadingHeading=new GUIStyle(heading);
            const float titleWidth=339;
            loadingHeading.fontSize=heading.fontSize;
            var title=new GUIContent(loadingTitle);
            float measured=loadingHeading.CalcSize(title).x;
            if(measured>titleWidth) loadingHeading.fontSize=Mathf.FloorToInt(heading.fontSize*(titleWidth-1)/measured);
            Write(x+79,y+25,titleWidth,54,loadingTitle,loadingHeading);
            WaxInterface.Rule(new Rect(x+24,y+84,390,2));
            Write(x+24,y+96,371,32,loadingDetail,text);
            if(profileFailed)
            {
                if(Button(x+24,y+139,190,39,"Erneut versuchen",true)) profileFailed=false;
                if(Button(x+227,y+139,190,39,"Spiel beenden")) Application.Quit(1);
                return;
            }
            var channel=new Rect(x+23,y+151,393,22);
            float fraction=Mathf.Clamp01((float)completedSteps/loadingSteps);
            WaxInterface.Meter(channel,fraction,now,still);
            // The brass lip stays at the confirmed fill level while the next drop gathers.
            float spout=Mathf.Lerp(channel.x+10,channel.xMax-10,fraction);
            CastFace(new Rect(spout-10,y+130,17,4),BronzeRim,2);
            CastFace(new Rect(spout-3,y+131,6,7),BronzeRim,1);
            CastFace(new Rect(spout-8,y+130,12,1),HotCore,1);
            if(!still)
            {
                var surface=new Vector2(spout,channel.y+5);
                WaxInterface.PourDrop(surface,11,cycle/.78f);
                float ripple=Mathf.InverseLerp(.76f,1,cycle);
                if(ripple>0 && ripple<1)
                {
                    float half=Mathf.Sin(ripple*Mathf.PI)*8;
                    CastFace(new Rect(spout-half,surface.y,half*2,2),HotCore,1);
                }
            }
            if(page==Page.Connecting && Button(x,y+200,156,39,"Abbrechen"))
            { EndSession(); SetPage(Page.Lobby); }
        }
    }
}
