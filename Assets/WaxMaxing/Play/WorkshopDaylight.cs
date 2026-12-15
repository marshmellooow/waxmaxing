using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        // A slow shift from morning to sunset. The sky, actual directional light,
        // fog and surface shaders share one direction. The pit stays legible at dusk.
        Light amberSun;
        float skyClock;
        internal float Sunset { get; private set; }
        static readonly int SunVector=Shader.PropertyToID("_FoundrySun");
        static readonly int DayVector=Shader.PropertyToID("_ShiftLight");

        void Update()
        {
            if(!amberSun || Application.isBatchMode) return;
            bool steady=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            if(!steady) skyClock+=Time.deltaTime;
            Sunlight(SampleDay??skyClock,steady);
            if(cargoLine) cargoLine.Tick(Time.time,steady);
        }

        internal void Sunlight(float clock,bool steady)
        {
            if(!amberSun) return;
            float phase=(clock/1080f-.042f)*Mathf.PI*2;
            float height=Mathf.Cos(phase);
            float dusk=Mathf.SmoothStep(0,1,Mathf.Clamp01((.28f-height)*.85f));
            Sunset=dusk;
            float elevation=22.5f+8*Mathf.Sin(phase)-9*dusk;
            float azimuth=172+Mathf.Sin(phase)*46;
            amberSun.transform.rotation=Quaternion.Euler(elevation,azimuth,0);
            amberSun.color=Color.Lerp(new Color(1,.895f,.777f),new Color(1,.579f,.346f),dusk);
            amberSun.intensity=Mathf.Lerp(1.37f,1.04f,dusk);
            amberSun.shadowStrength=Mathf.Lerp(.81f,.71f,dusk);
            RenderSettings.fogColor=Color.Lerp(new Color32(246,185,146,255),new Color32(164,102,126,255),dusk);
            RenderSettings.fogStartDistance=18;
            RenderSettings.fogEndDistance=Mathf.Lerp(153,137,dusk);
            RenderSettings.ambientSkyColor=Color.Lerp(new Color32(143,181,207,255),new Color32(106,122,174,255),dusk);
            RenderSettings.ambientEquatorColor=Color.Lerp(new Color32(139,136,135,255),new Color32(129,94,126,255),dusk);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color32(121,85,62,255),new Color32(91,61,73,255),dusk);
            float fire=steady?1:1+.052f*Mathf.Sin(clock*5.7f)+.036f*Mathf.Sin(clock*11.06f+1);
            Shader.SetGlobalVector(SunVector,-amberSun.transform.forward);
            Shader.SetGlobalVector(DayVector,new Vector4(clock*.00092f,dusk,fire,steady?0:clock));
        }
    }
}
