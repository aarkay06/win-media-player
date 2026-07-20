namespace MediaPlayer.Core.Models
{
    public class WatchedFolder
    {
        public int Id { get; set; }
        public string Path { get; set; } = string.Empty;
        public string MediaType { get; set; } = string.Empty; // "Audio" or "Video"
    }
}
