using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace WaxMaxing.Play
{
    // One print sheet and a timed list of stamps. No video decoder, scene change or
    // extra camera. The unpainted part of the R exposes the running title underneath.
    internal sealed class StudioOpening : IDisposable
    {
        const int Fps=60, Frames=270, LoadFrame=124, LastHold=221;
        const float Width=1920, Height=1080;
        struct Stamp
        {
            public Rect Bounds, Uv;
            public Color32 Ink;
            public float Angle;
        }
        struct Frame
        {
            public Rect Window;
            public byte Black;
            public Stamp[] Stamps;
        }
        readonly Frame[] film=new Frame[Frames];
        Texture2D sheet;
        float position;
        bool skipped;
        readonly bool quiet;
        internal int Index => quiet ? 150 : Mathf.Min((int)position,Frames-1);
        internal bool CanLoad => quiet || skipped || position>=LoadFrame;
        internal bool Done => skipped || position>=(quiet?90:Frames);

        internal StudioOpening(bool quiet)
        {
            this.quiet=quiet;
            var asset=Resources.Load<TextAsset>("Auftakt");
            if(!asset) throw new InvalidDataException("Druckbogen fehlt.");
            try
            {
                using var stream=new MemoryStream(asset.bytes,false);
                using var header=new BinaryReader(stream);
                if(header.ReadUInt32()!=0x31535857) throw new InvalidDataException("Unbekannter Vorspann.");
                int length=header.ReadInt32();
                if(length<=0 || length>=stream.Length-8) throw new InvalidDataException("Druckbogen unvollständig.");
                var png=header.ReadBytes(length);
                long filmStart=stream.Position;
                sheet=new Texture2D(2,2,TextureFormat.RGBA32,true)
                    {name="Vorspann",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                if(!sheet.LoadImage(png,true)) throw new InvalidDataException("Druckbogen nicht lesbar.");

                void Decode(bool buffered)
                {
                    using var data=new DeflateStream(stream,CompressionMode.Decompress,leaveOpen:true);
                    using var reader=new BinaryReader(buffered?new BufferedStream(data):data);
                    ReadFilm(reader);
                }
                try { Decode(true); }
                catch(Exception e) when(e is InvalidDataException or (IOException and not EndOfStreamException))
                {
                    // Read-ahead can encounter damaged data past the last required field.
                    stream.Position=filmStart;
                    Decode(false);
                }
            }
            catch { Dispose(); throw; }
            finally { Resources.UnloadAsset(asset); }
        }

        // WXS1. Sprite bounds in sheet pixels, aperture in composition pixels,
        // stamp edges in quarter pixels, clockwise angles in hundredths of a degree.
        void ReadFilm(BinaryReader reader)
        {
            var uv=new Rect[reader.ReadByte()];
            for(int i=0;i<uv.Length;i++)
            {
                float x=reader.ReadUInt16(), y=reader.ReadUInt16(), w=reader.ReadUInt16(), h=reader.ReadUInt16();
                uv[i]=new Rect(x/sheet.width,1-(y+h)/sheet.height,w/sheet.width,h/sheet.height);
            }
            for(int i=0;i<film.Length;i++)
            {
                ref var f=ref film[i];
                f.Window=Rect.MinMaxRect(reader.ReadUInt16(),reader.ReadUInt16(),reader.ReadUInt16(),reader.ReadUInt16());
                f.Black=reader.ReadByte();
                int count=reader.ReadUInt16();
                if(count>420) throw new InvalidDataException("Ungültige Bildspur.");
                f.Stamps=new Stamp[count];
                for(int j=0;j<count;j++)
                {
                    ref var stamp=ref f.Stamps[j];
                    stamp.Uv=uv[reader.ReadByte()];
                    stamp.Ink=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                    stamp.Angle=reader.ReadInt16()*.01f;
                    stamp.Bounds=Rect.MinMaxRect(reader.ReadInt16()*.25f,reader.ReadInt16()*.25f,
                        reader.ReadInt16()*.25f,reader.ReadInt16()*.25f);
                }
            }
        }

        // A cold disk can extend the still, never the moving exit or a black frame.
        internal void Advance(float seconds,bool ready,bool skip)
        {
            skipped|=skip;
            if(skipped) { position=150; return; }
            float next=position+seconds*Fps;
            if(!ready) next=Mathf.Min(next,quiet?66:LastHold);
            position=next;
        }

        static void Black(Rect r,float alpha=1)
        {
            if(r.width<=0 || r.height<=0 || alpha<=0) return;
            GUI.color=new Color(0,0,0,alpha);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
        }

        public void Draw(bool ready)
        {
            if(Event.current.type!=EventType.Repaint || (ready && Done)) return;
            float w=Screen.width,h=Screen.height;
            if(w<1 || h<1) return;
            int index=Index;
            ref var f=ref film[index];
            // Fit the lockup on narrow displays. As the camera enters the R,
            // grow the window across the full display, including ultrawide margins.
            float a=w/Width,b=h/Height;
            float scale=Mathf.SmoothStep(Mathf.Min(a,b),Mathf.Max(a,b),Mathf.InverseLerp(LastHold,266,index));
            float left=(w-Width*scale)*.5f,top=(h-Height*scale)*.5f;
            float alpha=quiet && ready ? 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(66,90,position)) : 1;
            var old=GUI.color;
            var matrix=GUI.matrix;
            Rect Pixels(Rect r) => Rect.MinMaxRect(Mathf.Round(left+r.xMin*scale),Mathf.Round(top+r.yMin*scale),
                Mathf.Round(left+r.xMax*scale),Mathf.Round(top+r.yMax*scale));
            if(f.Black==255 || !ready) Black(new Rect(0,0,w,h),alpha);
            else
            {
                var hole=Pixels(f.Window);
                Black(new Rect(0,0,w,hole.yMin));
                Black(new Rect(0,hole.yMax,w,h-hole.yMax));
                Black(new Rect(0,hole.yMin,hole.xMin,hole.height));
                Black(new Rect(hole.xMax,hole.yMin,w-hole.xMax,hole.height));
                Black(hole,f.Black/255f);
            }
            var view=Pixels(new Rect(0,0,Width,Height));
            GUI.BeginClip(view);
            try
            {
                foreach(var stamp in f.Stamps)
                {
                    var r=Pixels(stamp.Bounds);
                    if(r.width<=0 || r.height<=0) continue;
                    r.position-=view.position;
                    Color ink=stamp.Ink;
                    ink.a=alpha;
                    GUI.color=ink;
                    if(stamp.Angle!=0) GUIUtility.RotateAroundPivot(stamp.Angle,r.center);
                    GUI.DrawTextureWithTexCoords(r,sheet,stamp.Uv);
                    if(stamp.Angle!=0) GUI.matrix=matrix;
                }
            }
            finally { GUI.EndClip(); GUI.matrix=matrix; GUI.color=old; }
        }

        public void Dispose()
        {
            if(sheet) UnityEngine.Object.Destroy(sheet);
            sheet=null;
        }
    }
}
