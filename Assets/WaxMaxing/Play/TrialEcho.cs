using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // One racing line per course. Time is simulation time so a paused run cannot
    // accumulate drift. The ghost is presentation only, with no physics or inputs.
    internal sealed class TrialEcho
    {
        internal struct Pose
        {
            public Vector3 Feet;
            public float Yaw,Pitch;
            public int Score;
            public byte Actions;
            internal static Pose Between(Pose from,Pose to,float t)
            {
                return new Pose{
                    Feet=Vector3.Lerp(from.Feet,to.Feet,t),
                    Yaw=Mathf.LerpAngle(from.Yaw,to.Yaw,t), Pitch=Mathf.Lerp(from.Pitch,to.Pitch,t),
                    Score=t>=1?to.Score:from.Score, Actions=t>=1?to.Actions:from.Actions
                };
            }
        }

        const int SamplesPerSecond=10, Count=ExpressShift.Seconds*SamplesPerSecond+1;
        const int Signature=0x31524D57, DigestSize=32;
        // Header, then position, aim, score and action bits, followed by SHA-256.
        const int Length=12+Count*25+DigestSize;
        readonly Pose[] frames=new Pose[Count];
        float[] travelled;
        internal const int LastFrame=Count-1;
        internal static float FrameTime(int index)=>index/(float)SamplesPerSecond;
        internal Pose Frame(int index)=>frames[Mathf.Clamp(index,0,LastFrame)];
        int written;
        Pose last;
        double lastTime;
        byte pending;
        public int Score => frames[Count-1].Score;

        public void Record(double time,Pose pose)
        {
            if(time<0 || written>=Count) return;
            pending|=(byte)(pose.Actions&6);
            if(written>0 && Math.Abs(time*SamplesPerSecond-(written-1))<1e-6)
            {
                pose.Actions|=(byte)(frames[written-1].Actions&6);
                frames[written-1]=pose;
                pending=0;
            }
            if(written==0) last=pose;
            while(written<Count && written<=time*SamplesPerSecond+1e-6)
            {
                double next=(double)written/SamplesPerSecond;
                float mix=time<=lastTime?1:Mathf.Clamp01((float)((next-lastTime)/(time-lastTime)));
                var value=Pose.Between(last,pose,mix);
                value.Actions=(byte)((value.Actions&1)|pending);
                pending=0;
                frames[written++]=value;
            }
            lastTime=time;
            last=pose;
        }

        public Pose At(double elapsed,out int frame)
        {
            float t=Mathf.Clamp((float)(elapsed*SamplesPerSecond),0,Count-1);
            frame=(int)t;
            return Pose.Between(frames[frame],frames[Math.Min(Count-1,frame+1)],t-frame);
        }

        // Derive a continuous step phase from the actual line so scrubbing or
        // changing playback speed never makes the actor skate across the wax.
        internal float DistanceAt(float elapsed)
        {
            if(travelled==null)
            {
                travelled=new float[Count];
                for(int i=1;i<Count;i++)
                {
                    var step=frames[i].Feet-frames[i-1].Feet;
                    step.y=0;
                    travelled[i]=travelled[i-1]+Mathf.Min(1.3f,step.magnitude);
                }
            }
            float t=Mathf.Clamp(elapsed*SamplesPerSecond,0,LastFrame);
            int j=(int)t;
            return Mathf.Lerp(travelled[j],travelled[Mathf.Min(LastFrame,j+1)],t-j);
        }

        internal float ContactClock(float time,int mask,float contact)
        {
            int first=Mathf.Clamp(Mathf.FloorToInt((time+contact)*SamplesPerSecond),0,LastFrame);
            for(int i=first;i>=Mathf.Max(0,first-10);i--)
                if((frames[i].Actions&mask)!=0) return Mathf.Clamp01(time-FrameTime(i)+contact);
            return 1;
        }

        public void Save(string path,int course,int seed)
        {
            if(written!=Count) throw new InvalidDataException("Unvollständige Fahrt.");
            var bytes=new byte[Length];
            using(var output=new BinaryWriter(new MemoryStream(bytes,true)))
            {
                output.Write(Signature); output.Write(course); output.Write(seed);
                foreach(var pose in frames)
                {
                    output.Write(pose.Feet.x); output.Write(pose.Feet.y); output.Write(pose.Feet.z);
                    output.Write(pose.Yaw); output.Write(pose.Pitch);
                    output.Write(pose.Score); output.Write(pose.Actions);
                }
            }
            using(var sha=SHA256.Create())
                Buffer.BlockCopy(sha.ComputeHash(bytes,0,Length-DigestSize),0,bytes,Length-DigestSize,DigestSize);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp=path+"."+Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(path)) File.Replace(temp,path,path+".bak");
                else File.Move(temp,path);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }

        public static TrialEcho Load(string path,int course,int seed)
        {
            TrialEcho best=null;
            foreach(string file in new[]{path,path+".bak"})
            {
                try
                {
                    if(!File.Exists(file) || new FileInfo(file).Length!=Length) continue;
                    byte[] data=File.ReadAllBytes(file);
                    if(data.Length!=Length) continue;
                    var line=Decode(data,course,seed);
                    if(line!=null && (best==null || line.Score>best.Score)) best=line;
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
                { Debug.LogWarning("Rekordfahrt nicht lesbar. "+e.Message); }
            }
            return best;
        }

        internal static TrialEcho Decode(byte[] data,int course,int seed)
        {
            if(data==null || data.Length!=Length) return null;
            using(var sha=SHA256.Create())
            {
                var hash=sha.ComputeHash(data,0,Length-DigestSize);
                for(int i=0;i<hash.Length;i++) if(hash[i]!=data[Length-DigestSize+i]) return null;
            }
            var replay=new TrialEcho();
            using(var input=new BinaryReader(new MemoryStream(data,false)))
            {
                if(input.ReadInt32()!=Signature || input.ReadInt32()!=course || input.ReadInt32()!=seed) return null;
                int score=0;
                for(int i=0;i<Count;i++)
                {
                    var value=new Pose {
                        Feet=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()),
                        Yaw=input.ReadSingle(), Pitch=input.ReadSingle(), Score=input.ReadInt32(),Actions=input.ReadByte()
                    };
                    if(!(value.Feet.x>=-10 && value.Feet.x<=110 && value.Feet.z>=-14 && value.Feet.z<=70 &&
                        Mathf.Abs(value.Feet.y)<128 && Mathf.Abs(value.Yaw)<=720 && Mathf.Abs(value.Pitch)<=91 &&
                        value.Score>=score && value.Score<1000000 && value.Actions<8)) return null;
                    score=value.Score;
                    replay.frames[i]=value;
                }
            }
            replay.written=Count;
            return replay;
        }
    }
}
