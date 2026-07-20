using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class AudioRepository : IAudioRepository
    {
        private readonly Database _database;

        public AudioRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<AudioItem> GetAll()
        {
            using var connection = _database.CreateConnection();
            return connection.Query<AudioItem>("SELECT * FROM AudioItems");
        }

        public AudioItem? GetById(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<AudioItem>("SELECT * FROM AudioItems WHERE Id = @Id", new { Id = id });
        }

        public AudioItem? GetByFilePath(string filePath)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<AudioItem>("SELECT * FROM AudioItems WHERE FilePath = @FilePath", new { FilePath = filePath });
        }

        public int Insert(AudioItem item)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO AudioItems (FilePath, Title, Artist, Album, Genre, TrackNo, DurationMs, AlbumArtPath, DateAdded, LastPlayed, PlayCount)
                VALUES (@FilePath, @Title, @Artist, @Album, @Genre, @TrackNo, @DurationMs, @AlbumArtPath, @DateAdded, @LastPlayed, @PlayCount);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, item);
            item.Id = id;
            return id;
        }

        public bool Update(AudioItem item)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                UPDATE AudioItems
                SET FilePath = @FilePath,
                    Title = @Title,
                    Artist = @Artist,
                    Album = @Album,
                    Genre = @Genre,
                    TrackNo = @TrackNo,
                    DurationMs = @DurationMs,
                    AlbumArtPath = @AlbumArtPath,
                    DateAdded = @DateAdded,
                    LastPlayed = @LastPlayed,
                    PlayCount = @PlayCount
                WHERE Id = @Id";
            return connection.Execute(sql, item) > 0;
        }

        public bool Delete(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM AudioItems WHERE Id = @Id", new { Id = id }) > 0;
        }

        public IEnumerable<AudioItem> Search(string query)
        {
            using var connection = _database.CreateConnection();
            if (string.IsNullOrWhiteSpace(query))
            {
                return connection.Query<AudioItem>("SELECT * FROM AudioItems ORDER BY Title ASC");
            }

            string sql = "SELECT * FROM AudioItems WHERE Title LIKE @Query OR Artist LIKE @Query OR Album LIKE @Query ORDER BY Title ASC";
            return connection.Query<AudioItem>(sql, new { Query = $"%{query}%" });
        }
    }
}
