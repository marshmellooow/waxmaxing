using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        float sunAt=-40;
        int sunYield;
        void ShowSun(string maker,Vector3 centre,byte[] delta,int material,int mass)
        {
            if(Application.isBatchMode || !garden) return;
            bool mine=maker==net.LocalPlayerId;
            Transform target=mine?rig.transform:peers.TryGetValue(maker,out var actor) && actor.Model?actor.Model.transform:null;
            if(!target) return;
            if(!StillWax && (rig.transform.position-centre).sqrMagnitude<24*24)
                garden.Burst(field,centre,delta,material,mass,target);
            if(!mine) return;
            sunAt=Time.unscaledTime; sunYield=mass;
            sound.Cue("sunburst");
            gamepad.Impact(.66f,.55f,.192f);
            Record("Sonnenbruch",mass);
        }
    }

    public sealed partial class GoldGarden
    {
        sealed class BurstFlight
        {
            public Mesh Shape;
            public MeshRenderer Renderer;
            public Transform Owner;
            public float Elapsed;
            public MaterialPropertyBlock Settings=new MaterialPropertyBlock();
        }
        readonly BurstFlight[] suns=new BurstFlight[Economy.MaxPlayers];
        readonly List<Vector4> sources=new List<Vector4>();
        readonly List<Vector4> velocities=new List<Vector4>();
        Material sunMaterial;
        int sunSlot;
        internal int SunPieces { get; private set; }
        static readonly int OwnerSpot=Shader.PropertyToID("_Collector");

        // One mesh per simultaneous wave. Local vertices carry the shape of one
        // bevelled honeycomb cell, with its source and ballistic data in the UVs.
        void Wafer(float radius,float depth,Color32 gold,Color32 ink)
        {
            Vector3 top=Vector3.up*depth,basePoint=Vector3.down*depth;
            var middle=Color32.Lerp(ink,gold,.42f);
            for(int i=0;i<6;i++)
            {
                Vector3 a=Axis(i*Mathf.PI/3)*radius,b=Axis((i+1)*Mathf.PI/3)*radius;
                Vector3 lo=a*.89f+basePoint,other=b*.89f+basePoint;
                Vector3 rim=a+top*.46f,next=b+top*.46f;
                Vector3 hi=a*.83f+top,high=b*.83f+top;
                Face(basePoint,lo,other,ink,ink,ink);
                Face(lo,rim,next,ink,middle,middle);
                Face(next,other,lo,middle,ink,ink);
                Face(rim,hi,high,middle,gold,gold);
                Face(high,next,rim,gold,middle,middle);
                Face(top*1.01f,high,hi,middle,gold,gold);
            }
        }

        internal void Burst(WaxField field,Vector3 centre,byte[] delta,int material,int mass,Transform target)
        {
            if(!sunMaterial) sunMaterial=new Material(Resources.Load<Shader>("SunWax"));
            var burst=suns[sunSlot];
            if(burst==null)
            {
                var obj=new GameObject("Sonnenbruch");
                obj.transform.SetParent(transform,false);
                var mesh=new Mesh {name="Waben der Goldschicht"};
                mesh.MarkDynamic();
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=obj.AddComponent<MeshRenderer>();
                render.sharedMaterial=sunMaterial;
                render.shadowCastingMode=ShadowCastingMode.Off;
                render.receiveShadows=false;
                suns[sunSlot]=burst=new BurstFlight {Shape=mesh,Renderer=render};
            }
            sunSlot=(sunSlot+1)%suns.Length;
            burst.Owner=target; burst.Elapsed=0;
            var eye=target.position+Vector3.up*1.49f;
            int samples=(delta.Length-16)/9;
            int n=SunPieces=Mathf.Min(samples,QualitySettings.GetQualityLevel()==0?20:52);
            float scale=Mathf.Lerp(.51f,1,Mathf.Clamp01(mass/(180f*Mathf.Max(1,samples))));
            for(int i=0;i<n;i++)
            {
                int id=BitConverter.ToInt32(delta,16+9*(i*samples/n));
                int x=id%field.Width,y=id/field.Width%field.Height,z=id/(field.Width*field.Height);
                var origin=new Vector3(x+.5f,y+.5f-field.ZeroRow,z+.5f)*WaxField.Cell;
                var offset=origin-centre;
                float phase=Dice();
                Vector3 away=Vector3.ProjectOnPlane(offset,Vector3.up);
                if(away.sqrMagnitude<.003f) away=Axis(i*2.39996f);
                var velocity=away.normalized*(.54f+Dice()*.69f)+Vector3.up*(1.94f+Dice()*1.23f)+(eye-origin).normalized*.59f;
                Vector4 launch=new Vector4(velocity.x,velocity.y,velocity.z,phase);
                Vector4 start=new Vector4(origin.x,origin.y,origin.z,Mathf.Min(.265f,offset.magnitude*.139f)+.036f*phase);
                var light=i%4==0?new Color32(167,255,234,222):edgeInk[material];
                var dark=i%4==0?new Color32(10,124,132,88):rootInk[material];
                float size=(.07f+.05f*Dice())*scale;
                Wafer(size,size*(.37f+.32f*Dice()),light,dark);
                while(sources.Count<vertices.Count) { sources.Add(start); velocities.Add(launch); }
            }
            var shape=burst.Shape;
            shape.Clear();
            shape.SetVertices(vertices); shape.SetTriangles(indices,0,false); shape.SetColors(colors);
            shape.SetUVs(0,sources); shape.SetUVs(1,velocities);
            shape.RecalculateNormals();
            shape.bounds=new Bounds(centre,Vector3.one*18);
            sources.Clear(); velocities.Clear(); vertices.Clear(); colors.Clear(); indices.Clear();
            burst.Renderer.enabled=true;
            UpdateBurst(burst,0);
        }

        static void UpdateBurst(BurstFlight flight,float elapsed)
        {
            if(flight==null || !flight.Renderer.enabled) return;
            flight.Elapsed+=elapsed;
            if(!flight.Owner || flight.Elapsed>1.1f)
            {
                flight.Renderer.enabled=false;
                flight.Owner=null;
                return;
            }
            var p=flight.Owner.position+flight.Owner.forward*.45f+flight.Owner.right*.26f+Vector3.up*.83f;
            flight.Settings.SetVector(OwnerSpot,new Vector4(p.x,p.y,p.z,flight.Elapsed));
            flight.Renderer.SetPropertyBlock(flight.Settings);
        }
        void ReleaseBursts()
        {
            foreach(var flight in suns) if(flight!=null && flight.Shape) Destroy(flight.Shape);
            if(sunMaterial) Destroy(sunMaterial);
        }
    }
}
