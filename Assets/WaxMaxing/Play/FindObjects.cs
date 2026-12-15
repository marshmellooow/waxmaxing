using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    internal static class FindObjects
    {
        internal static readonly Color Ivory=new Color32(255,222,155,255),Aqua=new Color32(76,180,170,255);
        static Transform Group(string name,Transform parent)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        internal static Transform Pastille(Transform parent,PocketWax wax)
        {
            string model=wax==PocketWax.Glide?"GlideSeal":wax==PocketWax.Split?"SplitSeal":"BellSeal";
            return WorkerToolModels.Scenery(model,parent).transform;
        }

        internal static Transform Tape(Transform parent,Transform[] reels)
        {
            var tape=WorkerToolModels.Scenery("RadioTape",parent).transform;
            for(int i=0;i<2;i++)
            {
                var reel=WorkerToolModels.Scenery("TapeReel",tape).transform;
                reel.localPosition=new Vector3(i==0?-.127f:.127f,.091f,.004f);
                reels[i]=reel;
            }
            return tape;
        }
        internal static LineRenderer Loop(Workshop site,Transform parent,string label,Color color,int count)
        {
            var line=Group(label,parent).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=site.Paint(color);line.loop=true;line.useWorldSpace=true;line.positionCount=count;
            line.startWidth=line.endWidth=.035f;line.numCornerVertices=1;line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;line.enabled=false;return line;
        }
    }
}
