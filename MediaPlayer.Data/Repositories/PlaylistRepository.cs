using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class PlaylistRepository : IPlaylistRepository
    {
        private readonly Database _database;

        public PlaylistRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<Playlist> GetAll()
        {
            using var connection = _database.CreateConnection();
            return connection.Query<Playlist>("SELECT * FROM Playlists");
        }

        public Playlist? GetById(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<Playlist>("SELECT * FROM Playlists WHERE Id = @Id", new { Id = id });
        }

        public int Insert(Playlist playlist)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO Playlists (Name, MediaType, DateCreated)
                VALUES (@Name, @MediaType, @DateCreated);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, playlist);
            playlist.Id = id;
            return id;
        }

        public bool Update(Playlist playlist)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                UPDATE Playlists
                SET Name = @Name,
                    MediaType = @MediaType,
                    DateCreated = @DateCreated
                WHERE Id = @Id";
            return connection.Execute(sql, playlist) > 0;
        }

        public bool Delete(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM Playlists WHERE Id = @Id", new { Id = id }) > 0;
        }
    }
}
