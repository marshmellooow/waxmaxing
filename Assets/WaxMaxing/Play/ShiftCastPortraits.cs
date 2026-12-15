using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Asset export only. A single fitting camera bakes a contact sheet of
        // the actual meshes. The live wardrobe needs no extra portrait cameras.
        IEnumerator CastPortraits(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Porträtprofil");
            OpenWardrobe(Page.Game);
            const int size=256;
            var saved=RenderTexture.active;
            var output=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32);
            var sheet=new Texture2D(size*WorkerLook.Models.Length,size,TextureFormat.RGB24,false);
            try
            {
                for(int i=0;i<WorkerLook.Models.Length;i++)
                {
                    sampledFittingClock=.38f;
                    FitModel(WorkerLook.Original(i));
                    string name=WorkerLook.Names[i];
                    foreach(int yaw in new[] {12,-63,162})
                    {
                        closeup=yaw!=162; FrameLook(); TurnLook(yaw); AnimateFitting();
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        fittingCamera.Render();
                        SavePortrait(portrait,Path.Combine(dir,name+"-"+yaw+".png"));
                        if(yaw!=12) continue;
                        var socket=WorkerToolModels.Seat(mannequin.transform,"HatSeat");
                        var at=fittingRoom.transform.position+Vector3.up*(socket.y-fittingRoom.transform.position.y-.124f);
                        fittingCamera.transform.position=at+new Vector3(0,.15f,3.2f);
                        fittingCamera.transform.LookAt(at);
                        fittingCamera.orthographicSize=.439f;
                        fittingCamera.Render();
                        Graphics.Blit(portrait,output,new Vector2(1,.8f),new Vector2(0,.10f));
                        RenderTexture.active=output;
                        sheet.ReadPixels(new Rect(0,0,size,size),size*i,0,false);
                        RenderTexture.active=saved;
                    }
                    closeup=false; FrameLook(); TurnLook(-22); AnimateFitting();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    fittingCamera.Render();
                    SavePortrait(portrait,Path.Combine(dir,name+"-Ganz.png"));
                }
                File.WriteAllBytes(Path.Combine(dir,"Belegschaft.png"),sheet.EncodeToPNG());
                report.AppendLine("Aus dem Figurenstudio exportierte Porträts und Ganzkörperansichten für "+WorkerLook.Models.Length+" Modelle.");
            }
            finally
            {
                RenderTexture.active=saved;
                RenderTexture.ReleaseTemporary(output);
                Destroy(sheet);
                CloseWardrobe();
            }
            EndSession();
        }
    }
}
