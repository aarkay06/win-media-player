using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class PlaybackHistoryRepository : IPlaybackHistoryRepository
    {
        private readonly Database _database;

        public PlaybackHistoryRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<PlaybackHistory> GetAll()
        {
            using var connection = _database.CreateConnection();
            return connection.Query<PlaybackHistory>("SELECT * FROM PlaybackHistory ORDER BY PlayedAt DESC");
        }

        public IEnumerable<PlaybackHistory> GetRecent(int limit)
        {
            using var connection = _database.CreateConnection();
            return connection.Query<PlaybackHistory>(
                "SELECT * FROM PlaybackHistory ORDER BY PlayedAt DESC LIMIT @Limit", 
                new { Limit = limit });
        }

        public int Insert(PlaybackHistory history)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO PlaybackHistory (ItemId, MediaType, PlayedAt, StopPositionMs)
                VALUES (@ItemId, @MediaType, @PlayedAt, @StopPositionMs);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, history);
            history.Id = id;
            return id;
        }

        public bool UpdateStopPosition(int itemId, string mediaType, long stopPositionMs)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute(@"
                UPDATE PlaybackHistory
                SET StopPositionMs = @StopPositionMs
                WHERE ItemId = @ItemId AND MediaType = @MediaType", 
                new { ItemId = itemId, MediaType = mediaType, StopPositionMs = stopPositionMs }) > 0;
        }
    }
}
