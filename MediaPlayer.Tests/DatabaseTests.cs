using System;
using System.IO;
using System.Linq;
using Xunit;
using Dapper;
using MediaPlayer.Core.Models;
using MediaPlayer.Data;
using MediaPlayer.Data.Repositories;

namespace MediaPlayer.Tests
{
    public class DatabaseTests : IDisposable
    {
        private readonly string _dbFilePath;
        private readonly Database _database;

        public DatabaseTests()
        {
            // Use a unique file name inside local directory
            _dbFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"test_library_{Guid.NewGuid()}.db");
            string connectionString = $"Data Source={_dbFilePath}";
            _database = new Database(connectionString);
            _database.Initialize();
        }

        public void Dispose()
        {
            // Ensure connection pool releases locks
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            
            if (File.Exists(_dbFilePath))
            {
                try
                {
                    File.Delete(_dbFilePath);
                }
                catch
                {
                    // Ignore transient cleanup errors
                }
            }
        }

        [Fact]
        public void Database_SchemaInitializesSuccessfully()
        {
            using var connection = _database.CreateConnection();
            connection.Open();

            // Verify version table exists and has version 1
            long count = connection.QueryFirstOrDefault<long>("SELECT COUNT(*) FROM SchemaVersion");
            Assert.Equal(1, count);

            long version = connection.QueryFirstOrDefault<long>("SELECT Version FROM SchemaVersion LIMIT 1");
            Assert.Equal(1, version);

            // Verify indexes are created
            var indexNames = connection.Query<string>("SELECT name FROM sqlite_master WHERE type = 'index'").ToList();
            Assert.Contains("idx_audio_search", indexNames);
            Assert.Contains("idx_video_search", indexNames);
            Assert.Contains("idx_playlist_items", indexNames);
            Assert.Contains("idx_history_item", indexNames);
        }

        [Fact]
        public void VideoRepository_CRUD_Works()
        {
            var repo = new VideoRepository(_database);
            
            var video = new VideoItem
            {
                FilePath = "C:\\test\\video.mp4",
                Title = "Test Video",
                DurationMs = 120000,
                Resolution = "1920x1080",
                Codec = "h264",
                ThumbnailPath = "C:\\test\\thumb.png",
                DateAdded = DateTime.UtcNow,
                PlayCount = 0
            };

            // Insert
            int id = repo.Insert(video);
            Assert.True(id > 0);

            // Get By ID
            var retrieved = repo.GetById(id);
            Assert.NotNull(retrieved);
            Assert.Equal(video.Title, retrieved.Title);
            Assert.Equal(video.FilePath, retrieved.FilePath);

            // Get By FilePath
            var retrievedByPath = repo.GetByFilePath(video.FilePath);
            Assert.NotNull(retrievedByPath);
            Assert.Equal(id, retrievedByPath.Id);

            // Update
            retrieved.Title = "Updated Title";
            retrieved.PlayCount = 5;
            bool updateSuccess = repo.Update(retrieved);
            Assert.True(updateSuccess);

            var updated = repo.GetById(id);
            Assert.NotNull(updated);
            Assert.Equal("Updated Title", updated.Title);
            Assert.Equal(5, updated.PlayCount);

            // Delete
            bool deleteSuccess = repo.Delete(id);
            Assert.True(deleteSuccess);

            var deleted = repo.GetById(id);
            Assert.Null(deleted);
        }

        [Fact]
        public void AudioRepository_CRUD_Works()
        {
            var repo = new AudioRepository(_database);

            var audio = new AudioItem
            {
                FilePath = "C:\\test\\audio.mp3",
                Title = "Test Song",
                Artist = "Test Artist",
                Album = "Test Album",
                Genre = "Pop",
                TrackNo = 2,
                DurationMs = 180000,
                AlbumArtPath = "C:\\test\\cover.png",
                DateAdded = DateTime.UtcNow
            };

            // Insert
            int id = repo.Insert(audio);
            Assert.True(id > 0);

            // Get By ID
            var retrieved = repo.GetById(id);
            Assert.NotNull(retrieved);
            Assert.Equal(audio.Title, retrieved.Title);
            Assert.Equal(audio.Artist, retrieved.Artist);

            // Get By FilePath
            var retrievedByPath = repo.GetByFilePath(audio.FilePath);
            Assert.NotNull(retrievedByPath);
            Assert.Equal(id, retrievedByPath.Id);

            // Update
            retrieved.Artist = "Updated Artist";
            retrieved.PlayCount = 10;
            bool updateSuccess = repo.Update(retrieved);
            Assert.True(updateSuccess);

            var updated = repo.GetById(id);
            Assert.NotNull(updated);
            Assert.Equal("Updated Artist", updated.Artist);
            Assert.Equal(10, updated.PlayCount);

            // Delete
            bool deleteSuccess = repo.Delete(id);
            Assert.True(deleteSuccess);

            var deleted = repo.GetById(id);
            Assert.Null(deleted);
        }

        [Fact]
        public void WatchedFolderRepository_CRUD_Works()
        {
            var repo = new WatchedFolderRepository(_database);

            var folder = new WatchedFolder
            {
                Path = "C:\\Music",
                MediaType = "Audio"
            };

            // Insert
            int id = repo.Insert(folder);
            Assert.True(id > 0);

            // Get By Path
            var retrievedByPath = repo.GetByPath(folder.Path);
            Assert.NotNull(retrievedByPath);
            Assert.Equal(id, retrievedByPath.Id);

            // Get All
            var all = repo.GetAll().ToList();
            Assert.Single(all);
            Assert.Equal(folder.Path, all[0].Path);

            // Delete
            bool deleteSuccess = repo.Delete(id);
            Assert.True(deleteSuccess);

            var allAfterDelete = repo.GetAll().ToList();
            Assert.Empty(allAfterDelete);
        }

        [Fact]
        public void PlaylistRepository_CRUD_Works()
        {
            var repo = new PlaylistRepository(_database);

            var playlist = new Playlist
            {
                Name = "My Favorites",
                MediaType = "Audio",
                DateCreated = DateTime.UtcNow
            };

            // Insert
            int id = repo.Insert(playlist);
            Assert.True(id > 0);

            // Get By ID
            var retrieved = repo.GetById(id);
            Assert.NotNull(retrieved);
            Assert.Equal(playlist.Name, retrieved.Name);

            // Update
            retrieved.Name = "My Rock Hits";
            bool updateSuccess = repo.Update(retrieved);
            Assert.True(updateSuccess);

            var updated = repo.GetById(id);
            Assert.NotNull(updated);
            Assert.Equal("My Rock Hits", updated.Name);

            // Delete
            bool deleteSuccess = repo.Delete(id);
            Assert.True(deleteSuccess);

            var deleted = repo.GetById(id);
            Assert.Null(deleted);
        }

        [Fact]
        public void PlaylistItemRepository_CRUD_Works()
        {
            var repo = new PlaylistItemRepository(_database);

            var item = new PlaylistItem
            {
                PlaylistId = 5,
                ItemId = 12,
                MediaType = "Audio",
                SortOrder = 1
            };

            // Insert
            int id = repo.Insert(item);
            Assert.True(id > 0);

            // Get By Playlist ID
            var items = repo.GetByPlaylistId(5).ToList();
            Assert.Single(items);
            Assert.Equal(12, items[0].ItemId);

            // Update Sort Order
            bool updateSuccess = repo.UpdateSortOrder(id, 2);
            Assert.True(updateSuccess);

            var updatedItems = repo.GetByPlaylistId(5).ToList();
            Assert.Equal(2, updatedItems[0].SortOrder);

            // Delete
            bool deleteSuccess = repo.Delete(id);
            Assert.True(deleteSuccess);

            var itemsAfterDelete = repo.GetByPlaylistId(5).ToList();
            Assert.Empty(itemsAfterDelete);
        }

        [Fact]
        public void PlaybackHistoryRepository_CRUD_Works()
        {
            var repo = new PlaybackHistoryRepository(_database);

            var history = new PlaybackHistory
            {
                ItemId = 22,
                MediaType = "Audio",
                PlayedAt = DateTime.UtcNow.AddMinutes(-5),
                StopPositionMs = 50000
            };

            // Insert
            int id = repo.Insert(history);
            Assert.True(id > 0);

            // Get All
            var all = repo.GetAll().ToList();
            Assert.True(all.Count > 0);
            Assert.Equal(22, all[0].ItemId);

            // Update Stop Position
            bool updateSuccess = repo.UpdateStopPosition(22, "Audio", 90000);
            Assert.True(updateSuccess);

            var updated = repo.GetAll().First(h => h.ItemId == 22 && h.MediaType == "Audio");
            Assert.Equal(90000, updated.StopPositionMs);
        }

        [Fact]
        public void SettingsRepository_CRUD_Works()
        {
            var repo = new SettingsRepository(_database);

            // Set default / initial
            repo.Set("Theme", "Dark");
            Assert.Equal("Dark", repo.Get("Theme"));

            // Set update/conflict
            repo.Set("Theme", "Light");
            Assert.Equal("Light", repo.Get("Theme"));

            // Get fallback
            Assert.Equal("100", repo.Get("Volume", "100"));
        }
    }
}
