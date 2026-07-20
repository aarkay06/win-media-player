using System;

namespace MediaPlayer.Core.Playback
{
    public class PlaybackException : Exception
    {
        public string MediaPath { get; }

        public PlaybackException(string message, string mediaPath, Exception? innerException = null)
            : base(message, innerException)
        {
            MediaPath = mediaPath;
        }
    }
}
