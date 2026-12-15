using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        void BuildLocker(FindView box,DigFind find)
        {
            var root=box.Root;
            WorkerToolModels.Scenery("LotteryCase",root);
            box.Hinge=new GameObject("Deckelscharnier").transform;
            box.Hinge.SetParent(root,false); box.Hinge.localPosition=new Vector3(0,.107f,-.216f);
            var lid=WorkerToolModels.Scenery("LotteryLid",box.Hinge).transform;
            lid.localPosition=-box.Hinge.localPosition;
            box.Lever=WorkerToolModels.Scenery("LotteryLever",root).transform;
            box.Lever.localPosition=new Vector3(.464f,0,0);
            box.Marks=new Transform[3];
            box.Reels=new Transform[3];
            for(int i=0;i<3;i++)
            {
                var reel=box.Reels[i]=WorkerToolModels.Scenery("LotteryReel",root).transform;
                reel.localPosition=new Vector3((i-1)*.145f,-.038f,.237f);
                reel.localRotation=Quaternion.Euler(60*i,0,0);
                var token=WorkerToolModels.Scenery("MintCoin",root);
                token.SetActive(false); box.Marks[i]=token.transform;
            }
            box.StakeFoot=site.SurveyStake(find);
            var stake=WorkerToolModels.Scenery("SurveyStake",transform).transform;
            stake.position=Vector(box.StakeFoot); stake.rotation=Quaternion.Euler(0,find.Id*23,0);
            box.Stake=stake;
            box.Plumb=WorkerToolModels.Scenery("PlumbBob",stake).transform;
            box.Plumb.localPosition=new Vector3(0,.788f,0);
            box.Sway=find.Id*1.93f;
        }

        static void PoseLocker(FindView obj,float age,bool calm)
        {
            float pull=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.45f));
            obj.Lever.localRotation=Quaternion.Euler(calm?0:105*pull,0,0);
            for(int i=0;i<obj.Reels.Length;i++)
            {
                float t=Mathf.Clamp01(age/(1.18f+.49f*i));
                float spin=1-Mathf.Pow(1-t,2.5f);
                float settle=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.89f,1,t));
                obj.Reels[i].localRotation=Quaternion.Euler(calm?0:Mathf.Lerp(i*60,360*(2+i),spin)+settle*8,0,0);
            }
        }
    }
}
