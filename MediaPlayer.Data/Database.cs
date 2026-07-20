using System;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;
using Dapper;

namespace MediaPlayer.Data
{
    public class Database
    {
        private readonly string _connectionString;

        public Database(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string cannot be null or empty.", nameof(connectionString));

            _connectionString = connectionString;
        }

        public IDbConnection CreateConnection()
        {
            return new SqliteConnection(_connectionString);
        }

        public void Initialize()
        {
            // Ensure directory exists for database file if it's a file database
            var builder = new SqliteConnectionStringBuilder(_connectionString);
            if (!string.IsNullOrEmpty(builder.DataSource) && builder.DataSource != ":memory:")
            {
                var directory = Path.GetDirectoryName(Path.GetFullPath(builder.DataSource));
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
            }

            using var connection = CreateConnection();
            connection.Open();

            // Create schema version table first
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS SchemaVersion (
                    Version INTEGER NOT NULL
                );");

            long currentVersion = connection.ExecuteScalar<long>("SELECT COUNT(*) FROM SchemaVersion");
            if (currentVersion == 0)
            {
                connection.Execute("INSERT INTO SchemaVersion (Version) VALUES (0)");
            }

            long version = connection.ExecuteScalar<long>("SELECT Version FROM SchemaVersion LIMIT 1");
            if (version < 1)
            {
                RunMigrationV1(connection);
            }
        }

        private void RunMigrationV1(IDbConnection connection)
        {
            using var transaction = connection.BeginTransaction();
            try
            {
                // Create VideoItems table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS VideoItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        FilePath TEXT NOT NULL UNIQUE,
                        Title TEXT NOT NULL,
                        DurationMs INTEGER NOT NULL,
                        Resolution TEXT,
                        Codec TEXT,
                        ThumbnailPath TEXT,
                        DateAdded TEXT NOT NULL,
                        LastPlayed TEXT,
                        PlayCount INTEGER DEFAULT 0
                    );", transaction: transaction);

                // Create AudioItems table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS AudioItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        FilePath TEXT NOT NULL UNIQUE,
                        Title TEXT NOT NULL,
                        Artist TEXT,
                        Album TEXT,
                        Genre TEXT,
                        TrackNo INTEGER,
                        DurationMs INTEGER NOT NULL,
                        AlbumArtPath TEXT,
                        DateAdded TEXT NOT NULL,
                        LastPlayed TEXT,
                        PlayCount INTEGER DEFAULT 0
                    );", transaction: transaction);

                // Create WatchedFolders table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS WatchedFolders (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Path TEXT NOT NULL UNIQUE,
                        MediaType TEXT NOT NULL
                    );", transaction: transaction);

                // Create Playlists table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS Playlists (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        MediaType TEXT,
                        DateCreated TEXT NOT NULL
                    );", transaction: transaction);

                // Create PlaylistItems table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS PlaylistItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        PlaylistId INTEGER NOT NULL,
                        ItemId INTEGER NOT NULL,
                        MediaType TEXT NOT NULL,
                        SortOrder INTEGER NOT NULL
                    );", transaction: transaction);

                // Create PlaybackHistory table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS PlaybackHistory (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ItemId INTEGER NOT NULL,
                        MediaType TEXT NOT NULL,
                        PlayedAt TEXT NOT NULL,
                        StopPositionMs INTEGER NOT NULL
                    );", transaction: transaction);

                // Create Settings table
                connection.Execute(@"
                    CREATE TABLE IF NOT EXISTS Settings (
                        Key TEXT PRIMARY KEY,
                        Value TEXT
                    );", transaction: transaction);

                // Create Indexes
                connection.Execute("CREATE INDEX IF NOT EXISTS idx_audio_search ON AudioItems(Title, Artist, Album);", transaction: transaction);
                connection.Execute("CREATE INDEX IF NOT EXISTS idx_video_search ON VideoItems(Title);", transaction: transaction);
                connection.Execute("CREATE INDEX IF NOT EXISTS idx_playlist_items ON PlaylistItems(PlaylistId);", transaction: transaction);
                connection.Execute("CREATE INDEX IF NOT EXISTS idx_history_item ON PlaybackHistory(ItemId);", transaction: transaction);

                // Update schema version
                connection.Execute("UPDATE SchemaVersion SET Version = 1", transaction: transaction);

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
