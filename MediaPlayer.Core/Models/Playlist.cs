using System;

namespace MediaPlayer.Core.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? MediaType { get; set; } // "Audio", "Video", or "Mixed"
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    }
}
