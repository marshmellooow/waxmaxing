using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        static void BuildCapsule(FindView obj,int pilot)
        {
            obj.Cradle=WorkerToolModels.Scenery("PostEgg",obj.Root).transform;
            obj.Capsule=new GameObject("Scharnier der Postkapsel").transform;
            obj.Capsule.SetParent(obj.Root,false);
            obj.Capsule.localPosition=new Vector3(0,.013f,-.163f);
            var cap=WorkerToolModels.Scenery("PostLid",obj.Capsule).transform;
            cap.localPosition=-obj.Capsule.localPosition;
            obj.Passenger=obj.Root.gameObject.AddComponent<PostBee>();
            obj.Passenger.Build(pilot);
            obj.Passenger.Body.gameObject.SetActive(false);
        }

        static void PoseCapsule(FindView obj,float age,bool calm)
        {
            float t=age/(calm?2:3.47f);
            float lockTurn=Ease(0,.17f,t);
            float opening=Ease(.086f,.27f,t);
            float firstFlight=Ease(.15f,.41f,t);
            float leave=Ease(.7f,1,t);
            float weight=1-Ease(.69f,.96f,t);
            float turn=calm?0:Mathf.Sin(Mathf.PI*2*lockTurn);
            obj.Capsule.localRotation=Quaternion.Euler(-121*opening+5*turn,0,0);
            var passenger=obj.Passenger;
            var body=passenger.Body;
            float beats=calm?0:Mathf.Sin(age*5.31f);
            body.localPosition=Vector3.up*(firstFlight*(.459f+beats*.035f)+leave*(calm?.21f:1.75f))+
                Vector3.forward*(firstFlight*.09f-leave*.92f)+Vector3.right*(calm?0:.18f*firstFlight*beats);
            body.localScale=Vector3.one*(.061f+.91f*firstFlight)*(1-Ease(.86f,1,t));
            body.localRotation=Quaternion.Euler(6-7*beats,-25*beats+162*leave,beats*9);
            passenger.Flap(age,calm);
            // Keep the emerging passenger at full size while the halves sink away.
            obj.Root.position=obj.Home+Vector3.up*(.08f*opening-.17f*(1-weight));
            obj.Capsule.localScale=Vector3.one*weight;
            obj.Cradle.localScale=Vector3.one*weight;
            if(t<1) return;
            obj.Root.gameObject.SetActive(false);
            obj.OpenedAt=-1;
        }
    }
}
