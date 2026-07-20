using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class PlaylistItemRepository : IPlaylistItemRepository
    {
        private readonly Database _database;

        public PlaylistItemRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<PlaylistItem> GetByPlaylistId(int playlistId)
        {
            using var connection = _database.CreateConnection();
            return connection.Query<PlaylistItem>(
                "SELECT * FROM PlaylistItems WHERE PlaylistId = @PlaylistId ORDER BY SortOrder ASC", 
                new { PlaylistId = playlistId });
        }

        public int Insert(PlaylistItem item)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO PlaylistItems (PlaylistId, ItemId, MediaType, SortOrder)
                VALUES (@PlaylistId, @ItemId, @MediaType, @SortOrder);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, item);
            item.Id = id;
            return id;
        }

        public bool UpdateSortOrder(int id, int sortOrder)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute(
                "UPDATE PlaylistItems SET SortOrder = @SortOrder WHERE Id = @Id", 
                new { Id = id, SortOrder = sortOrder }) > 0;
        }

        public bool Delete(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM PlaylistItems WHERE Id = @Id", new { Id = id }) > 0;
        }

        public bool DeleteByPlaylistId(int playlistId)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM PlaylistItems WHERE PlaylistId = @PlaylistId", new { PlaylistId = playlistId }) > 0;
        }
    }
}
