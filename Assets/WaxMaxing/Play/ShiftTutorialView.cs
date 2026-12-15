using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        GUIStyle tutorialCopy;

        void DrawTutorialChoice()
        {
            const float width=746, height=314;
            float x=(canvasW-width)*.5f, y=(canvasH-height)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(32,23,26,135));
            if(networked && owner && !string.IsNullOrEmpty(net.JoinCode))
            {
                WaxInterface.Panel(new Rect(x,y-78,width,68),true);
                Write(x+27,y-64,268,40,"Dein Einladungscode",hudTitle);
                DrawInvitation(x+314,y-64);
            }
            WaxInterface.Panel(new Rect(x,y,width,height),true);

            var print=new Rect(x+27,y+30,263,height-60);
            WaxInterface.Well(print);
            if(!loadingPrint) loadingPrint=Resources.Load<Texture2D>(WaxSurface.BasinPrint);
            if(loadingPrint)
                GUI.DrawTexture(new Rect(print.x+6,print.y+6,print.width-12,print.height-12),
                    loadingPrint,ScaleMode.ScaleAndCrop,false);

            float left=x+314, room=width-344;
            Write(left,y+32,room,46,"Deine erste Schicht",heading);
            WaxInterface.Rule(new Rect(left,y+89,room,2));
            if(tutorialCopy==null) tutorialCopy=new GUIStyle(text){wordWrap=true,alignment=TextAnchor.UpperLeft};
            Write(left,y+108,room,69,"Fülle deine Tasche, bring das Wachs zum Ofen und probiere deinen ersten Handschaber aus.",tutorialCopy);
            if(MenuButton(left,y+184,room,48,"Tutorial starten","flag",true)) ChooseTutorial(true);
            else if(Button(left,y+241,room,43,"Tutorial überspringen")) ChooseTutorial(false);
        }

        void DrawFirstPurchase()
        {
            CompactStyles();
            const float width=680,height=336;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            var plan=FirstTool;
            var id=net.LocalPlayerId;
            var account=economy.Get(id);
            bool ready=economy.PurchaseStatus(id,plan.Id)==PurchaseState.Ready;
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            Write(x+33,y+26,343,34,"WERKBANK   /   ERSTE SCHICHT",caption);
            Glyph(x+448,y+29,25,Sign.Coins,Brass);
            Write(x+476,y+26,168,34,Money(account.Money)+" Münzen",rightValue);
            WaxInterface.Rule(new Rect(x+33,y+69,width-66,2));
            WaxInterface.Well(new Rect(x+34,y+87,173,140));
            DrawToolIcon(new Vector2(x+120,y+156),1,145,Color.white);
            Write(x+234,y+88,408,51,plan.Name,heading);
            Write(x+236,y+140,404,32,plan.Effect,text);
            Write(x+236,y+181,404,32,"Nach dem Kauf direkt in deiner Hand.",quiet);
            WaxInterface.Rule(new Rect(x+33,y+244,width-66,2));
            if(IconKey(new Rect(x+34,y+260,172,46),Sign.Back,"Zurück")) SetPage(Page.Game);
            else if(ready && Button(x+232,y+260,414,46,"Kaufen   ·   "+plan.Price+" Münzen",true))
                Send(Act.Buy,(int)plan.Id);
            else if(!ready) Write(x+232,y+260,414,46,"Für den Kauf brauchst du "+plan.Price+" Münzen.",text);
        }

        void DrawWaypoint(Vector3 target,Sign symbol,float cx,float cy)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var eye=rig.Eye;
            Vector3 local=eye.transform.InverseTransformPoint(target);
            var center=new Vector2(canvasW*.5f,canvasH*.5f);
            Vector2 projected;
            if(local.z>.03f)
            {
                var vp=eye.WorldToViewportPoint(target);
                projected=new Vector2(vp.x*canvasW,(1-vp.y)*canvasH);
            }
            else
            {
                // A target behind the camera projects to the opposite side. Show the turn to take instead.
                projected=new Vector2(local.x<-.01f?-canvasW:2*canvasW,center.y);
            }

            // The goal card already names the marked place and gives the distance.
            // Keep the sight, the floating yield and all four corners free.
            float ax=Mathf.Clamp(projected.x,48,canvasW-48);
            float ay=Mathf.Clamp(projected.y-38,160,canvasH-193);
            float across=Mathf.Abs(ax-cx);
            // The shoulder camera can put the sight well off centre.
            if(cy<291 && across<145 && ay<cy+86)
                ax=cx+(cx<center.x?150:-150);
            else if(cy>=291)
                ay=Mathf.Min(ay,Mathf.Lerp(cy-134,canvasH-193,Mathf.SmoothStep(0,1,(across-113)/90)));
            var where=new Vector2(ax,ay);
            CastFace(Square(where,35),KeyFace,18);
            CastFace(Square(where,32),Cocoa,16);
            if(pocketTarget>=0 && symbol==Sign.Pastille)
                DrawFindSeal(Square(where,33),Domain.Economy.WaxAt(pocketTarget,pocketTurn));
            else Glyph(Square(where,21),symbol,SeaGlass);
            var dir=(projected-where).normalized;
            if(dir.sqrMagnitude>.001f)
            {
                var arrow=where+dir*22;
                var m=GUI.matrix;
                WaxInterface.RotateAbout(arrow,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg+90);
                Glyph(Square(arrow,16),Sign.Pointer,PressInk);
                Glyph(Square(arrow,12),Sign.Pointer,SeaGlass);
                GUI.matrix=m;
            }
        }
    }
}
