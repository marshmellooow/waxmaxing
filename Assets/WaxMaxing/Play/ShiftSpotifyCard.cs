using System.Globalization;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        GUIStyle spotifyTitle,spotifyArtist,spotifySource,spotifyStatus;
        static readonly Color32 SongMint=new Color32(106,243,173,255);
        static readonly Color32 SongIvory=new Color32(255,248,231,255);
        static readonly Color32 SongSand=new Color32(232,213,191,255);

        sealed class SpotifyCard
        {
            internal SpotifyTrack Track;
            internal SpotifyNotice Notice,LastNotice;
            internal float Began,Changed,Until,Top,CoverAt;
            internal string Title,Artist,LastTitle,LastArtist;
            internal Texture2D Cover,LastCover;
            internal float Measured;
            internal bool Active(float now)=>Track!=null && now<Until;

            internal void Show(SpotifyTrack song,SpotifyNotice notice,float now)
            {
                bool visible=Active(now);
                if(!visible) { Began=now;Top=19; }
                else if(Until-now<.34f)
                {
                    // A change during the exit reverses the fade at its current opacity.
                    float opacity=Mathf.SmoothStep(0,1,(Until-now)/.34f);
                    Began=now-.32f*(1-Mathf.Pow(1-opacity,1f/3));
                }
                LastNotice=visible?Notice:notice;
                Changed=now;
                Until=now+SpotifyDuration;
                Notice=notice;
                SetSong(song,now,visible);
            }

            internal void SetSong(SpotifyTrack song,float now,bool visible)
            {
                if(Track==song) return;
                DropPrevious();
                if(visible && Cover)
                {
                    LastCover=Cover;CoverAt=now;
                    if(!song.SameSong(Track)) { LastTitle=Title;LastArtist=Artist; }
                }
                else if(Cover) Object.Destroy(Cover);
                Track=song;
                Measured=0;
                Cover=null;
                if(song.Cover!=null)
                {
                    var image=new Texture2D(2,2,TextureFormat.RGBA32,true);
                    if(image.LoadImage(song.Cover,true))
                    {
                        image.wrapMode=TextureWrapMode.Clamp;
                        image.filterMode=FilterMode.Trilinear;
                        Cover=image;
                    }
                    else Object.Destroy(image);
                }
                if(!Cover) Cover=RecordSleeve(song.Title);
            }

            internal void DropPrevious()
            {
                if(LastCover) Object.Destroy(LastCover);
                LastCover=null;LastTitle=LastArtist=null;
            }

            internal void Clear()
            {
                DropPrevious();
                if(Cover) Object.Destroy(Cover);
                Cover=null;Track=null;Title=Artist=null;
                Until=0;
            }

            // A miniature pressing with grooves, a paper centre and two reflected
            // highlights. Vary the printed sleeve when Windows omits album art.
            static Texture2D RecordSleeve(string title)
            {
                int hash=17;
                foreach(char c in title) hash=unchecked(hash*31+c);
                int ink=(hash&0x7fffffff)%3;
                Color top=ink==0?new Color32(254,182,89,255):ink==1?new Color32(117,235,202,255):new Color32(255,164,136,255);
                Color bottom=ink==0?new Color32(197,72,49,255):ink==1?new Color32(20,103,116,255):new Color32(135,62,100,255);
                const int size=128;
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float u=(x-63.5f)/64f,v=(y-63.5f)/64f;
                    float r=Mathf.Sqrt(u*u+v*v);
                    var paper=Color.Lerp(bottom,top,.52f+v*.45f-u*.15f);
                    if(Mathf.Abs(v-u*.52f)>.84f) paper=Color.Lerp(paper,top,.42f);
                    if(r<.84f)
                    {
                        float glint=Mathf.Clamp01(1-Mathf.Abs(v+u*.58f)*2.65f);
                        float shine=.032f*Mathf.Cos(r*149f)+Mathf.Pow(glint,2)*.21f;
                        paper=new Color(.096f+shine,.076f+shine,.124f+shine);
                        if(r<.34f) paper=Color.Lerp(top,SongIvory,.17f);
                        if(r<.29f && r>.27f) paper=bottom;
                        if(r<.067f) paper=PressInk;
                    }
                    pixels[y*size+x]=paper;
                }
                var sleeve=new Texture2D(size,size,TextureFormat.RGB24,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                sleeve.SetPixels32(pixels);sleeve.Apply(true,true);
                return sleeve;
            }
        }

        string FitSongLine(string line,float width,GUIStyle style)
        {
            if(LineSize(line,style)<=width) return line;
            int[] elements=StringInfo.ParseCombiningCharacters(line);
            int lo=0,hi=elements.Length;
            while(lo+1<hi)
            {
                int mid=(lo+hi)/2;
                if(LineSize(line.Substring(0,elements[mid])+"…",style)<=width) lo=mid;
                else hi=mid;
            }
            return line.Substring(0,elements[lo]).TrimEnd()+"…";
        }

        void DrawSpotifyCard(SpotifyCard card,float x,float y,float width,float now)
        {
            if(spotifyTitle==null)
            {
                spotifySource=Label(text.font,12,SongIvory,true);
                spotifyStatus=Label(text.font,12,Color.white,true);
                spotifyTitle=Label(text.font,20,SongIvory,true);
                spotifyArtist=Label(text.font,15,SongSand);
                spotifyTitle.richText=spotifyArtist.richText=false;
            }
            const float height=82;
            float line=width-96;
            if(card.Measured!=line)
            {
                card.Title=FitSongLine(card.Track.Title,line,spotifyTitle);
                card.Artist=FitSongLine(card.Track.Artist,line,spotifyArtist);
                card.Measured=line;
            }
            bool still=StillWax;
            float change=still || card.LastNotice==card.Notice?1:Mathf.SmoothStep(0,1,(now-card.Changed)/.20f);
            float swap=still || !card.LastCover?1:Mathf.SmoothStep(0,1,(now-card.CoverAt)/.28f);
            var notice=change<.5f?card.LastNotice:card.Notice;
            bool pause=notice==SpotifyNotice.Paused,stopped=notice==SpotifyNotice.Stopped;
            Color accent=pause?Brass:stopped?new Color32(255,151,121,255):SongMint;
            string status=pause?"PAUSED":stopped?"STOPPED":notice==SpotifyNotice.Resumed?"RESUMED":"NOW PLAYING";
            float enter=still?1:1-Mathf.Pow(1-Mathf.Clamp01((now-card.Began)/.32f),3);
            float leave=still?1:Mathf.SmoothStep(0,1,(card.Until-now)/.34f);
            float lift=y>20?7:16;
            y-=lift*(1-enter*leave);
            var old=GUI.color;
            var tint=old*new Color(1,1,1,enter*leave);
            // Rounded DrawTexture calls take their own colour in Unity. Pass
            // the opacity explicitly so the plate, sleeve and icons fade too.
            var panel=new Rect(x,y,width,height);
            CastFace(new Rect(x-1,y+3,width+2,height+1),tint*new Color32(34,17,30,51),19);
            CastFace(panel,tint*new Color32(244,208,156,132),18);
            CastFace(Inset(panel,1),tint*new Color32(35,25,33,246),17);
            var cover=new Rect(x+10,y+10,62,62);
            if(swap<1)
            {
                GUI.DrawTexture(cover,card.LastCover,ScaleMode.ScaleAndCrop,true,1,tint,0,10);
            }
            else if(card.LastCover) card.DropPrevious();
            if(card.Cover) GUI.DrawTexture(cover,card.Cover,ScaleMode.ScaleAndCrop,true,1,tint*new Color(1,1,1,swap),0,10);
            GUI.color=tint;
            float left=x+84;
            CastFace(new Rect(left,y+16,7,7),tint*SongMint,4);
            Write(left+12,y+10,58,18,"SPOTIFY",spotifySource);
            CastFace(new Rect(left+70,y+14,1,11),tint*new Color32(255,237,204,82),0);
            float labelAlpha=Mathf.Abs(2*change-1);
            GUI.color=tint*accent*new Color(1,1,1,labelAlpha);
            Write(left+80,y+10+(change<.5f?-3:3)*(1-labelAlpha),95,18,status,spotifyStatus);
            // Only the two metadata lines move on a skip. Pause and resume
            // replace just the status and the meter, leaving the title still.
            if(card.LastTitle==null) swap=1;
            float alpha=Mathf.Abs(2*swap-1);
            float row=y+(swap<.5f?-5:5)*(1-alpha);
            var title=swap<.5f?card.LastTitle:card.Title;
            var artist=swap<.5f?card.LastArtist:card.Artist;
            GUI.color=tint*new Color(1,1,1,alpha);
            bool solo=string.IsNullOrEmpty(artist);
            Write(left-1,row+(solo?33:26),line,27,title,spotifyTitle);
            if(!solo) Write(left,row+51,line,21,artist,spotifyArtist);
            GUI.color=old;
            accent*=tint*new Color(1,1,1,labelAlpha);
            float right=x+width-17;
            if(pause)
            {
                CastFace(new Rect(right-12,y+14,4,13),accent,1.5f);
                CastFace(new Rect(right-5,y+14,4,13),accent,1.5f);
            }
            else if(stopped) CastFace(new Rect(right-12,y+14,12,12),accent,2.5f);
            else for(int i=0;i<4;i++)
            {
                float phase=now*6.8f+i*1.93f;
                float bar=still?(i==0?7:i==1?14:i==2?10:6):10+4*Mathf.Sin(phase)+2*Mathf.Sin(phase*.65f+i);
                CastFace(new Rect(right-18+i*5,y+20-bar*.5f,3,bar),accent,1.5f);
            }
        }
    }
}
