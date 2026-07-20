using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LibVLCSharp.Shared;

namespace MediaPlayer.Core.Library
{
    public interface IThumbnailService
    {
        string? GetAudioThumbnail(string audioPath);
        string? GetVideoThumbnail(string videoPath);
        void InvalidateCache(string mediaPath);
    }

    public class ThumbnailService : IThumbnailService
    {
        private readonly string _cacheDirectory;
        private readonly LibVLC? _libVLC;

        public ThumbnailService()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _cacheDirectory = Path.Combine(localAppData, "MediaPlayer", "Thumbnails");
            Directory.CreateDirectory(_cacheDirectory);

            try
            {
                LibVLCSharp.Shared.Core.Initialize();
                _libVLC = new LibVLC("--quiet"); // run quietly
            }
            catch
            {
                // Headless LibVLC fail safe
            }
        }

        public string? GetAudioThumbnail(string audioPath)
        {
            if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
                return null;

            string cachePath = GetCachePath(audioPath, ".jpg");

            // Invalidation check
            if (File.Exists(cachePath))
            {
                if (File.GetLastWriteTimeUtc(audioPath) > File.GetLastWriteTimeUtc(cachePath))
                {
                    InvalidateCache(audioPath);
                }
                else
                {
                    return cachePath;
                }
            }

            try
            {
                // 1. Extract embedded art using TagLibSharp
                using var tagFile = TagLib.File.Create(audioPath);
                if (tagFile.Tag.Pictures != null && tagFile.Tag.Pictures.Length > 0)
                {
                    var pic = tagFile.Tag.Pictures[0];
                    byte[] data = pic.Data.Data;
                    File.WriteAllBytes(cachePath, data);
                    return cachePath;
                }
            }
            catch
            {
                // Ignore parsing errors, fall through to folder level check
            }

            // 2. Fallback to folder-level cover.jpg or folder.jpg
            try
            {
                string? directory = Path.GetDirectoryName(audioPath);
                if (directory != null && Directory.Exists(directory))
                {
                    var allowedNames = new[] { "cover.jpg", "cover.png", "folder.jpg", "folder.png" };
                    var files = Directory.GetFiles(directory);
                    var folderArt = files.FirstOrDefault(f =>
                        allowedNames.Contains(Path.GetFileName(f).ToLower()));

                    if (folderArt != null)
                    {
                        return folderArt; // Return the path to folder level art directly
                    }
                }
            }
            catch
            {
                // Ignore folder access errors
            }

            return null; // Signals UI to render default placeholder
        }

        public string? GetVideoThumbnail(string videoPath)
        {
            if (_libVLC == null || string.IsNullOrWhiteSpace(videoPath) || !File.Exists(videoPath))
                return null;

            string cachePath = GetCachePath(videoPath, ".png");

            // Invalidation check
            if (File.Exists(cachePath))
            {
                if (File.GetLastWriteTimeUtc(videoPath) > File.GetLastWriteTimeUtc(cachePath))
                {
                    InvalidateCache(videoPath);
                }
                else
                {
                    return cachePath;
                }
            }

            try
            {
                using var mp = new LibVLCSharp.Shared.MediaPlayer(_libVLC);
                using var media = new Media(_libVLC, videoPath, FromType.FromPath);
                mp.Media = media;
                mp.Mute = true; // Avoid audio playing during capture

                var tcs = new TaskCompletionSource<bool>();
                mp.Playing += (s, e) => tcs.TrySetResult(true);
                mp.EncounteredError += (s, e) => tcs.TrySetResult(false);

                mp.Play();

                // Wait up to 2.5s for video playback to register and load
                if (Task.Run(() => tcs.Task).Wait(2500) && tcs.Task.Result)
                {
                    // Allow small time window for decoder to feed frames
                    Thread.Sleep(500);

                    // Take snapshot (width/height = 0 preserves aspect ratio of source)
                    bool taken = mp.TakeSnapshot(0, cachePath, 0, 0);
                    mp.Stop();

                    if (taken && File.Exists(cachePath))
                    {
                        return cachePath;
                    }
                }
                else
                {
                    mp.Stop();
                }
            }
            catch
            {
                // Failure during LibVLC snapshot run
            }

            return null;
        }

        public void InvalidateCache(string mediaPath)
        {
            if (string.IsNullOrWhiteSpace(mediaPath)) return;

            string[] extensions = { ".jpg", ".png" };
            foreach (var ext in extensions)
            {
                string cachePath = GetCachePath(mediaPath, ext);
                if (File.Exists(cachePath))
                {
                    try
                    {
                        File.Delete(cachePath);
                    }
                    catch
                    {
                        // Ignore deletions locked by UI
                    }
                }
            }
        }

        private string GetCachePath(string mediaPath, string ext)
        {
            using var md5 = MD5.Create();
            byte[] hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(mediaPath));
            string hashStr = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            return Path.Combine(_cacheDirectory, $"{hashStr}{ext}");
        }
    }
}
