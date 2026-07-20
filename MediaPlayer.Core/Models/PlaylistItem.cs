namespace MediaPlayer.Core.Models
{
    public class PlaylistItem
    {
        public int Id { get; set; }
        public int PlaylistId { get; set; }
        public int ItemId { get; set; }
        public string MediaType { get; set; } = string.Empty; // "Audio" or "Video"
        public int SortOrder { get; set; }
    }
}
