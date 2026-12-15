using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One static vertex stream. Billboard axes, the lazy updraft above the chimney
    // and drifting pollen are evaluated on the GPU. Nothing is spawned per frame.
    public sealed class FoundryAir : MonoBehaviour
    {
        Mesh particles;
        Material motes;
        public void Create()
        {
            const int count=2140;
            var pos=new Vector3[count*4];
            var uv=new Vector2[pos.Length];
            var seeds=new Vector4[pos.Length];
            var tri=new int[count*6];
            var rand=new System.Random(6241);
            float Roll()=>(float)rand.NextDouble();
            for(int i=0;i<count;i++)
            {
                bool steam=i<49, coal=!steam && i<87;
                var origin=steam?new Vector3(-7,15.01f,-15.2f):coal?
                    new Vector3(4.79f+Roll()*.69f-.34f,1.35f,-5.24f):
                    new Vector3(-3+107*Roll(),.13f+Roll()*4.73f,-7+69*Roll());
                var data=new Vector4(Roll(),Roll(),Roll(),steam?2:coal?1:0);
                for(int q=0;q<4;q++)
                {
                    int k=4*i+q;
                    pos[k]=origin; seeds[k]=data;
                    uv[k]=new Vector2(q==0 || q==3?-1:1,q<2?-1:1);
                }
                int t=i*6,v=i*4;
                tri[t]=v; tri[t+1]=v+2; tri[t+2]=v+1;
                tri[t+3]=v; tri[t+4]=v+3; tri[t+5]=v+2;
            }
            particles=new Mesh {name="Blütenstaub, Glut und Dampf",vertices=pos,uv=uv,triangles=tri};
            particles.SetUVs(1,seeds);
            particles.bounds=new Bounds(new Vector3(47,11,23),new Vector3(131,36,99));
            particles.UploadMeshData(true);
            motes=new Material(Resources.Load<Shader>("FoundryAir")){name="Thermik"};
            gameObject.AddComponent<MeshFilter>().sharedMesh=particles;
            var body=gameObject.AddComponent<MeshRenderer>();
            body.sharedMaterial=motes;
            body.shadowCastingMode=ShadowCastingMode.Off;
            body.receiveShadows=false;
        }
        void OnDestroy() { if(particles) Destroy(particles); if(motes) Destroy(motes); }
    }
}
