using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // One voluntary route. The indicator survives removal of the stake, follows
        // the box to a lower floor, and disappears for everyone when it is claimed.
        DigFind markedLocker;
        bool plumbRead,plumbOpen;
        int plumbRevision=-1,plumbLayer;
        float plumbDepth,nextPlumbTone;


        void MarkLocker(DigFind locker,bool read)
        {
            var p=digSite.SurveyStake(locker);
            bool known=read || markedLocker==locker && plumbRead;
            MarkRoute(new Vector3(p.X,p.Y+.47f,p.Z));
            markedLocker=locker;
            plumbRead=known;
            plumbRevision=-1;
            UpdatePlumb();
        }

        void UpdatePlumb()
        {
            if(markedLocker==null) return;
            if(!waypoint.HasValue || economy.Found(markedLocker.Id))
            {
                markedLocker=null; waypoint=null;
                return;
            }
            if(field.Revision==plumbRevision) return;
            var p=markedLocker.Position;
            plumbOpen=digSite.FindExposed(markedLocker.Id);
            if(plumbOpen || !digSite.StakeSupported(digSite.SurveyStake(markedLocker))) plumbRead=true;
            if(plumbRead)
            {
                int x=Mathf.FloorToInt(p.X/WaxField.Cell),z=Mathf.FloorToInt(p.Z/WaxField.Cell);
                int y0=field.ZeroRow+Mathf.FloorToInt(p.Y/WaxField.Cell);
                int fill=0; plumbLayer=0;
                // Do not count open air inside a gallery as wax.
                for(int y=y0;y<field.Height;y++)
                {
                    int n=field.GetDensity(x,y,z);
                    if(n>0) plumbLayer=field.MaterialAt(x,y,z); // Last occupied row is the surface the player faces.
                    fill+=n;
                }
                float cover=plumbOpen?0:fill*WaxField.Cell/255;
                Vector3 spot;
                if(plumbOpen)
                {
                    var rest=digSite.TreasureRest(markedLocker);
                    spot=new Vector3(rest.X,rest.Y+.16f,rest.Z);
                }
                else spot=new Vector3(p.X,FindGround(p.X,p.Z)+.028f,p.Z);
                if(plumbRevision>=0 && cover<plumbDepth && (rig.transform.position-spot).sqrMagnitude<68 &&
                    (plumbOpen || Time.unscaledTime>=nextPlumbTone &&
                    Mathf.CeilToInt(cover*2)<Mathf.CeilToInt(plumbDepth*2)))
                {
                    sound.Sounding(cover,plumbOpen);
                    nextPlumbTone=Time.unscaledTime+.26f;
                }
                plumbDepth=cover;
                waypoint=spot;
            }
            plumbRevision=field.Revision;
        }

        string WaxDepth=>Mathf.Max(.1f,plumbDepth).ToString("0.0",WorkshopCulture)+" m Wachs";
        void PlumbDirections(ref string goal,ref string detail)
        {
            float d=Vector3.Distance(rig.transform.position,waypoint.Value);
            bool rescue=markedLocker.Kind==FindKind.Secret;
            string title=rescue?"Flugteam   ·   "+Pilots.Names[Pilots.Index(markedLocker.Id)]:markedLocker.Label;
            goal=title+(plumbRead?plumbOpen?"   ·   freigelegt":"   ·   "+WaxDepth:"   ·   Fundlot");
            if(d>5.5f) detail=DistanceInk(d)+"   ·   "+ActionHint("Chart")+"   Karte";
            else if(!plumbRead) detail=ActionHint("Use")+" am Messingstab zeigt dir die Grabtiefe.";
            else if(plumbOpen) detail=ActionHint("Use")+(rescue?"   Öffne die Postkapsel.":
                markedLocker.Kind==FindKind.Treasure?" an der Kassette für einen freien Dreh.":"   Nimm den Fund mit.");
            else if(plumbLayer>0) detail=SampleTools[plumbLayer];
            else detail=ActionHint("Work")+"   In der türkisfarbenen Raute graben.";
        }

        void PlumbSight(Vector3 p,float cx,float cy)
        {
            var uv=rig.Eye.WorldToViewportPoint(p);
            if(uv.z<=0 || uv.z>8 || uv.x<.12f || uv.x>.88f || uv.y<.19f || uv.y>.78f)
            {
                DrawWaypoint(p,Sign.Chest,cx,cy); return;
            }
            var point=new Vector2(uv.x*canvasW,(1-uv.y)*canvasH);
            bool onTarget=(point-new Vector2(cx,cy)).sqrMagnitude<34*34;
            float radius=onTarget?34:17;
            float size=onTarget?11:7;
            Color tint=plumbOpen?Gold:Mint;
            var m=GUI.matrix;
            if(onTarget) point=new Vector2(cx,cy);
            if(!StillWax) radius+=Mathf.Sin(Time.unscaledTime*3)*2;
            WaxInterface.RotateAbout(point,45);
            for(int i=0;i<4;i++)
            {
                Vector2 corner=point-new Vector2(radius,radius);
                for(int j=0;j<2;j++)
                {
                    float w=j==0?4:2;
                    float r=w*.5f;
                    Color ink=j==0?DarkGlass:tint;
                    CastFace(new Rect(corner.x-r,corner.y-r,size+w,w),ink,r);
                    CastFace(new Rect(corner.x-r,corner.y-r,w,size+w),ink,r);
                }
                WaxInterface.RotateAbout(point,90);
            }
            GUI.matrix=m;
        }
    }
}
