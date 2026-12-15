using System.IO;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // A cut is one ordered transaction. Neither the host nor a spectator
        // should ever see wax vanish before the collector receives its weight.
        struct CutReceipt
        {
            public byte[] Delta;
            public Economy Balances;
            public Vector3 Point;
            public string Maker;
            public int Material,Tool,Amount,Blooms,Band;
            public bool Fan,Sunburst;
            public CurlUpdate Curl;
            public int[] Fracture;
        }

        static byte[] WriteContact(string id,WaxCutResult hit,int tool,bool fan,int blooms,CurlUpdate curl,int band,byte[] balances)
        {
            return Packet(w=>{
                w.Write((byte)Change.Contact);
                PutBlob(w,hit.Delta); PutBlob(w,balances);
                WritePoint(w,new Vector3(hit.X,hit.Y,hit.Z)); w.Write((byte)hit.Material); w.Write((byte)tool); w.Write(id);
                if(Stage>=6)
                {
                    w.Write(checked((ushort)hit.MilliWu)); w.Write((byte)blooms); w.Write(fan); w.Write((byte)band);
                    w.Write(hit.Sunburst);
                    WriteCurlChange(w,curl);
                    w.Write((byte)(hit.Fracture?.Length??0));
                    if(hit.Fracture!=null) foreach(int cell in hit.Fracture) w.Write(cell);
                }
            });
        }

        static CutReceipt ReadContact(BinaryReader r)
        {
            var c=new CutReceipt {
                Delta=GetBlob(r,8192),Balances=Economy.Decode(GetBlob(r,Economy.MaxEncoded)),
                Point=ReadPoint(r),Material=r.ReadByte(),Tool=r.ReadByte(),Maker=r.ReadString()
            };
            if(Stage>=6)
            {
                c.Amount=r.ReadUInt16(); c.Blooms=r.ReadByte(); c.Fan=r.ReadBoolean(); c.Band=r.ReadByte();
                c.Sunburst=r.ReadBoolean();
                c.Curl=ReadCurlChange(r,c.Balances);
                int count=r.ReadByte();
                if(count>0) c.Fracture=ReadBreak(r,count,c);
            }
            EndOfPacket(r);
            if(c.Material>=Economy.MaterialCount || c.Tool>=ToolNames.Length || c.Blooms>3 ||
                c.Maker.Length!=0 && !c.Balances.IsOnline(c.Maker) ||
                c.Sunburst && (c.Fan || c.Tool==3 || c.Maker.Length==0 || c.Amount==0) ||
                c.Band>RollingPass.Released || c.Band!=0 && (c.Amount==0 || c.Tool==3 ||
                c.Maker.Length==0 || c.Fan!=(c.Band==RollingPass.Released)))
                throw new InvalidDataException("Ungültige Rückmeldung vom Abbau.");
            return c;
        }

        static int[] ReadBreak(BinaryReader r,int count,CutReceipt c)
        {
            if(count>WaxField.PlateLimit || c.Tool==3 || c.Maker.Length==0 || c.Delta.Length<16 ||
                (c.Delta.Length-16)%9!=0) throw new InvalidDataException("Ungültige Bruchkante.");
            int sum=0;
            var cells=new int[count];
            for(int i=0;i<count;i++)
            {
                int packed=cells[i]=r.ReadInt32(),id=packed>>8;
                sum+=packed&255;
                if((uint)id>=WaxField.DuneWidth*WaxField.DuneHeight*WaxField.DuneDepth ||
                    (packed&255)==0 || sum>=c.Amount) throw new InvalidDataException("Ungültige Bruchmenge.");
                for(int j=0;j<i;j++)
                    if((cells[j]>>8)==id) throw new InvalidDataException("Doppelter Bruch.");
                bool cleared=false;
                for(int k=16;k<c.Delta.Length;k+=9)
                    if(System.BitConverter.ToInt32(c.Delta,k)==id && c.Delta[k+4]==0) { cleared=true; break; }
                if(!cleared) throw new InvalidDataException("Abbruch ohne Dichteänderung.");
            }
            return cells;
        }

        void ApplyContact(CutReceipt c)
        {
            ConfirmRoster(c.Balances);
            if(c.Delta.Length>=12 && System.BitConverter.ToInt32(c.Delta,8)<=field.Revision) return;
            if(!field.ApplyDelta(c.Delta)) { net.RequestSnapshot(); return; }
            AcceptBalance(c.Balances);
            ReceiveCurl(c.Curl,c.Maker);
            if(c.Maker==net.LocalPlayerId) MarkLocalWork(c.Tool!=3 && c.Amount>0,c.Tool);
            else if(peers.TryGetValue(c.Maker,out var actor) && actor.Stride) actor.Stride.ConfirmStroke(c.Tool);
            surface.FeedbackAt(c.Point.x,c.Point.y,c.Point.z,c.Material,c.Tool,sound:Stage<6 || c.Maker.Length!=0,
                worker:ContactSource(c.Maker),blade:!c.Fan && c.Maker.Length!=0?c.Balances.Get(c.Maker).Blade:default,
                sweep:c.Fan,sunburst:c.Sunburst,local:c.Maker==net.LocalPlayerId);
            if(Stage<6) return;
            GoldContact(c.Maker,c.Point,c.Material,c.Tool,c.Amount,c.Fan,c.Blooms);
            ShowRoll(c.Maker,c.Point,c.Material,c.Tool,c.Band,c.Fan);
            if(c.Fracture!=null) ShowBreak(c.Maker,c.Fracture,c.Material);
            if(c.Sunburst) ShowSun(c.Maker,c.Point,c.Delta,c.Material,c.Amount);
        }
    }
}
