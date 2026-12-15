using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        enum IdleShot { Samples, Portrait, Airship, Beacon, Kiln, Gondola, Dunes, Wick, Yard, Panorama }
        static readonly IdleShot[] AllShots=(IdleShot[])System.Enum.GetValues(typeof(IdleShot));
        readonly IdleShot[] programme=new IdleShot[AllShots.Length];
        System.Random director;
        int nextShot,shotCount,towerShot=-1;
        Transform trackedSkip;
        readonly System.Collections.Generic.List<Renderer> nearVessel=new System.Collections.Generic.List<Renderer>(4);
        float sweep,variation,portraitYaw,portraitLift;
        IdleShot subject;
        bool hasPreviousShot;

        // A shuffled programme includes every subject once before recycling
        // any of them. Use a private random stream, independent of mining,
        // bonuses and the generator for the player's current world.
        void StartProgramme(System.Random random)
        {
            director=random; nextShot=shotCount=0; towerShot=-1;
        }

        void NextIdleShot()
        {
            RestoreSkyView();
            if(nextShot>=shotCount)
            {
                shotCount=0;
                foreach(var choice in AllShots) if(Available(choice)) programme[shotCount++]=choice;
                for(int i=shotCount-1;i>0;i--)
                {
                    int j=director.Next(i+1);
                    (programme[i],programme[j])=(programme[j],programme[i]);
                }
                // A candle in the first two shots. Never cut to the same
                // subject twice where two reels meet.
                int lamp=System.Array.IndexOf(programme,IdleShot.Samples,0,shotCount);
                if(lamp>=2) (programme[1],programme[lamp])=(programme[lamp],programme[1]);
                if(hasPreviousShot && programme[0]==subject)
                {
                    int swap=lamp==0?1:shotCount-1;
                    (programme[0],programme[swap])=(programme[swap],programme[0]);
                }
                nextShot=0;
            }
            // If a wall rules out a portrait, skip just that shot. Never
            // substitute a panorama that was already played in this cycle.
            IdleShot pick=programme[nextShot++];
            if(!Available(pick))
            {
                NextIdleShot();
                return;
            }
            subject=pick;hasPreviousShot=true;
            trackedSkip=subject==IdleShot.Gondola?site.FrontSkip:null;
            sweep=director.Next(2)==0?1:-1;
            variation=(float)director.NextDouble();
            if(subject==IdleShot.Beacon || subject==IdleShot.Wick)
            {
                // Prefer a player-made candle on the full-height pass.
                int last=towerShot;
                towerShot=director.Next(BeaconDesign.Count);
                for(int j=0;j<BeaconDesign.Count;j++)
                {
                    int index=(towerShot+j)%BeaconDesign.Count;
                    if(index==last || !economy.Lantern(index).Made) continue;
                    towerShot=index;
                    break;
                }
                if(towerShot==last) towerShot=(last+1)%BeaconDesign.Count;
            }
            shotDuration=subject==IdleShot.Samples?8.6f:subject==IdleShot.Gondola?7.4f:
                subject==IdleShot.Panorama?11.2f:8.8f+1.4f*variation;
            if(StillWax) shotDuration*=1.28f;
            CheckSkyView();
        }

        void RestoreSkyView()
        {
            foreach(var part in nearVessel) if(part) part.forceRenderingOff=false;
            nearVessel.Clear();
        }

        // If the airship would pass through a high dolly, omit its local
        // renderers for this entire shot. Its path, time and other players
        // are unaffected. A distant airship stays visible in the background.
        void CheckSkyView()
        {
            if(subject!=IdleShot.Gondola && subject!=IdleShot.Beacon && subject!=IdleShot.Panorama) return;
            if(!site.Airship || !site.Airship.gameObject.activeInHierarchy) return;
            for(int i=0;i<=12;i++)
            {
                float t=i/12f,seconds=shotDuration*t;
                var shot=TrackIdleShot(t);
                var lens=shot.position;
                if(subject==IdleShot.Gondola) lens+=Vector3.forward*(seconds*2.75f);
                var toShip=site.VesselAt(Time.time+seconds)+Vector3.down*1.2f-lens;
                var sight=shot.target-shot.position;
                float u=Mathf.Clamp01(Vector3.Dot(toShip,sight)/sight.sqrMagnitude);
                if((toShip-u*sight).sqrMagnitude>10.9f*10.9f) continue;
                site.Airship.GetComponentsInChildren(false,nearVessel);
                for(int j=nearVessel.Count-1;j>=0;j--)
                {
                    if(nearVessel[j].forceRenderingOff) nearVessel.RemoveAt(j);
                    else nearVessel[j].forceRenderingOff=true;
                }
                break;
            }
        }

        bool Available(IdleShot choice)
        {
            switch(choice)
            {
                case IdleShot.Samples:return site.BenchLights && site.BenchLights.gameObject.activeInHierarchy;
                case IdleShot.Airship:return site.Airship && site.Airship.gameObject.activeInHierarchy;
                case IdleShot.Gondola:return site.FrontSkip!=null;
                case IdleShot.Beacon:
                case IdleShot.Wick:return site.HasTowers;
                case IdleShot.Portrait:
                    // The worker can stand in a tunnel or be backed up against a
                    // machine. Only attempt the front arc if the route is clear.
                    for(int i=0;i<8;i++)
                    {
                        float centre=i<2?0:((i&1)==0?1:-1)*((i/2)*24);
                        float lift=i==0?0:i==1?.72f:.43f;
                        bool free=true;
                        var origin=rig.transform.position+Vector3.up*1.14f;
                        for(int sample=-3;sample<=3;sample++)
                        {
                            var delta=rig.transform.rotation*Quaternion.Euler(0,centre+sample*11,0)*
                                Vector3.forward*3.32f+Vector3.up*lift;
                            if(!Physics.SphereCast(origin,.205f,delta.normalized,out _,delta.magnitude,
                                SolidSurfaces,QueryTriggerInteraction.Ignore)) continue;
                            free=false;break;
                        }
                        if(free) { portraitYaw=centre;portraitLift=lift;return true; }
                    }
                    return false;
                default:return true;
            }
        }

        struct ShotPose
        {
            internal Vector3 position,target;
            internal float lens,depth;
            internal ShotPose(Vector3 position,Vector3 target,float lens,float depth=0)
            {
                this.position=position;this.target=target;this.lens=lens;this.depth=depth;
            }
        }

        ShotPose TrackIdleShot(float phase)
        {
            // Ease into a constant glide. The tilt and focus change with the
            // dolly rather than baking an animation into a flat background.
            float t=Mathf.Lerp(phase,Mathf.SmoothStep(0,1,phase),.64f);
            float slide=(t-.5f)*sweep;
            float width=field.Width*WaxField.Cell,depth=field.Depth*WaxField.Cell;
            Vector3 p,target;
            switch(subject)
            {
                case IdleShot.Samples:
                    var tray=site.BenchLights.position;
                    p=tray+new Vector3(.45f*slide,.27f-.064f*t,.515f+.042f*t);
                    target=tray+new Vector3(-.018f*slide,.135f+.005f*t,0);
                    return new ShotPose(p,target,44f-2*t,.15f);
                case IdleShot.Portrait:
                    var body=rig.transform;
                    var dir=body.rotation*Quaternion.Euler(0,portraitYaw+slide*63,0)*Vector3.forward;
                    p=body.position+dir*(3.28f-.87f*t)+Vector3.up*(1.14f+portraitLift+.29f*t);
                    target=body.position+Vector3.up*(1.013f+.305f*t);
                    return new ShotPose(p,target,46-6*t,3.8f);
                case IdleShot.Airship:
                    var vessel=site.Airship;
                    // The vessel moves and turns. Follow its current heading,
                    // allowing the envelope and the gondola to share the frame.
                    var view=Quaternion.Euler(0,vessel.eulerAngles.y,0);
                    target=vessel.position+Vector3.down*1.25f;
                    // Film from the inside of the flight ellipse. Outside it
                    // the camera would pass through the tall border candles.
                    p=target+view*new Vector3(14.4f*slide,4.2f+3.1f*t,-23.5f+t*2.2f);
                    return new ShotPose(p,target,44-t*2,36);
                case IdleShot.Beacon:
                case IdleShot.Wick:
                    var tower=site.Tower(towerShot);
                    var centre=tower.position;float scale=tower.lossyScale.y;
                    Vector3 inward=new Vector3(width*.5f-centre.x,0,depth*.5f-centre.z).normalized;
                    if(subject==IdleShot.Beacon)
                    {
                        var line=Quaternion.Euler(0,slide*42,0)*inward;
                        p=centre+(line*(37.8f-t*2.1f)+Vector3.up*(7.2f+7.3f*t))*scale;
                        target=centre+Vector3.up*((7.87f+.42f*t)*scale);
                        return new ShotPose(p,target,41,38*scale);
                    }
                    var arc=Quaternion.Euler(0,slide*55+14,0)*-inward;
                    p=centre+(arc*(9.6f+t*1.7f)+Vector3.up*(13.9f+3.33f*t))*scale;
                    target=tower.TransformPoint(new Vector3(.27f,14.18f-.11f*t,.08f));
                    return new ShotPose(p,target,45-t*3.6f,19*scale);
                case IdleShot.Kiln:
                    target=Workshop.Furnace+new Vector3(.17f*slide,.12f+.027f*t,.713f);
                    p=Workshop.Furnace+new Vector3(3.57f*slide,.37f+.36f*t,4.45f-.42f*t);
                    return new ShotPose(p,target,48-2*t,5);
                case IdleShot.Gondola:
                    target=trackedSkip.position+Vector3.down*1.78f;
                    p=target+new Vector3(11.7f-1.1f*t,2.65f+2.16f*slide,6.1f*slide+1.35f);
                    return new ShotPose(p,target,42+3*t,28);
                case IdleShot.Dunes:
                    float x=width*(.32f+.29f*variation)+slide*15;
                    float z=depth*(.33f+.07f*t);
                    // A fixed crest reference keeps the dolly continuous
                    // across voxel boundaries and freshly mined terraces.
                    float y=field.InitialSurfaceY(width*(.32f+.29f*variation),depth*.365f)+4.8f+1.12f*t;
                    p=new Vector3(x,y,z);
                    target=new Vector3(x-9*slide,3.9f+variation*2,z+20);
                    return new ShotPose(p,target,54-3*t);
                case IdleShot.Yard:
                    p=new Vector3(6.7f+11*slide,3.2f+2.8f*t,9.3f-2.2f*t);
                    target=new Vector3(6.34f+1.7f*slide,1.89f,-4.47f);
                    return new ShotPose(p,target,49-2*t);
                default:
                    // An open view across the current dig, including any
                    // craters, lit beacons and machinery that players left.
                    p=new Vector3(width*(.57f+.31f*slide),14.9f+4.4f*t,depth*(.72f-.11f*t));
                    target=new Vector3(width*(.19f+.15f*variation),1.2f,depth*.05f);
                    return new ShotPose(p,target,55-4*t);
            }
        }
    }
}
