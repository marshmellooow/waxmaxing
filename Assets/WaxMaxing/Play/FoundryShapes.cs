using System.Collections.Generic;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        readonly Dictionary<string,Mesh> turnedMeshes=new Dictionary<string,Mesh>();
        Material exhaustMaterial;
        // Radius and height pairs describe the actual section of each turned or pressed part.
        public Transform Turned(string label,Transform parent,Vector3 at,Color finish,int sides,params float[] section)
        {
            if(!turnedMeshes.TryGetValue(label,out var mesh))
            {
                int rings=section.Length/2;
                var vertices=new Vector3[rings*sides];
                var normals=new Vector3[vertices.Length];
                var uv=new Vector2[vertices.Length];
                var triangles=new int[(rings-1)*sides*6];
                int t=0;
                for(int j=0;j<rings;j++)
                {
                    int prev=2*Mathf.Max(0,j-1),next=2*Mathf.Min(j+1,rings-1);
                    float rise=section[next+1]-section[prev+1],dr=section[next]-section[prev];
                    for(int i=0;i<sides;i++)
                    {
                        float angle=2*Mathf.PI*i/sides, c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                        int v=j*sides+i;
                        vertices[v]=new Vector3(c*section[2*j],section[2*j+1],s*section[2*j]);
                        normals[v]=new Vector3(rise*c,-dr,rise*s).normalized;
                        uv[v]=new Vector2(i/(float)sides,j/(float)(rings-1));
                        if(j==rings-1) continue;
                        int w=j*sides+(i+1)%sides;
                        triangles[t++]=v; triangles[t++]=v+sides; triangles[t++]=w;
                        triangles[t++]=w; triangles[t++]=v+sides; triangles[t++]=w+sides;
                    }
                }
                mesh=new Mesh { name=label, vertices=vertices,normals=normals,uv=uv,triangles=triangles };
                mesh.RecalculateBounds(); turnedMeshes.Add(label,mesh);
            }
            var go=new GameObject(label); go.transform.SetParent(parent,false); go.transform.localPosition=at;
            go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterial=Paint(finish);
            return go.transform;
        }
        public void SetExhaust(Transform nozzle)
        {
            if(!exhaustMaterial)
            {
                var shader=Resources.Load<Shader>("FoundryExhaust");
                if(shader) exhaustMaterial=new Material(shader) {name="Heißer Schubstrahl"};
            }
            var renderer=nozzle.GetComponent<MeshRenderer>(); if(exhaustMaterial) renderer.sharedMaterial=exhaustMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows=false;
        }
        void ReleaseAccessModels()
        {
            ClearEnamel();
            foreach(var mesh in turnedMeshes.Values) Destroy(mesh);
            if(castHandle) Destroy(castHandle);
            if(castToolFinish) Destroy(castToolFinish);
            if(rampMesh) Destroy(rampMesh);
            if(exhaustMaterial) Destroy(exhaustMaterial);
            if(beacon) Destroy(beacon);
        }
    }
}
