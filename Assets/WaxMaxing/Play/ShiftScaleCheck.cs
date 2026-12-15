using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool scaleCheck;
        IEnumerator RunScaleCheck()
        {
            yield return null;
            try
            {
                CheckScaledDig();
                Debug.Log("WAX_SCALE_PASS cells="+field.Width*field.Height*field.Depth+" chunks="+
                    field.ChunksX*field.ChunksY*field.ChunksZ+" tool="+CheckAccount.ToolTier+
                    " jet_seconds="+CheckAccount.JetSeconds+" research="+economy.Phase+" snapshot_bytes="+Capture().Length);
                Application.Quit(0);
            }
            catch(Exception e) { Debug.LogError("WAX_SCALE_FAIL "+e); Application.Quit(9); }
        }
        void CheckScaledDig()
        {
            VerifyShift(Stage>=4,"Scale check requires a full-size dig site.");
            StartOwner();
            VerifyShift(playing && field.Width==400 && field.Depth==(Stage>=6?240:200) && field.Height==(Stage>=6?80:48),"Invalid full world dimensions.");
            var id=net.LocalPlayerId;
            // Domain-only economic fixture for the midgame; no claim about the time needed to earn it.
            int loads=Stage>=5?300:215;
            for(int load=0;load<loads;load++)
            {
                economy.CreditWax(id,load<190?0:1,24000); economy.Deposit(id); economy.Tick(20000);
            }
            Debug.Log("WAX_SCALE_FIXTURE modeled_earnings=false granted_milliWU="+loads*24000);
            WalkCheck(Workshop.Terminal.x,-3.95f);
            foreach(var offer in new[]{UpgradeId.Scraper,UpgradeId.Edge1,UpgradeId.Shovel,UpgradeId.Lighter,
                UpgradeId.Run1,UpgradeId.Jump1,UpgradeId.Pad1,UpgradeId.HotTool,UpgradeId.Jet1})
            {
                Send(Act.Buy,(int)offer);
                VerifyShift(economy.Has(id,offer),"Midgame purchase failed: "+offer);
            }
            CheckSouthDeck(); WalkCheck(3f,-.48f);
            var target=new Vector3(3.125f,-.01f,.625f);
            rig.Eye.transform.LookAt(target); Send(Act.PlacePad,0);
            VerifyShift(economy.Pads[0].Placed,"Pad failed to mount at exposed surface.");
            long before=economy.Extracted(0);
            for(int i=0;i<16;i++) TickPads(250);
            var pad=economy.Pads[0];
            int stored=pad.Stored;
            VerifyShift(stored>0 && stored<=3200 && economy.Extracted(0)==before+stored,"Pad density income mismatch.");
            Send(Act.PackPad,0);
            VerifyShift(pad.Placed && pad.Stored==stored,"Packing a charged pad destroyed its cargo.");
            Send(Act.CollectPad,0);
            VerifyShift(pad.Stored==0 && CheckAccount.Inventory==stored && economy.Extracted(0)==before+stored,
                "Pad harvest was lost or counted twice.");
            Send(Act.PackPad,0);
            VerifyShift(!pad.Placed,"Empty pad could not be packed.");
            WalkCheck(4.1f,-.48f);
            rig.Eye.transform.LookAt(new Vector3(4.125f,-.01f,.625f)); Send(Act.PlacePad,0);
            VerifyShift(pad.Placed && pad.Xcm>380,"A packed pad could not move to a new site.");
            TickPads(250); int savedCargo=pad.Stored;
            VerifyShift(savedCargo>0,"Relocated pad has no material.");
            rig.Eye.transform.LookAt(new Vector3(4.5f,0,.6f)); Equip(4); Send(Act.Cut,4);
            VerifyShift(CheckAccount.Inventory>stored,"No confirmed yield from the purchased hot tool.");
            int sampleX=40, sampleRow=field.ZeroRow-1;
            while(sampleRow>0 && field.MaterialAt(sampleX,sampleRow,0)!=1) sampleRow--;
            float sampleHeight=(sampleRow+.5f-field.ZeroRow)*WaxField.Cell;
            var soft=field.Cut(10.1f,sampleHeight,-.25f,0,0,1,0,100);
            var tough=field.Cut(10.1f,sampleHeight,-.25f,0,0,1,4,100,CheckAccount.Hardness(4));
            VerifyShift(soft.Status==WaxCutStatus.TooHard && tough.MilliWu==100,"Hard-layer gate failure.");
            economy.CreditWax(id,tough.Material,tough.MilliWu);
            TestJetAuthority(id);
            var state=Capture();
            VerifyShift(Save(),"Scale save failed."); EndSession(); StartOwner();
            VerifyShift(Capture().SequenceEqual(state) && economy.Pads[0].Stored==savedCargo,"Scale restore changed state.");
            var rejoined=ReadSnapshot(state,out var book);
            VerifyShift(rejoined.Capture().SequenceEqual(field.Capture()) && book.Encode().SequenceEqual(economy.Encode()),
                "Large-world late-join snapshot differs from host.");
        }
        void TestJetAuthority(string id)
        {
            var visitor=new Visitor();
            var pose=new Pose { Number=1, Feet=Workshop.Spawn, Tool=4 };
            visitor.Seen=Time.unscaledTime-.125f;
            VerifyShift(Place(id,visitor,pose),"Rejected grounded profile.");
            // The new hand rig distributes the aim over the shoulder, elbow
            // and wrist in the pose pass. Compare the finished tool to the
            // resting cuff, as in the fitting-room range-of-motion test.
            visitor.Stride.AdvancePose(.00001f,0);
            var cuff=visitor.Stride.Hands.Cuff;
            pose.Number++; pose.Yaw=24; pose.Pitch=-18;
            VerifyShift(Place(id,visitor,pose),"Rejected grounded sideways glance.");
            AdvanceVisitorFacing(visitor,.25f);
            visitor.Stride.AdvancePose(.00001f,0);
            VerifyShift(Quaternion.Angle(visitor.Model.transform.rotation,Quaternion.identity)<.1f &&
                Vector3.Angle(visitor.Hand.forward,cuff*pose.Aim)<.1f,
                "A sideways glance moved the feet or lost the camera pitch.");
            pose.Number++; pose.Yaw=100;
            VerifyShift(Place(id,visitor,pose),"Rejected standing turn.");
            AdvanceVisitorFacing(visitor,1f/60);
            VerifyShift(Mathf.Abs(Mathf.DeltaAngle(visitor.Model.transform.eulerAngles.y,4f))<.1f,
                "A quick camera turn snapped the whole worker.");
            AdvanceVisitorFacing(visitor,.5f);
            VerifyShift(Mathf.Abs(Mathf.DeltaAngle(visitor.Model.transform.eulerAngles.y,68f))<.1f,
                "The torso did not settle behind the gaze.");
            pose.Thrusting=true;
            for(int step=0;step<23;step++)
            {
                visitor.Seen=Time.unscaledTime-.125f; pose.Number++; pose.Feet+=Vector3.up*.44f;
                VerifyShift(Place(id,visitor,pose),"Rejected legitimate jet movement at sample "+step);
            }
            bool refused=false;
            for(int i=0;i<5 && !refused;i++)
            {
                visitor.Seen=Time.unscaledTime-.125f; pose.Number++; pose.Feet+=Vector3.up*.44f;
                refused=!Place(id,visitor,pose);
            }
            VerifyShift(refused,"Unlimited jet flight accepted.");
            if(visitor.Model) Destroy(visitor.Model);
        }
    }
}
