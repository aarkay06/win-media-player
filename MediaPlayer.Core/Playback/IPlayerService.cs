using System;
using System.Collections.Generic;

namespace MediaPlayer.Core.Playback
{
    public interface IPlayerService : IDisposable
    {
        PlaybackState State { get; }
        TimeSpan Position { get; }
        TimeSpan Duration { get; }
        float Volume { get; set; }
        float PlaybackRate { get; set; }
        long AudioDelay { get; set; }
        long SubtitleDelay { get; set; }

        event EventHandler<TimeSpan>? PositionChanged;
        event EventHandler<TimeSpan>? DurationChanged;
        event EventHandler<PlaybackState>? StateChanged;
        event EventHandler? EndReached;
        event EventHandler<PlaybackException>? PlaybackErrorOccurred;

        void Play(string pathOrUrl);
        void Pause();
        void Stop();
        void Resume();
        void Seek(TimeSpan position);
        void SetRate(float rate);
        void SetAudioDelay(long delayMs);
        void SetSubtitleDelay(long delayMs);
        
        IEnumerable<MediaTrack> GetAudioTracks();
        void SetAudioTrack(int id);
        
        IEnumerable<MediaTrack> GetSubtitleTracks();
        void SetSubtitleTrack(int id);
        bool LoadExternalSubtitle(string path);
        
        void OpenNetworkStream(string url);

        LibVLCSharp.Shared.MediaPlayer? UnderlyingPlayer { get; }
    }
}
