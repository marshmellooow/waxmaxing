using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        void BuildArcadeMarquee()
        {
            const float middle=22.30f, rear=-6.63f;
            var oxblood=new Color32(111,55,44,255);
            var copper=new Color32(177,113,62,255);
            var enamel=new Color32(32,76,72,255);
            foreach(float x in new[]{middle-2.82f,middle+2.82f})
            {
                Box("Gusseiserne Säule",x,2.28f,rear,.17f,4.56f,.21f,enamel);
                Box("Säulenfuß",x,.22f,rear,.31f,.44f,.32f,Ink);
                Box("Messingkapitell",x,4.54f,rear,.31f,.10f,.33f,copper);
            }
            Box("Rückwand der Spielhalle",middle,1.42f,rear-.30f,5.80f,2.84f,.11f,enamel);
            for(int i=-6;i<=6;i++)
                Box("Sicke im Blech",middle+i*.435f,1.42f,rear-.222f,.048f,2.72f,.04f,Ink);
            Box("Emaillierter Schildkörper",middle,3.78f,rear,5.72f,1.90f,.24f,oxblood);
            Box("Kupfergesims",middle,4.75f,rear+.01f,5.91f,.12f,.34f,copper);
            Box("Sockelleiste",middle,2.82f,rear+.01f,5.83f,.09f,.31f,copper);

            var print=Part("Siebdruck Glücksgießerei",PrimitiveType.Quad,
                new Vector3(middle,3.78f,rear+.128f),new Vector3(5.61f,1.87f,1),Cream);
            print.transform.localRotation=Quaternion.Euler(0,180,0);
            var face=print.GetComponent<Renderer>();
            face.sharedMaterial=wordmarkPrint;
            var ink=new MaterialPropertyBlock();
            ink.SetTexture("_MainTex",Resources.Load<Texture2D>("WaxPrint/Gluecksgiesserei"));
            face.SetPropertyBlock(ink);
            face.shadowCastingMode=ShadowCastingMode.Off;
            face.receiveShadows=false;

            Box("Linoleum vor den Automaten",middle,.013f,-4.85f,5.75f,.024f,2.68f,oxblood);
            foreach(float z in new[]{-3.56f,-3.64f,-6.05f})
                Box("Eingelegte Messinglinie",middle,.028f,z,5.62f,.006f,.023f,copper);

            Box("Wegweiser am Gleis",6.78f,.94f,-4.50f,.09f,1.83f,.09f,Ink);
            Tablet(WaxLabel.Spielhalle,new Vector3(6.78f,1.81f,-4.49f),1.57f,.396f,.087f);
        }
    }
}
