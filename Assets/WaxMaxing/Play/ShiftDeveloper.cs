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
        static readonly UpgradeId[] TestTools={UpgradeId.Scraper,UpgradeId.Shovel,UpgradeId.Lighter,UpgradeId.HotTool,UpgradeId.Flame};
        bool developerTest;
        int testTool;
        Page developerReturn;
        DigSiteView rehearsalView;
        Vector3 rehearsalOrigin;
        Quaternion rehearsalFacing;
        float rehearsalFov;
        bool viewingTanks;
        string DeveloperSavePath=>savePath+".probe";
        bool CanUseDeveloper=>Stage>=6 && !trial && playing && owner && !networked && economy!=null && economy.OnlineCount==1;

        void OpenDeveloper()
        {
            if(!CanUseDeveloper) return;
            developerReturn=page;
            testTool=Mathf.Clamp(selected-1,0,TestTools.Length-1);
            SetPage(Page.Developer);
        }

        async void StartDeveloperTest()
        {
            if(!CanUseDeveloper || developerTest || page!=Page.Developer || !Save()) return;
            string path=DeveloperSavePath,id=net.LocalPlayerId;
            int attempt=++loadGeneration;
            LoadStep("Deine Testschicht","Werkzeugbank vorbereiten",0,1);
            SetPage(Page.Loading);
            try
            {
                if(File.Exists(path) || File.Exists(path+".bak"))
                {
                    int seed=field.Seed;
                    var state=await Task.Run(()=>ReadOwnerWorld(path,id,seed));
                    if(!this || attempt!=loadGeneration) return;
                    developerTest=true;
                    ResetForge();
                    ApplyOwnerWorld(state);
                    currentRun=currentRun.AsPractice();
                    rig.ResetToDeck();
                    sequence=economy.Get(id).LastAction;
                    Equip(economy.Get(id).ToolTier);
                }
                else
                {
                    var original=currentRun;
                    currentRun=currentRun.AsPractice();
                    developerTest=true;
                    if(Save()) ResetForge();
                    else { developerTest=false; currentRun=original; }
                }
            }
            catch(Exception e) { Say("Testschicht konnte nicht geöffnet werden. "+e.Message); }
            if(developerTest) BeginTimesheet();
            if(this && attempt==loadGeneration) SetPage(Page.Developer);
        }

        // Only the terrain renderer and camera are borrowed. Neither the live economy
        // nor the original field, save target, votes or achievement flags are replaced.
        async void OpenFinalePreview()
        {
            if(!CanUseDeveloper || page!=Page.Developer || rehearsalView) return;
            int attempt=++loadGeneration;
            LoadStep("Generalprobe","Startplatz und Bergungsschiff vorbereiten",0,1);
            SetPage(Page.Loading);
            try
            {
                int seed=field.Seed;
                var preview=await Task.Run(()=>DigSite.FinaleRehearsal(seed));
                if(!this || attempt!=loadGeneration) return;
                rehearsalOrigin=rig.transform.position;
                rehearsalFacing=rig.transform.rotation;
                rehearsalFov=rig.Eye.fieldOfView;
                rehearsalView=new GameObject("Generalprobe").AddComponent<DigSiteView>();
                rig.GetComponent<CharacterController>().enabled=false;
                digView.gameObject.SetActive(false);
                motorYard?.Visible(false);
                if(garden) garden.gameObject.SetActive(false);
                surface.Bind(preview);
                rehearsalView.Bind(site,new DigSite(preview,Stage));
                rehearsalView.Refresh(_=>true,true);
                rehearsalView.BeginLaunch();
                rig.Overview(true);
                SetRehearsalCamera(false);
                noticeUntil=0;
                SetPage(Page.FinalePreview);
            }
            catch(Exception e)
            {
                if(!this || attempt!=loadGeneration) return;
                if(rehearsalView) CloseFinalePreview();
                else SetPage(Page.Developer);
                Say("Generalprobe konnte nicht starten. "+e.Message);
            }
        }

        void SetRehearsalCamera(bool tanks)
        {
            viewingTanks=tanks;
            var eye=rig.Eye;
            if(tanks)
            {
                rehearsalView.PumpCamera(.53f,out var from,out var target);
                eye.fieldOfView=68;
                eye.transform.position=from;
                eye.transform.LookAt(target);
                eye.transform.Rotate(5.5f,0,0);
                return;
            }
            eye.fieldOfView=69;
            var origin=rehearsalView.LandingOrigin;
            eye.transform.position=origin+new Vector3(7.85f,-2.36f,5.25f);
            eye.transform.LookAt(origin+new Vector3(10,-10.65f,3));
            eye.transform.Rotate(11,0,0);
        }

        void PlayFinalePreview()
        {
            if(!rehearsalView || (page!=Page.FinalePreview && page!=Page.Finished)) return;
            if(localDouble) { localDouble.gameObject.SetActive(false); Destroy(localDouble.gameObject); }
            rig.Eye.fieldOfView=74;
            SetPage(Page.FinalePreview);
            StartFinalePresentation();
        }

        void CloseFinalePreview()
        {
            if(!rehearsalView) return;
            if(localDouble) { localDouble.gameObject.SetActive(false); Destroy(localDouble.gameObject); localDouble=null; }
            rehearsalView.EndLaunch();
            rehearsalView.gameObject.SetActive(false);
            Destroy(rehearsalView.gameObject);
            rehearsalView=null;
            surface.Bind(field);
            digView.gameObject.SetActive(true);
            motorYard?.Visible(true);
            if(garden) garden.gameObject.SetActive(true);
            rig.transform.SetPositionAndRotation(rehearsalOrigin,rehearsalFacing);
            rig.Eye.fieldOfView=rehearsalFov;
            rig.Overview(false);
            rig.GetComponent<CharacterController>().enabled=true;
            SetPage(Page.Developer);
        }

        void DrawFinalePreview()
        {
            if(page==Page.Finished) { FinishedMenu(); return; }
            float x=(canvasW-564)*.5f,y=canvasH-167;
            WaxInterface.Panel(new Rect(x,y,564,137),true);
            WaxInterface.Seal(new Rect(x+20,y+16,42,42),"flag");
            Write(x+76,y+13,302,29,viewingTanks?"Wachstanks":"Startplatz freigelegt",hudTitle);
            if(IconKey(new Rect(x+381,y+10,163,36),viewingTanks?Sign.Rocket:Sign.Drop,viewingTanks?"Schiff":"Wachstanks"))
                SetRehearsalCamera(!viewingTanks);
            Write(x+76,y+39,468,24,"Generalprobe ohne Speichern",small);
            if(Button(x+20,y+74,213,44,"Zurück   ·   Esc")) { CloseFinalePreview(); return; }
            if(MenuButton(x+244,y+74,300,44,"Schiff starten   ·   "+ActionHint("Ready"),"play",true))
                PlayFinalePreview();
        }

        void DrawDeveloper()
        {
            const float width=630;
            float height=developerTest?612:374;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            WaxInterface.Seal(new Rect(x+24,y+24,49,49),"tool");
            Write(x+85,y+18,490,49,"Entwicklerwerkbank",heading);
            Write(x+85,y+61,500,24,"LOKALE TESTSCHICHT   /   "+QuarryName(quarryNumber).ToUpperInvariant(),caption);
            WaxInterface.Rule(new Rect(x+24,y+100,width-48,2));
            float row=y+height-86;
            WaxInterface.Rule(new Rect(x+25,row,width-50,1));
            Write(x+26,row+11,317,26,"Raumschiff startklar",hudTitle);
            Write(x+26,row+37,321,25,"Ohne Speichern oder Auszeichnungen",small);
            if(MenuButton(x+350,row+14,254,48,"Finale proben","flag",true))
            { OpenFinalePreview(); return; }
            if(!developerTest)
            {
                bool exists=File.Exists(DeveloperSavePath) || File.Exists(DeveloperSavePath+".bak");
                Write(x+26,y+115,width-52,36,exists?"Deine Testschicht für dieses Revier ist gespeichert.":"Du startest mit dem Fortschritt deines aktuellen Reviers.",text);
                Write(x+26,y+158,width-52,38,"Testgeld, Werkzeuge und Abbau landen in einem eigenen Spielstand.",small);
                if(Button(x+25,y+219,135,47,"Zurück")) SetPage(developerReturn);
                if(MenuButton(x+174,y+219,430,47,exists?"Testschicht fortsetzen":"Testschicht anlegen","play",true))
                    StartDeveloperTest();
                return;
            }
            var account=economy.Get(net.LocalPlayerId);
            Write(x+26,y+109,280,29,"Meine Münzen  ·  "+Money(account.Money),text);
            Write(x+314,y+109,289,29,"Werkstatt  ·  "+Money(economy.WorkshopMoney),text);
            if(Button(x+26,y+148,167,40,"+100 Münzen")) economy.FundTestPurse(false,100);
            if(Button(x+203,y+148,174,40,"+10.000 Münzen")) economy.FundTestPurse(false,10000);
            if(Button(x+387,y+148,216,40,"+1.000 Werkstatt")) economy.FundTestPurse(true,1000);
            WaxInterface.Rule(new Rect(x+25,y+204,width-50,1));
            Write(x+26,y+215,438,27,"Werkzeug samt Vorstufen und Forschung ausgeben",small);
            if(Button(x+26,y+247,48,41,"‹")) testTool=(testTool+TestTools.Length-1)%TestTools.Length;
            Write(x+80,y+246,216,41,ToolNames[testTool+1],quiet);
            if(Button(x+301,y+247,48,41,"›")) testTool=(testTool+1)%TestTools.Length;
            if(Button(x+362,y+246,241,43,"In die Hand nehmen",true) && economy.IssueTestTool(TestTools[testTool]))
                Equip(testTool+1);
            Write(x+26,y+297,width-52,27,"In der Hand  ·  "+ToolNames[selected]+"     /     Tasche  ·  "+Wu(account.Inventory)+" von "+Wu(account.Capacity)+" WU",small);
            if(Button(x+26,y+329,323,40,"Rucksack mit Einstiegswachs füllen"))
                economy.CreditWax(account.Id,0,economy.Free(account.Id));
            if(GoldEnabled && Button(x+362,y+329,241,40,"Fuhrpark testen",true) && economy.IssueTestFleet())
            {
                if(Save()) OpenGarage();
                return;
            }
            Write(x+26,y+380,width-52,25,"Funddose  ·  "+(economy.Pocket(account.Id)==PocketWax.Empty?"leer":PocketNames[(int)economy.Pocket(account.Id)]),small);
            for(int i=1;i<=3;i++)
                if(Button(x+26+(i-1)*195,y+411,187,38,PocketNames[i])) economy.IssueTestPastille((PocketWax)i);
            if(Button(x+26,y+466,243,44,"Zur normalen Schicht"))
            {
                EndSession();
                if(!playing) BeginSoloShift();
            }
            if(MenuButton(x+279,y+466,324,44,"Ausprobieren","play",true)) SetPage(Page.Game);
        }
    }
}
