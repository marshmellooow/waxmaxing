using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public sealed class CastShavings : MonoBehaviour
    {
        // One shared ribbon grid. Each contact draws only the cells carved on that worker's blade.
        readonly MeshRenderer[] ribbons=new MeshRenderer[16];
        readonly float[] expires=new float[16];
        MaterialPropertyBlock tint;
        static readonly int Profile=Shader.PropertyToID("_BladeBits"), Pigment=Shader.PropertyToID("_Pigment"),
            Shape=Shader.PropertyToID("_BladeShape"), Timing=Shader.PropertyToID("_RibbonTiming");
        Mesh strip;
        Material wax;
        int next;

        void Awake()
        {
            tint=new MaterialPropertyBlock();
            wax=new Material(Resources.Load<Shader>("CastShaving")) { name="Gekräuselter Gussklingenspan" };
            var vertices=new List<Vector3>();var cells=new List<Vector2>();var indices=new List<int>();
            const int folds=7;
            for(int row=0;row<BladeProfile.Rows;row++) for(int col=0;col<BladeProfile.Columns;col++)
            {
                for(int j=0;j<=folds;j++)
                {
                    float along=row+j/(float)folds;
                    int i=vertices.Count;
                    vertices.Add(new Vector3(col,0,along));vertices.Add(new Vector3(col+1,0,along));
                    cells.Add(new Vector2(col,row));cells.Add(new Vector2(col,row));
                    if(j==folds) continue;
                    indices.Add(i);indices.Add(i+2);indices.Add(i+1);
                    indices.Add(i+1);indices.Add(i+2);indices.Add(i+3);
                }
            }
            strip=new Mesh { name="Spanfläche der Gussklinge" };
            strip.SetVertices(vertices); strip.SetUVs(0,cells); strip.SetTriangles(indices,0,false);
            strip.bounds=new Bounds(Vector3.up*.15f,new Vector3(1.4f,1.3f,1.8f));
            strip.UploadMeshData(true);
        }
        public void Peel(Vector3 at,Vector3 forward,Vector3 eye,BladeProfile blade,Color pigment,bool steady)
        {
            if(blade.IsEmpty) return;
            int slot=next;
            next=(next+1)%ribbons.Length;
            var ribbon=ribbons[slot];
            if(!ribbon)
            {
                var part=new GameObject("Span der gegossenen Schneide");
                part.transform.SetParent(transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=strip;
                ribbon=ribbons[slot]=part.AddComponent<MeshRenderer>();
                ribbon.shadowCastingMode=ShadowCastingMode.Off; ribbon.receiveShadows=false;
                ribbon.sharedMaterial=wax;
            }
            int first=BladeProfile.Rows,last=0;
            float center=0;
            for(int row=0;row<BladeProfile.Rows;row++) for(int x=0;x<BladeProfile.Columns;x++)
                if(blade.Has(x,row))
                {
                    first=Mathf.Min(first,row);last=Mathf.Max(last,row);
                    center+=x+.5f;
                }
            float lifetime=steady?.48f:.68f;
            expires[slot]=Time.time+lifetime;
            tint.SetInteger(Profile,blade.Bits);tint.SetColor(Pigment,pigment);
            tint.SetVector(Shape,new Vector4(center/blade.CellCount,first,last-first+1,steady?.72f:1));
            tint.SetVector(Timing,new Vector4(Time.time,1f/lifetime,0,0));
            ribbon.SetPropertyBlock(tint);
            Vector3 view=at-eye,normal=Vector3.up;
            if(Physics.Raycast(eye,view.normalized,out var skin,view.magnitude+.28f,
                1<<gameObject.layer,QueryTriggerInteraction.Ignore) && (skin.point-at).sqrMagnitude<.09f)
            {
                at=skin.point;normal=skin.normal;
            }
            forward=Vector3.ProjectOnPlane(forward,normal);
            if(forward.sqrMagnitude<.01f) forward=Vector3.ProjectOnPlane(Vector3.up,normal);
            if(forward.sqrMagnitude<.01f) forward=Vector3.ProjectOnPlane(Vector3.forward,normal);
            ribbon.transform.SetPositionAndRotation(at+normal*.025f,Quaternion.LookRotation(forward,normal));
            ribbon.enabled=true;
            enabled=true;
        }
        void LateUpdate()
        {
            bool playing=false;
            for(int i=0;i<ribbons.Length;i++)
            {
                if(!ribbons[i] || !ribbons[i].enabled) continue;
                if(Time.time>=expires[i]) ribbons[i].enabled=false;
                else playing=true;
            }
            enabled=playing;
        }
        void OnDestroy()
        {
            if(strip) Destroy(strip);
            if(wax) Destroy(wax);
        }
    }
}
