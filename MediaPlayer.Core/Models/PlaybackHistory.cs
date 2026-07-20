using System;

namespace MediaPlayer.Core.Models
{
    public class PlaybackHistory
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public string MediaType { get; set; } = string.Empty; // "Audio" or "Video"
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
        public long StopPositionMs { get; set; }
    }
}
