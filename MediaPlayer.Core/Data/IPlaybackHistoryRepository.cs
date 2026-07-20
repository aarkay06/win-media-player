using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IPlaybackHistoryRepository
    {
        IEnumerable<PlaybackHistory> GetAll();
        IEnumerable<PlaybackHistory> GetRecent(int limit);
        int Insert(PlaybackHistory history);
        bool UpdateStopPosition(int itemId, string mediaType, long stopPositionMs);
    }
}
