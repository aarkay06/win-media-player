using System;

namespace MediaPlayer.Core.Models
{
    public class VideoItem
    {
        public int Id { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public long DurationMs { get; set; }
        public string? Resolution { get; set; }
        public string? Codec { get; set; }
        public string? ThumbnailPath { get; set; }
        public DateTime DateAdded { get; set; } = DateTime.UtcNow;
        public DateTime? LastPlayed { get; set; }
        public int PlayCount { get; set; }
    }
}
