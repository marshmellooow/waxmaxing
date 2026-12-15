using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    sealed class WickSculpture : MonoBehaviour
    {
        static readonly Color Yarn=new Color32(241,208,146,255);
        static readonly Color Umber=new Color32(86,46,38,255);
        static readonly Color Brass=new Color32(242,157,64,255);
        static readonly Color Enamel=new Color32(38,103,108,255);
        static readonly Color Amber=new Color32(233,119,46,255);
        static readonly Color Hot=new Color(1.48f,.71f,.17f);
        static readonly Color White=new Color(1.55f,1.24f,.67f);
        readonly List<Vector3> vertices=new List<Vector3>(3800),normals=new List<Vector3>(3800);
        readonly List<Color> colors=new List<Color>(3800);
        readonly List<int> indices=new List<int>(18000);
        Mesh mesh;
        WickCourse path;
        WickPhase lastPhase=(WickPhase)255;
        int lastRevision=-1,reportedTime;
        bool wasMoving;
        float nextFrame,reportedAt;
        public void Bind(Material finish,WickCourse course)
        {
            path=course;
            mesh=new Mesh {name="Geflochtener Docht, Schmelzsaum und Wachsband"};
            mesh.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var view=gameObject.AddComponent<MeshRenderer>(); view.sharedMaterial=finish;
            view.shadowCastingMode=ShadowCastingMode.Off;
        }
        public void Draw(WickVein state,int revision,float clock,float peel,bool deep,Vector3 hand,bool quiet,bool remote)
        {
            bool motion=peel>=0 || state.Phase>=WickPhase.Fork && state.Phase<=WickPhase.LongCore;
            if(state.Phase!=lastPhase || state.Milliseconds!=reportedTime)
            { reportedTime=state.Milliseconds; reportedAt=clock; }
            if(lastPhase==state.Phase && revision==lastRevision && wasMoving==motion && (!motion || clock<nextFrame)) return;
            lastPhase=state.Phase; lastRevision=revision; wasMoving=motion; nextFrame=clock+.032f;
            if(remote && reportedTime>0) state.Milliseconds=Mathf.Max(1,reportedTime-Mathf.FloorToInt((clock-reportedAt)*1000));
            vertices.Clear(); normals.Clear(); colors.Clear(); indices.Clear();
            if(peel>=0) DrawBand(deep,peel,hand);
            else if(state.Phase==WickPhase.Buried || state.Phase==WickPhase.Exposed) DrawKnot(state.Phase==WickPhase.Exposed);
            else if(state.Phase==WickPhase.Fork) DrawFork(state,quiet,clock);
            else if(state.Phase!=WickPhase.Spent)
            {
                bool longRun=state.Long;
                float burned=1-state.Milliseconds/(float)(longRun?Economy.LongWickTime:Economy.ShortWickTime);
                if(state.Core) DrawBand(longRun,-1,Vector3.zero);
                else
                {
                    Braid(0,1,true);
                    Braid(longRun?2:1,burned,true);
                    Flame(path.Point(longRun?2:1,burned),quiet,clock,.75f);
                }
                if(state.Core) Core(path.End(longRun),longRun,clock,quiet);
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(indices,0,true);
        }
        void DrawKnot(bool freed)
        {
            Vector3 origin=path.Root,front=(path.Point(0,.13f)-origin); front.y=0; front.Normalize();
            Vector3 right=Vector3.Cross(Vector3.up,front);
            // The braid exits the centre of its ferrule before the loose tip curls.
            float rise=freed?.36f:.25f;
            Vector3 Centre(float t)
            {
                if(t<=.46f) return origin+Vector3.up*(rise*t/.46f);
                float u=(t-.46f)/.54f,arc=u*2.52f;
                return origin+Vector3.up*(rise+.143f*Mathf.Sin(arc))+
                    right*(.133f*(1-Mathf.Cos(arc)))+front*(.031f*u*u);
            }
            for(int strand=0;strand<3;strand++)
            {
                float phase=strand*2.0944f;
                Vector3 YarnPoint(float t)
                {
                    float turn=phase+t*16.5f;
                    Vector3 tangent=(Centre(t+.004f)-Centre(t-.004f)).normalized;
                    Vector3 cross=Vector3.Cross(tangent,front).normalized;
                    return Centre(t)+(front*Mathf.Cos(turn)+cross*Mathf.Sin(turn))*(.044f-t*.012f);
                }
                var strandColor=strand==1?Brass:strand==2?new Color32(234,177,106,255):Yarn;
                Pipe(YarnPoint,.039f,.026f,43,8,strandColor,strand==1?Amber:Yarn);
                var tip=YarnPoint(1);
                for(int end=0;end<3;end++)
                {
                    float angle=phase+end*2.0944f;
                    var loose=(front*Mathf.Cos(angle)+right*Mathf.Sin(angle))*.049f;
                    Pipe(t=>tip+loose*(t*t)+right*.043f*t-Vector3.up*(.069f*t),.013f,.003f,5,5,strandColor,Yarn);
                }
            }
            Pipe(t=>origin+Vector3.up*(-.118f+t*.18f),.136f,.12f,2,18,Umber,Brass);
            Pipe(t=>origin+Vector3.up*(.031f+t*.106f),.118f,.095f,2,18,Enamel,Enamel);
            for(int j=0;j<2;j++)
            {
                float y=.035f+j*.094f,r=.12f-j*.024f;
                Pipe(t=>origin+Vector3.up*y+(right*Mathf.Cos(t*6.2832f)+front*Mathf.Sin(t*6.2832f))*r,
                    .016f,.016f,26,8,Brass,Yarn);
            }
            for(int j=0;j<12;j++)
            {
                float angle=j*.5236f;
                var radial=right*Mathf.Cos(angle)+front*Mathf.Sin(angle);
                var stud=origin+radial*.107f+Vector3.up*.082f;
                Gem(stud,Vector3.one*.015f,Brass,Yarn);
                float length=j%2==0?.136f:.091f;
                Pipe(t=>origin+radial*(.1f+length*t)+Vector3.up*(-.06f+t*t*.113f),
                    .062f,.003f,6,6,j%2==0?Amber:Umber,j%2==0?Brass:Amber);
            }
            if(freed) Pipe(t=>path.Point(0,t*.24f),.055f,.020f,12,6,Amber,Yarn);
        }
        void DrawFork(WickVein state,bool quiet,float clock)
        {
            float traveled=Mathf.Clamp01((Economy.WickChoiceTime-state.Milliseconds)/2600f);
            Braid(0,traveled,true);
            Flame(path.Point(0,traveled),quiet,clock,1);
            for(int j=0;j<2;j++)
            {
                bool deep=j==1; int leg=j+1;
                float gate=deep?.26f:.43f;
                Braid(leg,gate,false);
                Vector3 at=path.Gate(deep);
                var forward=(path.Point(leg,gate+.05f)-at).normalized;
                var side=Vector3.Cross(Vector3.up,forward).normalized;
                for(int mark=0;mark<=j;mark++)
                {
                    var pos=at+side*((mark-j*.5f)*.18f);
                    // An eye of bent brass cradles each frayed fuse end. One or two eyes mark the choice.
                    Pipe(t=>pos+Vector3.up*(.10f-.10f*Mathf.Cos(t*6.283f))+side*(.060f*Mathf.Sin(t*6.283f)),
                        .020f,.020f,12,5,deep?Amber:Enamel,Brass);
                    for(int fibre=0;fibre<3;fibre++)
                    {
                        float fan=(fibre-1)*.06f;
                        Pipe(t=>pos+Vector3.up*(.06f+.22f*t)+side*(fan*t*t)+forward*(.055f*Mathf.Sin(t*4+fan)),
                            .017f,.005f,5,4,fibre==1?Umber:Brass,Yarn);
                    }
                }
            }
        }
        void Braid(int leg,float end,bool singed)
        {
            if(end<.006f) return;
            float turns=leg==2?21:10;
            int rows=Mathf.Max(4,Mathf.CeilToInt(end*turns*7));
            Vector3 axis=Vector3.Cross(Vector3.up,path.Point(leg,1)-path.Point(leg,0)).normalized;
            for(int strand=0;strand<3;strand++)
            {
                float phase=strand*2.0944f;
                Color fiber=strand==0?Umber:strand==1?(singed?Amber:Brass):Yarn;
                Pipe(t=>{
                    float s=t*end,angle=s*turns*6.2832f+phase;
                    return path.Point(leg,s)+axis*(.044f*Mathf.Sin(angle))+
                        Vector3.up*(.016f+.034f*Mathf.Cos(angle));
                },.028f,.026f,rows,5,fiber,strand==0?Umber:(singed?Hot:Yarn));
            }
        }
        void Flame(Vector3 p,bool quiet,float time,float scale)
        {
            float pulse=quiet?0:Mathf.Sin(time*6f)*.035f;
            p.y+=.08f;
            // The crooked outer tongue opens around a smaller pale heart on the near face.
            var facing=Camera.main?Camera.main.transform.position-p:Vector3.back;
            facing.y=0; facing.Normalize();
            var side=Vector3.Cross(Vector3.up,facing);
            Tongue(p,side,facing,scale,pulse,Amber,Hot);
            Tongue(p+facing*(.102f*scale)+Vector3.up*.014f,side,facing,scale*.51f,-pulse,White,new Color(1.7f,1.62f,1.14f));
            if(quiet) return;
            for(int i=0;i<5;i++)
            {
                float t=Mathf.Repeat(time*.82f+i*.203f,1);
                var offset=new Vector3(Mathf.Sin(i*1.8f+t*2)*.16f*t,.20f+.50f*t,Mathf.Cos(i*2+t)*.12f*t);
                Gem(p+offset,new Vector3(.022f,.040f,.020f)*(1-t)*scale,Hot,White);
            }
        }
        void Tongue(Vector3 p,Vector3 side,Vector3 front,float scale,float flutter,Color baseColor,Color tip)
        {
            int start=vertices.Count;
            for(int row=0;row<5;row++)
            {
                float h=row==0?0:row==1?.085f:row==2?.20f:row==3?.34f:.46f+flutter;
                float width=row==0?.068f:row==1?.135f:row==2?.10f:row==3?.045f:.002f;
                float lean=row==2?-.025f:row==3?.025f:row==4?.115f+flutter:0;
                for(int j=0;j<7;j++)
                {
                    float angle=j*.8976f;
                    var n=side*Mathf.Cos(angle)+front*Mathf.Sin(angle);
                    Vertex(p+(Vector3.up*h+side*lean+n*width)*scale,n,Color.Lerp(baseColor,tip,row*.27f));
                    if(row==0) continue;
                    int a=start+(row-1)*7+j,b=start+(row-1)*7+(j+1)%7;
                    Quad(a,b,b+7,a+7);
                }
            }
        }
        void Core(Vector3 p,bool deep,float time,bool quiet)
        {
            float wave=quiet?0:Mathf.Sin(time*2)*.014f;
            float radius=deep?.29f:.20f;
            Gem(p+Vector3.up*.14f,new Vector3(radius,.33f+wave,radius),Amber,White);
            for(int i=0;i<7;i++)
            {
                float a=i*.8976f;
                var offset=new Vector3(Mathf.Cos(a)*radius*.75f,.045f,Mathf.Sin(a)*radius*.75f);
                Gem(p+offset,new Vector3(.092f,.16f+wave,.085f),Brass,Hot);
            }
        }
        void DrawBand(bool deep,float peel,Vector3 hand)
        {
            const int rows=76;
            float front=1-Mathf.SmoothStep(0,1,Mathf.Max(0,peel)/.85f);
            var forward=path.End(deep)-path.Root;
            var side=Vector3.Cross(Vector3.up,forward).normalized;
            float collapse=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,1,peel));
            int start=vertices.Count;
            for(int row=0;row<=rows;row++)
            {
                float t=row/(float)rows;
                var p=path.Band(deep,t);
                float twist=0;
                if(peel>=0 && t>front)
                {
                    float u=(t-front)/Mathf.Max(.0001f,1-front);
                    float gather=Mathf.Clamp01(peel*6);
                    var grip=Vector3.Lerp(path.End(deep),hand,gather);
                    float bow=Mathf.Sin(u*Mathf.PI);
                    var anchor=path.Band(deep,front);
                    float curl=peel*6+u*8;
                    p=Vector3.Lerp(anchor,grip,u)+Vector3.up*(bow*(.45f+gather*.83f))+
                        side*(Mathf.Sin(curl)*bow*.28f);
                    twist=bow*Mathf.Sin(curl)*1.25f;
                }
                p=Vector3.Lerp(p,hand,collapse);
                var tangentSide=Vector3.Cross(Vector3.up,path.Band(deep,t+.009f)-path.Band(deep,t-.009f)).normalized;
                var axis=tangentSide*Mathf.Cos(twist)+Vector3.up*Mathf.Sin(twist);
                float w=(deep?.18f:.13f)*(.85f+.15f*Mathf.Sin(t*23f))*(1-collapse);
                for(int j=0;j<5;j++)
                {
                    float across=(j-2)*.5f;
                    Vertex(p+axis*(w*across)+Vector3.up*(.036f*(1-across*across)),
                        Vector3.up,t%1f<.015f?Brass:j==0?Umber:j==1?Brass:j==2?Yarn:j==3?Amber:Brass);
                    if(row>0 && j>0) Quad(start+(row-1)*5+j-1,start+(row-1)*5+j,start+row*5+j,start+row*5+j-1);
                }
            }
        }
        void Pipe(Func<float,Vector3> sample,float r0,float r1,int steps,int sides,Color baseColor,Color lip)
        {
            int start=vertices.Count;
            var prev=sample(0);
            Vector3 side=Vector3.zero;
            for(int row=0;row<=steps;row++)
            {
                float t=row/(float)steps;
                Vector3 p=sample(t);
                var tangent=(row==steps?p-prev:sample((row+1f)/steps)-p).normalized;
                // Transport the last normal around bends so a curved braid doesn't
                // rotate by a quarter turn where the tangent becomes vertical.
                side-=tangent*Vector3.Dot(side,tangent);
                if(side.sqrMagnitude<.0001f) side=Vector3.Cross(Mathf.Abs(tangent.y)>.92f?Vector3.forward:Vector3.up,tangent);
                side.Normalize();
                var up=Vector3.Cross(tangent,side);
                for(int j=0;j<sides;j++)
                {
                    float angle=j*Mathf.PI*2/sides;
                    var n=side*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                    Vertex(p+n*Mathf.Lerp(r0,r1,t),n,Color.Lerp(baseColor,lip,j==1||j==2?.8f:.16f));
                    if(row>0)
                    {
                        int a=start+(row-1)*sides+j,b=start+(row-1)*sides+(j+1)%sides;
                        Quad(a,b,b+sides,a+sides);
                    }
                }
                prev=p;
            }
        }
        void Gem(Vector3 p,Vector3 r,Color body,Color crown)
        {
            for(int i=0;i<6;i++)
            {
                float a=i*1.0472f,b=(i+1)*1.0472f;
                var v=p+new Vector3(r.x*Mathf.Cos(a),r.y*.2f,r.z*Mathf.Sin(a));
                var w=p+new Vector3(r.x*Mathf.Cos(b),r.y*.2f,r.z*Mathf.Sin(b));
                Face(p+Vector3.up*r.y*1.08f,w,v,crown,i%3==0?crown:body);
                Face(p-Vector3.up*r.y*.45f,v,w,body,body);
            }
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Color tip,Color baseColor)
        {
            int index=vertices.Count;
            var n=Vector3.Cross(b-a,c-a).normalized;
            Vertex(a,n,tip); Vertex(b,n,baseColor); Vertex(c,n,baseColor);
            indices.Add(index); indices.Add(index+1); indices.Add(index+2);
        }
        void Vertex(Vector3 p,Vector3 n,Color c)
        {
            vertices.Add(p); normals.Add(n); colors.Add(c);
        }
        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c); indices.Add(a); indices.Add(c); indices.Add(d);
        }
        void OnDestroy() { if(mesh) Destroy(mesh); }
    }
}
