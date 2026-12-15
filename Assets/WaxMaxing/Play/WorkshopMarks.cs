using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        sealed class WorkMark
        {
            public string worker;
            public Transform root, pin, wax;
            public LineRenderer ring;
            public float born;
        }
        readonly WorkMark[] marks=new WorkMark[4];
        Material markInk;
        internal const float MarkLifetime=4;

        WorkMark NewWorkMark()
        {
            var root=new GameObject("Arbeitsmarkierung").transform;
            root.SetParent(transform,false);
            var wax=Turned("Wachsplombe",root,Vector3.zero,Coral,13,
                0,.008f,.205f,.009f,.214f,.02f,.182f,.049f,.121f,.059f,0,.060f);
            var ring=new GameObject("Gussrand der Markierung").AddComponent<LineRenderer>();
            ring.transform.SetParent(root,false); ring.transform.localPosition=Vector3.up*.032f;
            ring.useWorldSpace=false; ring.loop=true; ring.positionCount=32;
            if(!markInk) markInk=new Material(Resources.Load<Shader>("LaunchVapour")){name="Heller Wachssaum"};
            ring.sharedMaterial=markInk;
            ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; ring.receiveShadows=false;
            for(int i=0;i<ring.positionCount;i++)
            {
                float a=i*2*Mathf.PI/ring.positionCount;
                ring.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.165f);
            }
            var pin=Turned("Lot der Arbeitsmarke",root,Vector3.zero,Sun,12,
                0,.045f,.025f,.077f,.026f,.33f,.050f,.341f,.047f,.356f,0,.357f);
            Turned("Werkstattwimpel",pin,new Vector3(0,.35f,0),Coral,8,
                0,0,.072f,.108f,.089f,.155f,.069f,.201f,.037f,.226f,0,.234f);
            Turned("Messingband am Wimpel",pin,new Vector3(0,.35f,0),Cream,8,
                .078f,.128f,.089f,.14f,.092f,.155f,.088f,.165f,.081f,.172f);
            return new WorkMark{root=root,wax=wax,pin=pin,ring=ring};
        }

        public void MarkSpot(string worker,Vector3 point,Vector3 normal)
        {
            if(Application.isBatchMode) return;
            int slot=0;
            for(int i=0;i<marks.Length;i++)
            {
                if(marks[i]!=null && marks[i].worker==worker) { slot=i; break; }
                if(marks[slot]!=null && (marks[i]==null || marks[i].born<marks[slot].born)) slot=i;
            }
            var mark=marks[slot]??(marks[slot]=NewWorkMark());
            mark.worker=worker; mark.born=Time.time;
            mark.root.SetPositionAndRotation(point+normal*.008f,Quaternion.FromToRotation(Vector3.up,normal));
            mark.root.gameObject.SetActive(true);
            PoseMark(mark,0,ShiftPrefs.GetInt("look.steadyLight",0)!=0);
        }

        static void PoseMark(WorkMark mark,float age,bool still)
        {
            if(age>=MarkLifetime) { mark.root.gameObject.SetActive(false); return; }
            float set=still?1:Mathf.SmoothStep(0,1,age/.24f);
            float returnToWax=still?1:1-Mathf.SmoothStep(0,1,(age-3.65f)/.35f);
            float pulse=Mathf.Clamp01(age/.68f);
            mark.pin.localPosition=Vector3.up*((1-set)*.42f+.025f);
            mark.pin.localScale=new Vector3(1,.60f+.40f*set,1)*returnToWax;
            mark.wax.localScale=Vector3.one*((.18f+.82f*set)*returnToWax);
            bool casting=!still && pulse<1;
            if(mark.ring.gameObject.activeSelf!=casting) mark.ring.gameObject.SetActive(casting);
            if(casting)
            {
                mark.ring.transform.localScale=Vector3.one*(1+2.4f*pulse);
                mark.ring.startWidth=mark.ring.endWidth=.038f*(1-.75f*pulse);
                var color=Color.Lerp(Sun,Cream,pulse);
                color.a=1-Mathf.SmoothStep(0,1,pulse);
                mark.ring.startColor=mark.ring.endColor=color;
            }
        }

        internal void MoveWorkMarks(float now,bool still)
        {
            foreach(var mark in marks)
                if(mark!=null && mark.root.gameObject.activeSelf) PoseMark(mark,now-mark.born,still);
        }
        void HideWorkMarks()
        {
            foreach(var mark in marks) if(mark!=null) mark.root.gameObject.SetActive(false);
        }
    }
}
