using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class WorkshopAudio
    {
        AudioSource traction,shaving;
        float driveGain,shaveGain,drivePitch,shavePitch;

        // Two quiet, phase-continuous loops. The motor follows travel, the
        // shaver follows actual material removal, including when milling in place.
        public void DriveMotor(int slot,float speed,float cut)
        {
            if(slot<0 || !machine || Application.isBatchMode)
            {
                driveGain=shaveGain=0; return;
            }
            if(!traction)
            {
                traction=Source(gameObject,0,98);
                shaving=Source(gameObject,0,102);
                traction.loop=shaving.loop=true;
                traction.volume=shaving.volume=0;
                traction.clip=stock["traction"];
                shaving.clip=stock["shaving"];
            }
            driveGain=.072f+Mathf.Min(1.4f,speed)*.108f;
            shaveGain=.202f*Mathf.Clamp01(cut);
            drivePitch=.87f-.086f*slot+.31f*speed;
            shavePitch=1.02f-.086f*slot+.14f*cut;
        }
        void MixMotors(float level)
        {
            if(!traction) return;
            SetLoop(traction,driveGain*level,drivePitch);
            SetLoop(shaving,shaveGain*level,shavePitch);
        }
        static void SetLoop(AudioSource source,float gain,float tone)
        {
            float delta=Time.unscaledDeltaTime;
            source.volume=Mathf.MoveTowards(source.volume,gain,.45f*delta);
            source.pitch=Mathf.Lerp(source.pitch,tone,1-Mathf.Exp(-delta*6));
            if(gain>0 && !source.isPlaying) source.Play();
            if(gain<=0 && source.volume<=0 && source.isPlaying) source.Stop();
        }
    }
}
