using UnityEngine;
using static WaxMaxing.Play.MotorMesh;

namespace WaxMaxing.Play
{
    // One dynamic mesh for the visible front tool. No particle objects, rigid
    // bodies or per-frame allocation. All fragments leave from the blade lip.
    internal sealed class MotorSpray
    {
        const int Count=42, Verts=6;
        struct Chip { public Vector3 point,velocity; public float age,life,phase,width; }
        readonly Chip[] chips=new Chip[Count];
        readonly Vector3[] coords=new Vector3[Count*Verts];
        readonly Mesh mesh;
        readonly GameObject body;
        static readonly int[] Winding={0,1,2,1,3,2,2,3,4,3,5,4,2,1,0,2,3,1,4,3,2,4,5,3};
        float spawn;
        int next;
        uint state=381721;
        float Noise() { state=unchecked(state*1664525u+1013904223u); return (state>>8)/16777216f; }

        internal MotorSpray(Transform root,Material finish)
        {
            body=new GameObject("Wachslocken");
            body.transform.SetParent(root,false);
            mesh=new Mesh {name="Späne vom Schild"};
            mesh.MarkDynamic();
            var colors=new Color32[coords.Length]; var normals=new Vector3[coords.Length];
            var indices=new int[Count*Winding.Length];
            for(int i=0;i<Count;i++)
            {
                for(int j=0;j<Verts;j++)
                {
                    int id=i*Verts+j;
                    colors[id]=j<=1?Ink(0xE38425):i%2==0?Ink(0xFFE7A0):Ink(0xFFBD48);
                    normals[id]=Vector3.up;
                }
                for(int k=0;k<Winding.Length;k++) indices[Winding.Length*i+k]=i*Verts+Winding[k];
            }
            mesh.vertices=coords; mesh.colors32=colors; mesh.normals=normals; mesh.triangles=indices;
            body.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=body.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            body.SetActive(false);
        }
        public void Reset() { System.Array.Clear(chips,0,Count); next=0; spawn=0; }
        public void Hide() { if(body.activeSelf) { body.SetActive(false); Reset(); } }
        public void Run(Transform blade,float width,float dt,float clock)
        {
            if(!body.activeSelf) body.SetActive(true);
            spawn+=dt*68;
            while(spawn>=1)
            {
                spawn-=1;
                float side=Noise()*2-1;
                chips[next]=new Chip {
                    point=blade.position+blade.right*(side*.48f*width)+blade.up*.175f+blade.forward*.31f,
                    velocity=blade.right*(side*(1.15f+Noise()))+Vector3.up*(2.4f+Noise()*2.9f)+blade.forward*(Noise()*3-1),
                    age=0,life=.29f+Noise()*.34f,phase=Noise()*360,width=.021f+Noise()*.056f };
                next=(next+1)%Count;
            }
            for(int i=0;i<Count;i++)
            {
                var c=chips[i];
                int id=i*Verts;
                if(c.age>=c.life) { for(int j=0;j<Verts;j++) coords[id+j]=blade.position; continue; }
                c.age+=dt; c.point+=c.velocity*dt; c.velocity.y-=13.8f*dt;
                float w=c.width*Mathf.Clamp01(3*(1-c.age/c.life));
                var q=Quaternion.Euler(c.phase+c.age*487,c.phase+clock*120,c.age*144);
                Vector3 edge=q*Vector3.right*w,back=q*Vector3.up*w,tip=q*Vector3.forward*w*1.52f;
                coords[id]=c.point-edge+back-tip; coords[id+1]=c.point+edge+back-tip;
                coords[id+2]=c.point-edge; coords[id+3]=c.point+edge;
                coords[id+4]=c.point-.6f*edge+back+tip; coords[id+5]=c.point+.6f*edge+back+tip;
                chips[i]=c;
            }
            mesh.vertices=coords;
            mesh.bounds=new Bounds(blade.position,Vector3.one*26);
        }
        public void Dispose() { Object.Destroy(mesh); }
    }
}
