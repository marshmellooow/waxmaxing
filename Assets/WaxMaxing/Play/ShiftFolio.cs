using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // One read-only worker at a time, even while the selection changes. The
    // preview uses the same surface sampler and colour rules as the live map.
    public sealed partial class Shift
    {
        sealed class QuarrySketch
        {
            public int Number,Version,Tool,Phase,Blooms,Stamps,Revision;
            public long Delivered;
            public bool Completed,Recovered,Classic;
            public string Error;
            public QuarryRemoval Snapshot;
            public Color32[] Ink;
            public Vector3[] Pads;
        }
        int browsing,folioVersion;
        QuarrySketch sketch;
        Texture2D previewMap;
        GUIStyle folioCopy;
        Task<QuarrySketch> survey;
        CancellationTokenSource surveyStop;

        void SelectFolio(int slot)
        {
            if(browsing==slot) return;
            ClearFolio();
            browsing=slot;
            if(quarrySaves.ContainsKey(slot)) BeginSurvey();
        }

        void ClearFolio()
        {
            removal=null;
            surveyStop?.Cancel();
            folioVersion++;
            browsing=0;
            sketch=null;
            if(previewMap) Destroy(previewMap);
            previewMap=null;
        }

        void BeginSurvey()
        {
            if(survey!=null || browsing<=0 || !quarrySaves.ContainsKey(browsing)) return;
            var slot=browsing;
            var version=folioVersion;
            var path=QuarryPath(slot);
            var me=net.LocalPlayerId;
            surveyStop=new CancellationTokenSource();
            var token=surveyStop.Token;
            survey=Task.Run(()=>SurveyFile(slot,version,path,me,token));
        }

        static QuarrySketch SurveyFile(int number,int version,string path,string id,CancellationToken cancel)
        {
            var s=new QuarrySketch{Number=number,Version=version};
            try
            {
                // Remember the slot as it was before the preview was drawn.
                // A later replacement must never be deleted via this preview.
                s.Snapshot=new QuarryRemoval(number,path);
                var file=GameSave.Load(path);
                if(cancel.IsCancellationRequested) return s;
                var book=file.Game;
                if(id!=book.HostId) { s.Error="Das Revier gehört zu einem anderen Profil."; return s; }
                var world=WaxField.Restore(file.World);
                if(cancel.IsCancellationRequested) return s;
                s.Classic=!world.Dunes;
                if(s.Classic) world=world.UpgradeClassicBasin(book.Pads);
                if(!world.Dunes) { s.Error="Dieses Revier stammt aus einer früheren Testfassung."; return s; }
                s.Recovered=file.FromBackup;
                s.Phase=book.Phase;
                s.Revision=world.Revision;
                s.Tool=book.Get(id).ToolTier;
                s.Blooms=book.Blossoms;
                s.Stamps=book.Stamps;
                s.Delivered=book.Delivered;
                s.Completed=book.Completed;
                s.Pads=new Vector3[book.Pads.Length];
                for(int i=0;i<book.Pads.Length;i++)
                {
                    var p=book.Pads[i];
                    if(p.Placed) s.Pads[i]=new Vector3(p.Xcm*.01f,0,p.Zcm*.01f);
                }
                var heights=new float[ChartWidth*ChartHeight];
                for(int y=0;y<ChartHeight;y++)
                {
                    if(cancel.IsCancellationRequested) return s;
                    for(int x=0;x<ChartWidth;x++)
                        heights[x+ChartWidth*y]=GroundAt(world,(x+.5f)*100/ChartWidth,(y+.5f)*60/ChartHeight);
                }
                s.Ink=new Color32[heights.Length];
                ChartInk(heights,s.Ink,0,0,ChartWidth,ChartHeight);
            }
            catch(NotSupportedException) { s.Error="Diese Fassung kann das Revier nicht lesen."; }
            catch(UnauthorizedAccessException) { s.Error="Windows erlaubt keinen Zugriff auf die Datei."; }
            catch(InvalidDataException) { s.Error="Keine gültige Datei oder Sicherung gefunden."; }
            catch(IOException) { s.Error="Datei gerade nicht lesbar. Bitte erneut versuchen."; }
            catch(Exception) { s.Error="Die Karte konnte nicht gezeichnet werden."; }
            return s;
        }

        void FinishSurvey()
        {
            if(survey==null || !survey.IsCompleted) return;
            var result=survey.GetAwaiter().GetResult();
            surveyStop.Dispose(); surveyStop=null; survey=null;
            if(page!=Page.Quarries) return;
            if(result.Version!=folioVersion || result.Number!=browsing) { BeginSurvey(); return; }
            sketch=result;
            if(result.Ink==null) return;
            previewMap=new Texture2D(ChartWidth,ChartHeight,TextureFormat.RGBA32,false)
                {name="Revierauswahl",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            previewMap.SetPixels32(result.Ink);
            previewMap.Apply(false,true);
            result.Ink=null;
        }

        void DrawFolio(float x,float y)
        {
            PrepareGoldInk(); SkillStyles();
            GUI.DrawTexture(new Rect(x,y,441,383),planPaper);
            if(!quarrySaves.ContainsKey(browsing) || sketch==null || sketch.Error!=null)
            {
                BookPrint(new Rect(x+150,y+47,141,141),1);
                var isNew=!quarrySaves.ContainsKey(browsing);
                string title=isNew?"Deine erste Schicht":sketch==null?"Karte wird gezeichnet …":QuarryName(browsing);
                Write(x+27,y+218,390,41,title,paperHead);
                var hint=isNew?"Wähle ein neues Revier. Es bekommt eigene Dünen, Funde und Ausbauten.":
                    sketch==null?"Das Kontobuch und die Formen der Wachsschichten werden gelesen.":sketch.Error;
                if(folioCopy==null) folioCopy=new GUIStyle(paperBody){wordWrap=true};
                Write(x+27,y+266,392,93,hint,folioCopy);
                return;
            }
            var s=sketch;
            Write(x+21,y+12,213,37,QuarryName(browsing),paperHead);
            Write(x+218,y+12,208,37,s.Recovered?"Aus Sicherung":s.Completed?"Freie Schicht":s.Classic?"Älteres Revier":"Forschung   "+s.Phase+" / 5",paperBody);
            var r=new Rect(x+22,y+54,397,238);
            Fill(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),DraftInk);
            GUI.DrawTexture(r,previewMap);
            foreach(var p in s.Pads) if(p!=Vector3.zero) MapSymbol(Pin(r,p),Paper,4,true);
            MapSymbol(Pin(r,new Vector3(4.5f,0,1.5f)),MapTeal,5);
            Write(x+21,y+302,399,27,ToolNames[s.Tool]+"    ·    "+s.Stamps+" Stempel    ·    "+s.Blooms+" / 72 Blüten",paperBody);
            Write(x+21,y+333,399,28,(s.Delivered/1000d).ToString("#,0.##",WorkshopCulture)+" WU geliefert",paperHead);
        }
    }
}
