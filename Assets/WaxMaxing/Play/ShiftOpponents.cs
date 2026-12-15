using System;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly string[] RivalNames={"Dein Geist","Leni","Bruno"};
        static readonly WorkerLook[] StaffLooks={default,new WorkerLook(1,1,3,2,4),new WorkerLook(0,4,0,5,6)};
        static string StaffModel(int pilot)=>pilot==0?null:"Operator"+RivalNames[pilot];
        readonly TrialEcho[,] staff=new TrialEcho[2,Trails.Length];
        int opponent;
        bool opponentsRead;
        TrialEcho opponentLine;
        Vector3 echoFeet;
        Color RivalColor=>opponent==1?new Color32(255,172,46,255):opponent==2?new Color32(213,152,255,255):new Color32(127,220,255,255);

        void ReadOpponents()
        {
            if(opponentsRead) return;
            for(int pilot=1;pilot<=2;pilot++)
            for(int track=0;track<Trails.Length;track++)
            {
                var bytes=Resources.Load<TextAsset>("Werksrennen/"+RivalNames[pilot]+(track+1));
                if(bytes) staff[pilot-1,track]=TrialEcho.Decode(bytes.bytes,track,Trails[track].Seed);
            }
            opponentsRead=true;
            if(visualCheck) return;
            showEcho=ShiftPrefs.GetInt("race.echo",1)!=0;
            opponent=Mathf.Clamp(ShiftPrefs.GetInt("race.opponent",Array.Exists(lines,l=>l!=null)?0:1),0,2);
            if(!OpponentReady(opponent)) opponent=0;
        }

        bool OpponentReady(int index)
        {
            if(index==0) return true;
            for(int i=0;i<Trails.Length;i++) if(staff[index-1,i]==null) return false;
            return true;
        }

        TrialEcho Challenger(int index)=>opponent==0?lines[index]:staff[opponent-1,index];

        void CycleOpponent(int direction)
        {
            int pick=showEcho?opponent:3;
            do pick=(pick+direction+4)%4;
            while(pick!=3 && !OpponentReady(pick));
            showEcho=pick!=3; opponent=showEcho?pick:0;
            if(visualCheck) return;
            ShiftPrefs.SetInt("race.echo",showEcho?1:0);
            ShiftPrefs.SetInt("race.opponent",opponent);
            ShiftPrefs.Save();
        }

        void OpponentChoice(float x,float y)
        {
            Write(x+4,y,234,25,"RENNGEIST",caption);
            if(Button(x,y+30,41,43,"‹")) CycleOpponent(-1);
            string label=!showEcho?"Ohne Geist":opponent==0?"Dein Rekord":opponent==1?"Leni  ·  Leicht":"Bruno  ·  Profi";
            if(Button(x+46,y+30,151,43,label)) CycleOpponent(1);
            if(Button(x+202,y+30,41,43,"›")) CycleOpponent(1);
        }

        void EchoMark(Vector2 p)
        {
            var old=GUI.matrix;
            WaxInterface.RotateAbout(p,45);
            CastFace(new Rect(p.x-5,p.y-5,10,10),Dark,1.3f);
            CastFace(new Rect(p.x-3.5f,p.y-3.5f,7,7),RivalColor,1.1f);
            GUI.matrix=old;
        }
    }
}
