using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        UpgradeId planChoice;
        bool returnToExtraction,focusPlanBack;
        bool PlanAvailable=>playing && !trial && GoldEnabled && skillPreview==null && economy.MotorPool && economy.Phase>=3;

        void AutomaticPurchase(string buyer,UpgradeId id)
        {
            if(!owner || !playing || trial) return;
            var account=economy.Get(buyer);
            if(buyer==net.LocalPlayerId && account.ToolTier>selected &&
                (id==UpgradeId.Scraper || id==UpgradeId.Shovel || id==UpgradeId.Lighter || id==UpgradeId.HotTool || id==UpgradeId.Flame))
                Equip(account.ToolTier);
            SendState();
            BroadcastEvent(buyer,Act.Buy,(int)id,Workshop.Terminal);
            saveAt=Mathf.Min(saveAt,Time.unscaledTime+2.2f);
        }

        void OpenPurchasePlan(UpgradeId item)
        {
            if(!PlanAvailable || ShopCatalog.Find(item)==null) return;
            returnToExtraction=page==Page.Garage && showExtraction;
            planChoice=item;
            focusPlanBack=menuCursor;
            SetPage(Page.PurchasePlan);
        }
        void ClosePurchasePlan()
        {
            SetPage(returnToExtraction?Page.Garage:Page.SkillTree);
            returnToExtraction=false;
        }
        void PlanButton(float x,float y)
        {
            string id=net.LocalPlayerId;
            var pending=economy.PurchasePlan(id);
            bool canSet=economy.PlanSteps(id,skillSelected).Count>0;
            if(pending!=UpgradeId.None)
            {
                if(Button(x,y,canSet && pending!=skillSelected?169:343,39,"Kaufplan ansehen")) OpenPurchasePlan(pending);
                if(canSet && pending!=skillSelected && Button(x+177,y,166,39,"Plan ändern")) OpenPurchasePlan(skillSelected);
            }
            else if(canSet)
            {
                if(Button(x,y,343,39,"Automatischen Kauf planen")) OpenPurchasePlan(skillSelected);
            }
            else Write(x,y,345,38,ShopCatalog.Find(skillSelected)?.Shared==true && !owner?"Werkstattpläne erstellt der Host.":"Wähle ein offenes Ziel für den Kaufplan.",small);
        }

        void DrawPurchasePlan()
        {
            if(!PlanAvailable) { ClosePurchasePlan(); return; }
            SkillStyles();
            var id=net.LocalPlayerId;
            var steps=economy.PlanSteps(id,planChoice);
            var active=economy.PurchasePlan(id);
            bool current=active==planChoice;
            var goal=ShopCatalog.Find(planChoice);
            float w=634,h=405+steps.Count*32;
            float x=(canvasW-w)*.5f,y=(canvasH-h)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.106f,.065f,.087f,.54f));
            WaxInterface.Panel(new Rect(x,y,w,h),true);
            Print(new Rect(x+24,y+22,85,85),goal.Id,Color.white);
            Write(x+123,y+22,w-161,27,current?"KAUFPLAN   /   AKTIV":"KAUFPLAN   /   VORSCHAU",caption);
            Write(x+123,y+46,w-151,49,goal.Name,heading);
            WaxInterface.Rule(new Rect(x+27,y+117,w-54,2));
            Write(x+28,y+126,w-56,60,steps.Count==0?"Das Ziel ist schon erreicht oder für dieses Profil nicht verfügbar.":
                "Die Werkstatt kauft die folgenden Schritte der Reihe nach, sobald Forschung und Münzen reichen. Du kannst den Plan jederzeit stoppen.",hudDetail);
            float row=y+190;
            int personal=0,shared=0;
            foreach(var item in steps)
            {
                bool ready=economy.PurchaseStatus(id,item.Id)==PurchaseState.Ready;
                CastFace(new Rect(x+31,row+11,8,8),ready?Mint:Gold,4);
                Write(x+49,row,289,30,item.Name,text);
                Write(x+344,row,111,30,item.Shared?"Werkstatt":"Persönlich",small);
                Write(x+447,row,154,30,item.Price.ToString("N0",WorkshopCulture)+" Münzen",rightValue);
                if(item.Shared) shared+=item.Price; else personal+=item.Price;
                row+=32;
            }
            WaxInterface.Rule(new Rect(x+27,row+9,w-54,2));
            Write(x+30,row+19,286,31,shared>0?"Aus der Werkstattkasse":"Aus deinem Geldbeutel",hudTitle);
            Write(x+307,row+19,295,31,(personal+shared).ToString("N0",WorkshopCulture)+" Münzen insgesamt",rightValue);
            Write(x+30,row+53,w-60,47,steps.Count==0?"Du kannst ein neues Ziel im Fähigkeitenbaum auswählen.":
                active!=UpgradeId.None && !current?"Dieser Plan ersetzt „"+ShopCatalog.Find(active).Name+"“. Bereits Gekauftes bleibt erhalten.":
                "Es wird nichts vorab abgebucht. Dein Plan gilt nur in diesem Revier, solange du hier mitspielst.",hudDetail);
            if(focusPlanBack)
            {
                // Start on the safe choice, outside the label and the list of prices.
                // Never follow a shrinking list when a purchase completes.
                if(menuCursor) padCursor=new Vector2(x+56,row+152)*Mathf.Min(Screen.width/1000f,Screen.height/720f);
                focusPlanBack=false;
            }
            if(Button(x+30,row+129,184,47,"Zurück")) { ClosePurchasePlan(); return; }
            if(steps.Count!=0 && Button(x+225,row+129,378,47,current?"Kaufplan stoppen":
                active==UpgradeId.None?"Kaufplan bestätigen":"Kaufplan ersetzen",!current))
                MotorSend(MotorAction.Purchase,0,current?0:(int)planChoice);
        }
    }
}
