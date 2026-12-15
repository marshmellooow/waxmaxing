using System;
using System.IO;

namespace WaxMaxing.Domain
{
    // One point occupies four bytes on disk and on the wire. The end of the
    // path is not a teleport target: only the host advances 20 cm per pulse.
    public struct RailPoint
    {
        public readonly int X,Z;
        public RailPoint(int x,int z) { X=x; Z=z; }
        public bool Valid { get { return X>=50 && X<=9950 && Z>=50 && Z<=5950; } }
        public double DistanceTo(int x,int z)
        {
            double dx=X-(double)x,dz=Z-(double)z;
            return Math.Sqrt(dx*dx+dz*dz);
        }
        public void Write(BinaryWriter writer)
        {
            writer.Write((short)X); writer.Write((short)Z);
        }
        public static RailPoint Read(BinaryReader reader)
        {
            return new RailPoint(reader.ReadInt16(),reader.ReadInt16());
        }
    }

    public sealed partial class PadState
    {
        public const int MaxPoints=8, MaxLength=8000, Stride=20;
        readonly RailPoint[] path=new RailPoint[MaxPoints];
        public int RouteCount { get; private set; }
        public int Edition { get; private set; }
        public bool Driving { get { return RouteCount!=0; } }
        public RailPoint Point(int index)
        {
            if(index<0 || index>=RouteCount) throw new ArgumentOutOfRangeException("index");
            return path[index];
        }

        public bool Accepts(RailPoint[] points,int count,bool resuming=false)
        {
            if(points==null || count<0 || count>MaxPoints || count>points.Length || !Placed || Face!=0) return false;
            double distance=0;
            int x=Xcm,z=Zcm;
            for(int i=0;i<count;i++)
            {
                if(!points[i].Valid) return false;
                double length=points[i].DistanceTo(x,z);
                if(length<(resuming && i==0?1:60)) return false;
                distance+=length;
                if(distance>MaxLength) return false;
                x=points[i].X; z=points[i].Z;
            }
            return true;
        }

        internal void Route(RailPoint[] points,int count)
        {
            Edition=Edition==int.MaxValue?0:Edition+1;
            RouteCount=count;
            if(count>0) Array.Copy(points,path,count);
        }

        public RailPoint Next()
        {
            var p=Point(0);
            double distance=p.DistanceTo(Xcm,Zcm);
            if(distance<=Stride+.5) return p;
            return new RailPoint(Xcm+(int)Math.Round((p.X-Xcm)*Stride/distance),
                                 Zcm+(int)Math.Round((p.Z-Zcm)*Stride/distance));
        }

        internal void Step(RailPoint next,int y)
        {
            Xcm=next.X; Zcm=next.Z; Ycm=y;
            if(path[0].X!=Xcm || path[0].Z!=Zcm) return;
            RouteCount--;
            Array.Copy(path,1,path,0,RouteCount);
            if(!Driving) Route(null,0);
        }

        internal void WriteRoute(BinaryWriter writer)
        {
            writer.Write(Edition);
            writer.Write((byte)RouteCount);
            for(int i=0;i<RouteCount;i++) path[i].Write(writer);
        }

        internal bool ReadRoute(BinaryReader reader)
        {
            Edition=reader.ReadInt32();
            RouteCount=reader.ReadByte();
            if(Edition<0 || RouteCount>MaxPoints) return false;
            for(int i=0;i<RouteCount;i++) path[i]=RailPoint.Read(reader);
            return RouteCount==0 || Accepts(path,RouteCount,true);
        }
    }

    public sealed partial class Economy
    {
        public bool GuidePad(string id,int slot,int edition,RailPoint[] points)
        {
            if(BuildStage<6 || !IsOnline(id) || slot<0 || slot>=PadLimit || points==null) return false;
            var pad=pads[slot];
            if(pad.Edition!=edition || !pad.Accepts(points,points.Length) ||
                points.Length==0 && !pad.Driving) return false;
            pad.Route(points,points.Length);
            return true;
        }

        // Height and support come from the authoritative wax volume, never from a guest.
        internal bool DrivePad(int slot,int y,bool supported)
        {
            if(BuildStage<6 || slot<0 || slot>=PadLimit || PadRoom(slot)==0) return false;
            var pad=pads[slot];
            if(!pad.Driving) return false;
            var next=pad.Next();
            if(!supported || !ValidMount(next.X,y,next.Z,0) || Math.Abs((long)y-pad.Ycm)>85)
            {
                pad.Route(null,0);
                return false;
            }
            pad.Step(next,y);
            return true;
        }
    }
}
