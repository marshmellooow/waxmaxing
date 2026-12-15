using UnityEngine;

namespace WaxMaxing.Play
{
    // Camera angles relative to the player's real eye. The motor owns the
    // heading of the feet, even when the camera is looking back into the face.
    internal struct ShoulderOrbit
    {
        float blend,yaw,pitch,levelCorrection,leveled,tiltGesture;
        float startYaw,startPitch,startBlend,time,duration;
        bool returning;
        internal float Amount=>blend;
        internal float Yaw=>yaw;
        internal float PitchOffset=>pitch;
        internal bool Returning=>returning;
        internal bool Free=>!returning && blend>0;
        internal bool Offset=>blend>0 || Mathf.Abs(yaw)>.001f || Mathf.Abs(pitch)>.001f;

        public void Step(ref WorkerRig.Motion input,float aimPitch,bool ground,bool working,float dt)
        {
            bool travel=!ground || input.Move.sqrMagnitude>.0001f || input.Burn || input.Jump;
            bool rest=!travel && !working;
            if(working && Offset)
            {
                // Starting a stroke commits the visible heading to gameplay.
                // The worker turns, but the lens keeps the same bearing.
                input.Look+=new Vector2(yaw,-pitch);
                yaw=pitch=0;
                if(!returning || duration>.25f) Return(.20f);
            }
            else if(travel && Offset && !returning)
            {
                // Follow the shorter arc, keeping the side the viewer chose.
                Return(.56f+.52f*Mathf.Sqrt(Mathf.Abs(yaw)/180f));
            }

            if(returning)
            {
                time+=dt;
                float weight=1-Mathf.SmoothStep(0,1,time/duration);
                yaw=startYaw*weight;
                pitch=startPitch*weight;
                blend=startBlend*weight;
                if(time>=duration)
                {
                    this=default;
                }
                // During the return the player can already run and steer.
                return;
            }

            if(!rest) return;
            if(blend<=0 && input.Look.sqrMagnitude<.000001f) return;
            // Pure vertical aiming stays at the shoulder until the first pan.
            // That leaves downwards scraping on the spot as quick as before.
            if(blend<=0 && Mathf.Abs(input.Look.x)<.001f) return;
            if(blend<=0) levelCorrection=Mathf.Clamp(aimPitch,-8,14)-aimPitch;
            yaw=Mathf.DeltaAngle(0,yaw+input.Look.x);
            blend=Mathf.MoveTowards(blend,1,dt/.38f);
            // After a deep cut the real aim is often nearly vertical.
            // A deliberate sideways pan brings the face into view. A vertical
            // drag takes over immediately and can inspect the hat or boots.
            if(Mathf.Abs(input.Look.y)>.48f*Mathf.Abs(input.Look.x)) tiltGesture+=Mathf.Abs(input.Look.y);
            if(tiltGesture<3)
            {
                float extent=Mathf.InverseLerp(6,56,Mathf.Abs(yaw));
                float amount=Mathf.SmoothStep(0,1,Mathf.Min(blend,extent));
                if(amount>leveled)
                {
                    pitch+=(amount-leveled)*levelCorrection;
                    leveled=amount;
                }
            }
            pitch=Mathf.Clamp(aimPitch+pitch-input.Look.y,Mathf.Min(-32f,aimPitch),Mathf.Max(72f,aimPitch))-aimPitch;
            input.Look=Vector2.zero;
        }

        void Return(float seconds)
        {
            startYaw=yaw; startPitch=pitch; startBlend=blend;
            returning=true; time=0; duration=seconds;
        }
    }
}
