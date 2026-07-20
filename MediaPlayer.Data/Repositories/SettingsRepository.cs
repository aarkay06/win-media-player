using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Data.Repositories
{
    public class SettingsRepository : ISettingsRepository
    {
        private readonly Database _database;

        public SettingsRepository(Database database)
        {
            _database = database;
        }

        public string? Get(string key)
        {
            using var connection = _database.CreateConnection();
            return connection.QuerySingleOrDefault<string>(
                "SELECT Value FROM Settings WHERE Key = @Key", 
                new { Key = key });
        }

        public string Get(string key, string defaultValue)
        {
            return Get(key) ?? defaultValue;
        }

        public void Set(string key, string value)
        {
            using var connection = _database.CreateConnection();
            string sql = @"
                INSERT INTO Settings (Key, Value)
                VALUES (@Key, @Value)
                ON CONFLICT(Key) DO UPDATE SET Value = @Value;";
            connection.Execute(sql, new { Key = key, Value = value });
        }
    }
}
