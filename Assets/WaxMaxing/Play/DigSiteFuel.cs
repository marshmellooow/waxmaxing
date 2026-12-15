using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        // Locations are measured from the front left corner of the reservation.
        // Clipping and camera motion use the same origin as the survey.
        internal Vector3 LandingOrigin => new Vector3(site.Landing.Left*WaxField.Cell,0,site.Landing.Near*WaxField.Cell);
        Vector3 berth=>LandingOrigin+new Vector3(10,-11.91f,3);
        static readonly Vector3 CrewDeck=new Vector3(2.14f,-11.952f,9.43f);
        static readonly Vector3 TankFoot=new Vector3(10,-11.969f,10.43f);
        readonly Transform[] sightGlass=new Transform[2],feeds=new Transform[2];
        Transform pumpNeedle;
        float lastGauge=-1,lastFeed=-1;
        internal float Gauge=>lastGauge;

        void BuildFuelBay(Transform gate)
        {
            var pump=WorkerToolModels.Scenery("LaunchTanks",gate).transform;
            pump.localPosition=TankFoot;
            workshop.Script(WaxLabel.Wachstanks,new Vector3(0,2.518f,-.622f),1.84f,.478f,false,pump);
            pumpNeedle=new GameObject("Manometer").transform;
            pumpNeedle.SetParent(pump,false);
            pumpNeedle.localPosition=new Vector3(0,1.501f,-.742f);
            workshop.Part("Zeiger",PrimitiveType.Cube,new Vector3(0,.118f,0),
                new Vector3(.026f,.354f,.024f),Workshop.Coral,pumpNeedle);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var level=workshop.Turned("Wachs im Schauglas",pump,
                    new Vector3(side*1.50f,.777f,-.8f),Amber,14,
                    0,0,.063f,0,.078f,.027f,.078f,.86f,.066f,.897f,0,.897f);
                workshop.Turned("Glanzkante",level,new Vector3(0,.867f,0),Workshop.Cream,14,
                    0,0,.081f,0,.081f,.024f,0,.024f);
                sightGlass[i]=level;

                // The rigid sleeve withdraws into the snap lock before the ship rises.
                var arm=new GameObject("Einziehbarer Zulauf").transform;
                arm.SetParent(pump,false);
                arm.localPosition=new Vector3(side*1.54f,.22f,-3.56f);
                arm.localRotation=Quaternion.Euler(-90,0,0);
                workshop.Turned("Kupferleitung",arm,Vector3.zero,BrassDark,14,
                    0,0,.083f,0,.083f,1.59f,.119f,1.62f,.119f,1.78f,0,1.78f);
                for(int k=0;k<4;k++)
                    workshop.Turned("Klemmring",arm,new Vector3(0,.08f+.497f*k,0),Brass,14,
                        0,0,.109f,0,.116f,.032f,.109f,.066f,0,.066f);
                feeds[i]=arm;
            }
            var key=new GameObject("Licht der Pumpstation").AddComponent<Light>();
            key.transform.SetParent(gate,false);
            key.transform.localPosition=new Vector3(8.95f,-8.67f,7.72f);
            key.type=LightType.Point; key.shadows=LightShadows.None;
            key.range=6.7f; key.intensity=8.2f;
            key.color=new Color(1,.84f,.61f);
            lastGauge=lastFeed=-1;
            PumpStatus(site.Survey(true).ZonePercent[1]*.01f,1);
        }

        void PumpStatus(float level,float hose)
        {
            if(!pumpNeedle) return;
            if(!Mathf.Approximately(level,lastGauge))
            {
                lastGauge=level;
                foreach(var sight in sightGlass) sight.localScale=new Vector3(1,Mathf.Max(.014f,level),1);
                pumpNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(136.8f,-136.8f,level));
            }
            if(Mathf.Approximately(hose,lastFeed)) return;
            lastFeed=hose;
            foreach(var feed in feeds)
            {
                feed.localScale=new Vector3(1,Mathf.Max(.002f,hose),1);
                feed.gameObject.SetActive(hose>.002f);
            }
        }

        internal void PumpCamera(float progress,out Vector3 position,out Vector3 target)
        {
            position=LandingOrigin+new Vector3(8.68f+progress*1.86f,-10.04f-progress*.45f,6.52f-progress*.14f);
            target=LandingOrigin+TankFoot+new Vector3(0,1.32f,-.55f);
        }
    }
}
