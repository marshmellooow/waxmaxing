using System;
using System.Text;

namespace WaxMaxing.Play
{
    internal enum SpotifyState { Missing, Playing, Paused, Stopped }
    internal enum SpotifyNotice { None, NowPlaying, Paused, Resumed, Stopped }

    // Only the most recent snapshot crosses from the Windows reader to Unity.
    // No song data is written to a profile, journal or network message.
    internal sealed class SpotifyTrack
    {
        internal readonly string Title, Artist;
        internal readonly byte[] Cover;

        internal SpotifyTrack(string title,string artist,byte[] cover=null)
        {
            Title=Clean(title);
            Artist=Clean(artist);
            Cover=cover;
        }

        static string Clean(string value)
        {
            if(string.IsNullOrEmpty(value)) return "";
            var result=new StringBuilder(Math.Min(value.Length,256));
            for(int i=0;i<value.Length && result.Length<256;i++)
            {
                char c=value[i];
                if(char.IsWhiteSpace(c) || char.IsControl(c))
                {
                    if(result.Length!=0 && result[result.Length-1]!=' ') result.Append(' ');
                }
                else if(char.IsHighSurrogate(c))
                {
                    if(i+1<value.Length && char.IsLowSurrogate(value[i+1])) result.Append(c).Append(value[++i]);
                }
                else if(!char.IsLowSurrogate(c)) result.Append(c);
            }
            return result.ToString().TrimEnd();
        }

        internal bool SameSong(SpotifyTrack other)
        {
            return other!=null && Title==other.Title && Artist==other.Artist;
        }

        internal static SpotifyTrack FromCaption(string caption)
        {
            if(string.IsNullOrEmpty(caption)) return null;
            int split=caption.IndexOf(" - ",StringComparison.Ordinal);
            if(split<1 || split+3>=caption.Length) return null;
            var song=new SpotifyTrack(caption.Substring(split+3),caption.Substring(0,split));
            return song.Title.Length==0 || song.Artist.Length==0 ? null : song;
        }
    }

    internal sealed class SpotifySample
    {
        internal readonly SpotifyState State;
        internal readonly SpotifyTrack Track;

        internal SpotifySample(SpotifyState state,SpotifyTrack track=null)
        {
            State=state;
            Track=track;
        }
    }

    internal sealed class SpotifyPlayback
    {
        internal SpotifyState State { get; private set; }
        internal SpotifyTrack Track { get; private set; }
        internal bool Playing { get { return State==SpotifyState.Playing; } }
        SpotifySample pending;
        double pendingSince;

        // A skip can briefly report paused, stopped, or no session at all. Coalesce
        // those samples before changing the radio level or announcing a transition.
        internal SpotifyNotice Observe(SpotifySample sample,double now)
        {
            if(sample==null) return SpotifyNotice.None;
            var next=sample.State;
            var song=sample.Track;
            if(song==null || song.Title.Length==0) song=Track;
            if(next==SpotifyState.Missing) next=SpotifyState.Stopped;
            if(next==SpotifyState.Stopped && (State==SpotifyState.Missing || State==SpotifyState.Stopped))
            {
                pending=null;
                return SpotifyNotice.None;
            }
            if(next==SpotifyState.Stopped || (next==SpotifyState.Paused && sample.Track==null)) song=Track;
            bool same=ReferenceEquals(Track,song) || Track!=null && Track.SameSong(song);
            if(same && next==State)
            {
                if(song!=null && song.Cover!=null) Track=song;
                pending=null;
                return SpotifyNotice.None;
            }
            if(pending==null || pending.State!=sample.State ||
                !(ReferenceEquals(pending.Track,song) || pending.Track!=null && pending.Track.SameSong(song)))
            {
                pending=new SpotifySample(sample.State,song);
                pendingSince=now;
            }
            double settle=sample.State==SpotifyState.Missing?.95:next==SpotifyState.Playing?.10:.32;
            if(now-pendingSince<settle) return SpotifyNotice.None;

            var previous=State;
            pending=null;
            State=next;
            if(!same || song!=null && song.Cover!=null) Track=song;
            if(Track==null) return SpotifyNotice.None;
            if(next==SpotifyState.Playing)
                return same && previous==SpotifyState.Paused ? SpotifyNotice.Resumed : SpotifyNotice.NowPlaying;
            if(previous==SpotifyState.Missing || previous==SpotifyState.Stopped) return SpotifyNotice.None;
            return next==SpotifyState.Paused ? SpotifyNotice.Paused : SpotifyNotice.Stopped;
        }
    }
}
