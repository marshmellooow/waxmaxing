using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One recyclable ribbon of round cross sections in the coordinate system
    // of the press or the potter's wheel. The stream accelerates as it falls.
    internal sealed class PourStream : MonoBehaviour
    {
        const int Segments=18, Sides=12, Count=(Segments+1)*Sides;
        readonly Vector3[] points=new Vector3[Count];
        readonly Vector3[] normals=new Vector3[Count];
        readonly Vector2[] circle=new Vector2[Sides];
        Mesh mesh;
        Material liquid;
        MeshRenderer face;
        Transform pool;
        internal bool Flowing=>face && face.enabled;
        internal static PourStream Create(Workshop site,Transform root)
        {
            var flow=new GameObject("Flüssiger Guss").AddComponent<PourStream>();
            flow.transform.SetParent(root,false);
            flow.Build(site);
            return flow;
        }
        void Build(Workshop site)
        {
            mesh=new Mesh{name="Fallender Strahl"};
            mesh.MarkDynamic();
            var indices=new int[Segments*Sides*6];
            var uv=new Vector2[Count];
            for(int c=0;c<Sides;c++)
            {
                float a=c*(Mathf.PI*2/Sides);
                circle[c]=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
            }
            int next=0;
            for(int r=0;r<=Segments;r++)
            for(int c=0;c<Sides;c++)
            {
                int i=r*Sides+c,j=r*Sides+(c+1)%Sides;
                uv[i]=new Vector2(c/(float)Sides,r/(float)Segments);
                if(r==Segments) continue;
                indices[next++]=i; indices[next++]=i+Sides; indices[next++]=j;
                indices[next++]=j; indices[next++]=i+Sides; indices[next++]=j+Sides;
            }
            mesh.vertices=points; mesh.normals=normals; mesh.uv=uv; mesh.triangles=indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            face=gameObject.AddComponent<MeshRenderer>();
            liquid=new Material(Resources.Load<Shader>("PourStream")){name="Gussglanz"};
            face.sharedMaterial=liquid;
            face.shadowCastingMode=ShadowCastingMode.Off;
            pool=site.Turned("Ankunft des Strahls",transform,Vector3.zero,Color.white,20,
                0,-.17f,.96f,-.2f,1,0,.7f,.17f,.51f,.12f,.25f,.31f,0,.45f);
            var spark=pool.GetComponent<MeshRenderer>();
            spark.shadowCastingMode=ShadowCastingMode.Off;
            spark.sharedMaterial=liquid;
            Stop();
        }
        internal void Stop()
        {
            face.enabled=false;
            pool.gameObject.SetActive(false);
        }
        internal void Feed(Vector3 nozzle,Vector3 landing,float radius,float weight,float travel,float clock,Color color)
        {
            if(weight<.02f || travel<.01f) {Stop();return;}
            face.enabled=true;
            liquid.SetColor("_Tint",color);
            liquid.SetFloat("_Clock",clock);
            var displacement=landing-nozzle;
            for(int i=0;i<=Segments;i++)
            {
                float t=travel*i/Segments;
                var point=nozzle+displacement*t;
                point.y=nozzle.y+displacement.y*t*(.24f+.76f*t);
                var axis=new Vector3(displacement.x,displacement.y*(.24f+1.52f*t),displacement.z).normalized;
                var right=Vector3.Cross(axis,Vector3.forward).normalized;
                var across=Vector3.Cross(right,axis);
                float thickness=radius*weight*(1-.39f*t)*(.968f+.064f*Mathf.Sin(22*t-12*clock));
                if(i==Segments && travel<1) thickness*=1.34f;
                for(int c=0;c<Sides;c++)
                {
                    int j=i*Sides+c;
                    normals[j]=right*circle[c].x+across*circle[c].y;
                    points[j]=point+normals[j]*thickness;
                }
            }
            mesh.vertices=points;mesh.normals=normals;mesh.RecalculateBounds();
            bool reached=travel>=.995f;
            if(pool.gameObject.activeSelf!=reached) pool.gameObject.SetActive(reached);
            pool.localPosition=landing;
            float size=radius*weight*(2.57f+.174f*Mathf.Sin(clock*29));
            pool.localScale=new Vector3(size,size*.73f,size);
        }
        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(liquid) Destroy(liquid);
        }
    }
}
