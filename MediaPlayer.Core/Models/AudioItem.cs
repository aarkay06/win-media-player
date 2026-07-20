using System;

namespace MediaPlayer.Core.Models
{
    public class AudioItem
    {
        public int Id { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Artist { get; set; }
        public string? Album { get; set; }
        public string? Genre { get; set; }
        public int? TrackNo { get; set; }
        public long DurationMs { get; set; }
        public string? AlbumArtPath { get; set; }
        public DateTime DateAdded { get; set; } = DateTime.UtcNow;
        public DateTime? LastPlayed { get; set; }
        public int PlayCount { get; set; }
    }
}
