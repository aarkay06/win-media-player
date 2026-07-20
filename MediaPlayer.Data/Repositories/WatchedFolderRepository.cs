using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class WatchedFolderRepository : IWatchedFolderRepository
    {
        private readonly Database _database;

        public WatchedFolderRepository(Database database)
        {
            _database = database;
        }

        public IEnumerable<WatchedFolder> GetAll()
        {
            using var connection = _database.CreateConnection();
            return connection.Query<WatchedFolder>("SELECT * FROM WatchedFolders");
        }

        public WatchedFolder? GetById(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<WatchedFolder>("SELECT * FROM WatchedFolders WHERE Id = @Id", new { Id = id });
        }

        public WatchedFolder? GetByPath(string path)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<WatchedFolder>("SELECT * FROM WatchedFolders WHERE Path = @Path", new { Path = path });
        }

        public int Insert(WatchedFolder folder)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO WatchedFolders (Path, MediaType)
                VALUES (@Path, @MediaType);
                SELECT last_insert_rowid();";
            int id = connection.QuerySingle<int>(sql, folder);
            folder.Id = id;
            return id;
        }

        public bool Delete(int id)
        {
            using var connection = _database.CreateConnection();
            return connection.Execute("DELETE FROM WatchedFolders WHERE Id = @Id", new { Id = id }) > 0;
        }
    }
}
