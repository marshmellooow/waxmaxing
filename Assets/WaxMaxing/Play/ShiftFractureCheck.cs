using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator FractureFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            string id=net.LocalPlayerId;
            var account=economy.Get(id);
            teachPlayer=false;
            rig.GetComponent<CharacterController>().enabled=false;
            // Prepare a broad ledge with a single thin post. The last three
            // strokes, breaking, collection and replication use live commands.
            int top=field.ZeroRow-4;
            int volume=0,count=0;
            var digs=new List<int>(256);
            for(int z=0;z<20;z++)
            {
                for(int y=top-6;y<field.Height;y++)
                for(int x=10;x<31;x++)
                {
                    bool crown=y==top && z>=10 && z<14 && x>=18 && x<=22 &&
                        !(x==18 && z==10 || x==22 && z==13);
                    if(crown)
                    {
                        volume+=field.GetDensity(x,y,z);
                        count++;
                        continue;
                    }
                    if(x==20 && z==10 && y<top || field.GetDensity(x,y,z)==0) continue;
                    digs.Add((z*field.Height+y)*field.Width+x);
                    if(digs.Count>=256) ApplyGalleryCells(digs);
                }
                if(z%5==1) yield return null;
            }
            if(digs.Count>0) ApplyGalleryCells(digs);
            surface.Flush();
            float yHit=(top-.5f-field.ZeroRow)*WaxField.Cell;
            const float cx=5.125f;
            rig.transform.SetPositionAndRotation(new Vector3(cx,yHit-1.52f,.47f),Quaternion.identity);
            rig.Eye.transform.SetLocalPositionAndRotation(Vector3.up*1.52f,Quaternion.identity);
            GoldFrame(); RefreshFindSites(); WickFrame();
            int mass=field.GetDensity(20,top-1,10);
            VerifyShift(mass==255 && count==18 && volume==4590,"Vorbereitung der Bruchkante");
            yield return GalleryFrame(dir,"01-Steg.png",report);
            int before=field.Revision;
            int caught=account.Inventory;
            StartMirror();
            for(int i=0;i<2;i++)
            {
                Send(Act.Cut,0);
                GoldFrame();
                yield return new WaitForSeconds(.14f);
            }
            VerifyShift(!garden.LatestPlate && account.Inventory-caught==200 &&
                field.GetDensity(20,top-1,10)==55,"Steg hält bei 55 mWU");
            Send(Act.Cut,0); GoldFrame();
            surface.Flush();
            var piece=garden.LatestPlate;
            VerifyShift(piece && brokenWeight==volume && account.Inventory-caught==volume+mass &&
                field.Revision==before+3 && field.GetDensity(20,top,10)==0,"Reale Platte und Buchung "+account.Inventory+" / "+brokenWeight);
            var shape=piece.GetComponent<MeshFilter>().sharedMesh;
            VerifyShift(shape.vertexCount>=45 && shape.bounds.size.x>1f && shape.bounds.size.z>.8f,
                "Fehlende Bruchform");
            Vector3 start=piece.position;
            yield return GalleryFrame(dir,"02-Bruch.png",report);
            yield return new WaitForSeconds(.255f);
            VerifyShift(piece.position.y<start.y-.13f,"Die Platte fällt");
            yield return GalleryFrame(dir,"03-Scholle.png",report);
            yield return new WaitForSeconds(.31f);
            VerifyShift(garden.Bounces>0,"Die Kante der Scholle berührt den Steg");
            yield return GalleryFrame(dir,"04-Aufprall.png",report);
            yield return new WaitForSeconds(.22f);
            yield return GalleryFrame(dir,"05-Einsammeln.png",report);
            yield return new WaitForSeconds(.43f);
            VerifyShift(!piece.gameObject.activeSelf && account.Inventory-caught==volume+mass,"Einmalige Aufnahme");
            CheckMirror(report,false);
            int total=account.Inventory;
            EndSession();
            yield return StartQuarryCheck();
            VerifyShift(economy.Get(id).Inventory==total && field.GetDensity(20,top,10)==0 &&
                field.GetDensity(20,top-2,10)==255,"Bruchkante nach Neustart");
            report.AppendLine("Vorbereitete Form mit 18 Zellen. Letzte Stütze in drei Handschnitten getrennt. 4590 mWU Bruchstück und 255 mWU Steg, Fall und Einsammeln, Ladung und fehlende Platte nach Neustart geprüft.");
            EndSession();
        }
    }
}
