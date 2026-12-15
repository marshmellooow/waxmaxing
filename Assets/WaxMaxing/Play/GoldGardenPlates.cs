using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        float breakAt=-40;
        int brokenWeight;
        void ShowBreak(string who,int[] cells,int material)
        {
            if(Application.isBatchMode || !garden) return;
            bool mine=who==net.LocalPlayerId;
            Transform target=mine?rig.transform:peers.TryGetValue(who,out var person) && person.Model?person.Model.transform:null;
            if(!target) return;
            int mass=0;
            foreach(int packed in cells) mass+=packed&255;
            float distance=Vector3.Distance(rig.transform.position,target.position);
            if(distance<24 && !StillWax) garden.DropPlate(field,cells,material,mass,target);
            if(distance<13) sound.Fracture(mass,distance);
            if(!mine) return;
            if(Time.unscaledTime-breakAt>.485f) brokenWeight=0;
            breakAt=Time.unscaledTime;
            brokenWeight+=mass;
            if(mass>=410)
            {
                Record("Bruchkante",mass);
                gamepad.Impact(.24f,.38f,.135f);
            }
        }
    }

    public sealed partial class GoldGarden
    {
        sealed class Plate
        {
            public Mesh Shape;
            public Transform Body,Owner;
            public Vector3 Velocity,Spin;
            public readonly Vector3[] Hull=new Vector3[WaxField.PlateLimit];
            public int Points;
            public float Elapsed,Inertia,Duration;
            public bool Live;
        }

        // Surface nets for the released volume. The shape and centre of mass come
        // directly from the samples that just left the quarry, including thin edges.
        readonly Plate[] plates=new Plate[8];
        readonly Dictionary<Vector3Int,int> cellMass=new Dictionary<Vector3Int,int>(WaxField.PlateLimit);
        readonly Dictionary<Vector3Int,int> cornerIndex=new Dictionary<Vector3Int,int>(140);
        static readonly Vector3Int[] axes={Vector3Int.right,Vector3Int.up,Vector3Int.forward};
        static readonly int[] ring={0,1,3,2};
        int plateSlot;
        WaxField strata;
        internal Transform LatestPlate { get; private set; }
        internal int Bounces { get; private set; }

        internal void DropPlate(WaxField field,int[] cells,int material,int mass,Transform target)
        {
            strata=field;
            int n=plateSlot;
            plateSlot=(plateSlot+1)%plates.Length;
            var falling=plates[n];
            if(falling==null)
            {
                var shell=new Mesh { name="Gebrochene Wachsscholle" };
                shell.MarkDynamic();
                falling=plates[n]=new Plate { Shape=shell, Body=Make("Bruchkante",shell,true) };
            }
            Vector3Int origin=default;
            Vector3 pivot=Vector3.zero;
            cellMass.Clear(); cornerIndex.Clear();
            for(int i=0;i<cells.Length;i++)
            {
                int id=cells[i]>>8,d=cells[i]&255;
                var cell=new Vector3Int(id%field.Width,id/field.Width%field.Height-field.ZeroRow,id/(field.Width*field.Height));
                if(i==0) origin=cell;
                cell-=origin;
                cellMass.Add(cell,d);
                pivot+=((Vector3)cell+Vector3.one*.5f)*d;
            }
            pivot/=mass;
            falling.Points=0;
            falling.Inertia=.01f;
            Bounces=0;
            vertices.Clear(); colors.Clear(); indices.Clear();
            foreach(var pair in cellMass)
            {
                var p=pair.Key;
                var facet=((Vector3)p+Vector3.one*.5f-pivot)*WaxField.Cell;
                falling.Hull[falling.Points++]=facet;
                falling.Inertia+=facet.sqrMagnitude*pair.Value*.667f/mass;
                for(int axis=0;axis<3;axis++)
                for(int side=0;side<=1;side++)
                {
                    if(cellMass.ContainsKey(p+axes[axis]*(2*side-1))) continue;
                    int first=0,previous=0;
                    for(int i=0;i<4;i++)
                    {
                        int k=ring[side==0?3-i:i];
                        var corner=p+axes[axis]*side+axes[(axis+1)%3]*(k&1)+axes[(axis+2)%3]*(k>>1);
                        int current=PlateCorner(corner,pivot,material);
                        if(i==0) first=current;
                        if(i>1) { indices.Add(first); indices.Add(previous); indices.Add(current); }
                        previous=current;
                    }
                }
            }
            Mesh mesh=falling.Shape;
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            vertices.Clear(); colors.Clear(); indices.Clear();
            var pos=((Vector3)origin+pivot)*WaxField.Cell;
            float weight=Mathf.Clamp01(mass/3050f);
            falling.Body.SetPositionAndRotation(pos,Quaternion.identity);
            falling.Body.localScale=Vector3.one;
            falling.Body.gameObject.SetActive(true);
            LatestPlate=falling.Body;
            falling.Owner=target; falling.Live=true; falling.Elapsed=0;
            falling.Duration=Mathf.Lerp(.66f,1.08f,weight);
            float roll=Dice()-.5f;
            Vector3 away=Vector3.ProjectOnPlane(pos-target.position,Vector3.up).normalized;
            falling.Velocity=Vector3.Cross(away,Vector3.up)*roll*.83f+Vector3.up*(.57f-weight*.51f)-away*.22f;
            falling.Spin=(Vector3.Cross(away,Vector3.up)*(roll<0?-1:1)+away*.4f+Vector3.up*roll)*
                ((248-146*weight)*Mathf.Deg2Rad);
            for(int i=0;i<Mathf.Min(10,cells.Length);i++)
            {
                var dir=Axis(Dice()*Mathf.PI*2);
                Scatter(pos+dir*(.05f+.17f*weight),dir*(Dice()+.36f)+Vector3.up*(Dice()+.2f),.054f+Dice()*.052f,.004f*i,material);
            }
        }

        int PlateCorner(Vector3Int p,Vector3 pivot,int material)
        {
            if(cornerIndex.TryGetValue(p,out int index)) return index;
            Vector3 sum=Vector3.zero;
            int count=0,total=0;
            for(int k=0;k<8;k++)
            {
                var cell=p-new Vector3Int(k&1,k>>1&1,k>>2);
                if(!cellMass.TryGetValue(cell,out int d)) continue;
                sum+=(Vector3)(cell-p)+Vector3.one*.5f;
                count++; total+=d;
            }
            Vector3 inset=sum/count;
            var q=(Vector3)p-pivot+inset*Mathf.Lerp(.54f,.28f,total/(255f*count));
            index=vertices.Count; cornerIndex.Add(p,index);
            vertices.Add(q*WaxField.Cell);
            colors.Add(Color32.Lerp(rootInk[material],edgeInk[material],Mathf.Clamp01(.49f+.1f*q.y-.27f*inset.y-.03f*count)));
            return index;
        }

        // One small rounded contact region per removed cell. Resolve torques
        // as well as velocity: clipping the post tips the lip off its edge.
        void PlateContact(Plate f,ref Vector3 pos,Quaternion rotation)
        {
            const float size=WaxField.Cell,r=size*.461f;
            for(int i=0;i<f.Points;i++)
            {
                var arm=rotation*f.Hull[i];
                var mid=pos+arm;
                var lo=Vector3Int.FloorToInt((mid-Vector3.one*r)/size);
                var hi=Vector3Int.FloorToInt((mid+Vector3.one*r)/size);
                for(int z=lo.z;z<=hi.z;z++)
                for(int y=lo.y;y<=hi.y;y++)
                for(int x=lo.x;x<=hi.x;x++)
                {
                    if(strata.GetDensity(x,y+strata.ZeroRow,z)==0) continue;
                    var box=new Vector3(x,y,z)*size;
                    var face=box+Vector3.Max(Vector3.zero,Vector3.Min(Vector3.one*size,mid-box));
                    var gap=mid-face;
                    float sq=gap.sqrMagnitude;
                    if(sq>=r*r || sq<.0000001f) continue;
                    float len=Mathf.Sqrt(sq);
                    Vector3 normal=gap/len,fix=normal*(r-len);
                    pos+=fix; mid+=fix;
                    Vector3 at=arm-normal*r;
                    Vector3 v=f.Velocity+Vector3.Cross(f.Spin,at);
                    float speed=Vector3.Dot(v,normal);
                    if(speed>=0) continue;
                    float force=-1.24f*speed/(1+Vector3.Cross(at,normal).sqrMagnitude/f.Inertia);
                    var lateral=Vector3.ClampMagnitude((v-speed*normal)*.32f,force*.39f);
                    var impulse=normal*force-lateral;
                    f.Velocity+=impulse;
                    f.Spin=Vector3.ClampMagnitude(f.Spin+Vector3.Cross(at,impulse)/f.Inertia,8);
                    if(f.Body==LatestPlate && speed<-.3f) Bounces++;
                }
            }
        }

        void AnimatePlates(float dt)
        {
            if(strata==null) return;
            foreach(var piece in plates)
            {
                if(piece==null || !piece.Live) continue;
                piece.Elapsed+=dt;
                float t=piece.Elapsed/piece.Duration;
                var obj=piece.Body;
                if(t>=1 || !piece.Owner)
                {
                    obj.gameObject.SetActive(false); piece.Live=false;
                    continue;
                }
                var pos=obj.position;
                var rot=obj.rotation;
                if(t<.56f)
                {
                    // Bound steps and test current density even when the next
                    // stroke changes the supports during the fall.
                    for(float left=Mathf.Min(dt,.1f);left>0;left-=.009f)
                    {
                        float h=Mathf.Min(.009f,left);
                        piece.Velocity+=Vector3.down*(9.81f*h);
                        pos+=piece.Velocity*h;
                        rot=Quaternion.AngleAxis(piece.Spin.magnitude*h*Mathf.Rad2Deg,piece.Spin)*rot;
                        PlateContact(piece,ref pos,rot);
                    }
                }
                else
                {
                    float lift=Mathf.InverseLerp(.56f,1,t);
                    var pocket=piece.Owner.position+Vector3.up*.89f+piece.Owner.right*.3f+piece.Owner.forward*.2f;
                    var aim=pocket+Vector3.up*(Mathf.Sin(lift*Mathf.PI)*.84f);
                    pos=Vector3.Lerp(pos,aim,1-Mathf.Exp(-(4+19*lift)*dt));
                    obj.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,lift));
                    rot=Quaternion.AngleAxis(piece.Spin.magnitude*dt*Mathf.Rad2Deg,piece.Spin)*rot;
                }
                obj.SetPositionAndRotation(pos,rot);
            }
        }
        void ReleasePlates()
        {
            foreach(var piece in plates) if(piece!=null && piece.Shape) Destroy(piece.Shape);
        }
    }
}
