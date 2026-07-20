using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class VideoRepository : IVideoRepository
    {
        private readonly Database _database;

        public VideoRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<VideoItem> GetAll()
        {
            using var connection = _database.CreateConnection();
            return connection.Query<VideoItem>("SELECT * FROM VideoItems");
        }

        public VideoItem? GetById(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<VideoItem>("SELECT * FROM VideoItems WHERE Id = @Id", new { Id = id });
        }

        public VideoItem? GetByFilePath(string filePath)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<VideoItem>("SELECT * FROM VideoItems WHERE FilePath = @FilePath", new { FilePath = filePath });
        }

        public int Insert(VideoItem item)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO VideoItems (FilePath, Title, DurationMs, Resolution, Codec, ThumbnailPath, DateAdded, LastPlayed, PlayCount)
                VALUES (@FilePath, @Title, @DurationMs, @Resolution, @Codec, @ThumbnailPath, @DateAdded, @LastPlayed, @PlayCount);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, item);
            item.Id = id;
            return id;
        }

        public bool Update(VideoItem item)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                UPDATE VideoItems
                SET FilePath = @FilePath,
                    Title = @Title,
                    DurationMs = @DurationMs,
                    Resolution = @Resolution,
                    Codec = @Codec,
                    ThumbnailPath = @ThumbnailPath,
                    DateAdded = @DateAdded,
                    LastPlayed = @LastPlayed,
                    PlayCount = @PlayCount
                WHERE Id = @Id";
            return connection.Execute(sql, item) > 0;
        }

        public bool Delete(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM VideoItems WHERE Id = @Id", new { Id = id }) > 0;
        }

        public IEnumerable<VideoItem> Search(string query)
        {
            using var connection = _database.CreateConnection();
            if (string.IsNullOrWhiteSpace(query))
            {
                return connection.Query<VideoItem>("SELECT * FROM VideoItems ORDER BY Title ASC");
            }

            string sql = "SELECT * FROM VideoItems WHERE Title LIKE @Query ORDER BY Title ASC";
            return connection.Query<VideoItem>(sql, new { Query = $"%{query}%" });
        }
    }
}
