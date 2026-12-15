using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        Mesh rampMesh;
        MaterialPropertyBlock serviceFinish;
        void FaceDeck(Renderer part)
        {
            if(!basin || Application.isBatchMode) return;
            part.sharedMaterial=YardGround();
            if(serviceFinish==null)
            {
                serviceFinish=new MaterialPropertyBlock();
                serviceFinish.SetFloat("_PackedDeck",2);
            }
            part.SetPropertyBlock(serviceFinish);
        }
        float accessWidth,accessDepth,accessBottom;
        public bool InWorkArea(Vector3 feet)
        {
            return feet.x>=-3.65f && feet.x<=accessWidth+3.65f && feet.z>=-8.65f &&
                feet.z<=accessDepth+2.6f && feet.y>=accessBottom-1.25f;
        }
        void BuildAccess(float width,float depth,float height)
        {
            accessWidth=width; accessDepth=depth; accessBottom=-height;
            Color curb=new Color32(103,127,118,255), brass=new Color32(179,134,71,255);
            void BuildFace(string label,float x,float y,float z,float w,float h,float d,Color tint)
            { FaceDeck(Box(label,x,y,z,w,h,d,tint,true).GetComponent<Renderer>()); }
            BuildFace("Fundament",width*.5f,-height-.45f,depth*.5f,width+10,.9f,depth+15,Ink);
            BuildFace("Nördlicher Betriebssteg",width*.5f,-height*.5f,depth+1,width+6,height,2,curb);
            BuildFace("Östlicher Betriebssteg",width+1.5f,-height*.5f,depth*.5f,3,height,depth,curb);
            if(width>=24 && depth>=12)
            {
                float run=Mathf.Min(height*2.45f,depth-3);
                Ramp(run,height,curb);
                float landing=Mathf.Min(3,depth-run);
                if(depth>run+landing)
                {
                    BuildFace("Westlicher Betriebssteg",-1.5f,-height*.5f,(run+landing+depth)*.5f,3,height,depth-run-landing,curb);
                    float back=run+landing-.038f;
                    Box("Wartungsabschluss",-1.50f,-height+1.42f,back,2.61f,2.75f,.065f,Ink);
                    for(int i=0;i<5;i++)
                        Box("Lüftungslamelle",-1.50f,-height+.30f+i*.18f,back-.048f,2.08f,.074f,.05f,curb);
                    Tablet(WaxLabel.West04,new Vector3(-1.5f,-height+2.18f,back-.045f),1.65f,.486f,.05f,false);
                    foreach(float x in new[]{-2.63f,-.37f})
                        Box("Arbeitsleuchte",x,-height+1.79f,back-.065f,.055f,1.04f,.035f,Cream);
                }
                BuildFace("Stützmauer West",-3.08f,-height*.5f,depth*.5f,.16f,height,depth,curb);
                for(float z=1;z<run;z+=2)
                {
                    float y=-height*z/run;
                    var strip=Box("Rampenmarke",-.34f,y+.016f,z,.50f,.022f,.16f,brass);
                    strip.transform.localRotation=Quaternion.Euler(Mathf.Rad2Deg*Mathf.Atan(height/run),0,0);
                }
                float[] probes={7.125f,15.125f,21.125f,28.625f};
                for(int n=0;n<probes.Length;n++)
                {
                    float z=probes[n];
                    if(z>run) continue;
                    float y=-height*z/run;
                    Box("Probenplakette",-2.98f,y+.85f,z,.055f,.5f,.86f,Teal);
                    for(int j=0;j<=n;j++)
                        Box("Eingelassene Messingmarke",-2.94f,y+.86f,z+(j-n*.5f)*.19f,.025f,.24f,.11f,brass);
                }
            }
            else Box("Westlicher Betriebssteg",-1.5f,-height*.5f,depth*.5f,3,height,depth,curb,true);
            // Solid rail runs span the entire exterior, including the sloped excavation access.
            if(basin)
            {
                BasinRail(new Vector3(-2.92f,0,0),Vector3.forward,depth);
                BasinRail(new Vector3(width+2.92f,0,0),Vector3.forward,depth);
                BasinRail(new Vector3(-3,0,depth+1.88f),Vector3.right,width+6);
            }
            else
            {
                foreach(float x in new[]{-2.92f,width+2.92f})
                {
                    Box("Seitliche Brüstung",x,.46f,depth*.5f,.13f,.92f,depth,Teal,true);
                    Box("Seitlicher Handlauf",x,.99f,depth*.5f,.16f,.065f,depth,brass,true);
                }
                Box("Nordbrüstung",width*.5f,.46f,depth+1.88f,width+6,.92f,.13f,Teal,true);
                Box("Nördlicher Handlauf",width*.5f,.99f,depth+1.88f,width+6,.065f,.16f,brass,true);
            }
            foreach(float x in new[]{3.125f,8.125f,14.125f,23.125f})
            {
                if(x>=width) continue;
                Box("Probenschiene",x,.015f,-.43f,.55f,.025f,.36f,Teal);
                for(int i=-1;i<=1;i++) Box("Schnittmarke",x+i*.12f,.034f,-.43f,.04f,.012f,.21f,brass);
            }
        }
        void Ramp(float run,float height,Color material)
        {
            var a=new Vector3(-3,0,0); var b=new Vector3(0,0,0);
            var c=new Vector3(-3,-height,0); var d=new Vector3(0,-height,0);
            var e=new Vector3(-3,-height,run); var f=new Vector3(0,-height,run);
            Vector3[] corners={a,e,f, a,f,b, a,b,d, a,d,c, a,c,e, b,f,d, c,d,f, c,f,e};
            var triangles=new int[corners.Length]; for(int i=0;i<triangles.Length;i++) triangles[i]=i;
            rampMesh=new Mesh { name="Gegossene Zugangsrampe", vertices=corners, triangles=triangles };
            rampMesh.RecalculateNormals(); rampMesh.RecalculateBounds();
            var obj=new GameObject("Westliche Wartungsrampe");
            obj.layer=8; obj.transform.SetParent(SceneryParent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=rampMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=Paint(material);
            FaceDeck(obj.GetComponent<Renderer>());
            obj.AddComponent<MeshCollider>().sharedMesh=rampMesh;
        }
    }
}
