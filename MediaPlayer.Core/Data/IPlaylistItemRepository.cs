using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IPlaylistItemRepository
    {
        IEnumerable<PlaylistItem> GetByPlaylistId(int playlistId);
        int Insert(PlaylistItem item);
        bool UpdateSortOrder(int id, int sortOrder);
        bool Delete(int id);
        bool DeleteByPlaylistId(int playlistId);
    }
}
