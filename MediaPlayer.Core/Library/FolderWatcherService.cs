using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Library
{
    public interface IFolderWatcherService : IDisposable
    {
        void StartMonitoring();
        void StopMonitoring();
        void AddFolder(string path, string mediaType);
        void RemoveFolder(string path);
    }

    public class FolderWatcherService : IFolderWatcherService
    {
        private readonly ILibraryScanService _scanService;
        private readonly IThumbnailService _thumbnailService;
        private readonly IAudioRepository _audioRepo;
        private readonly IVideoRepository _videoRepo;

        private readonly ConcurrentDictionary<string, (FileSystemWatcher Watcher, string MediaType)> _watchers = new();

        // Debounce collections
        private readonly ConcurrentDictionary<string, string> _pendingScans = new(); // FilePath -> MediaType
        private readonly ConcurrentQueue<(string FilePath, string MediaType)> _pendingDeletes = new();

        private Timer? _debounceTimer;
        private readonly object _timerLock = new();
        private const int DebounceDelayMs = 500;

        public FolderWatcherService(
            ILibraryScanService scanService,
            IThumbnailService thumbnailService,
            IAudioRepository audioRepo,
            IVideoRepository videoRepo)
        {
            _scanService = scanService ?? throw new ArgumentNullException(nameof(scanService));
            _thumbnailService = thumbnailService ?? throw new ArgumentNullException(nameof(thumbnailService));
            _audioRepo = audioRepo ?? throw new ArgumentNullException(nameof(audioRepo));
            _videoRepo = videoRepo ?? throw new ArgumentNullException(nameof(videoRepo));
        }

        public void StartMonitoring()
        {
            StopMonitoring();

            // Load existing folders from scanner service
            var folders = _scanService.GetWatchedFolders();
            foreach (var folder in folders)
            {
                AddFolder(folder.Path, folder.MediaType);
            }
        }

        public void StopMonitoring()
        {
            foreach (var key in _watchers.Keys)
            {
                RemoveFolder(key);
            }

            lock (_timerLock)
            {
                _debounceTimer?.Dispose();
                _debounceTimer = null;
            }
            _pendingScans.Clear();
            _pendingDeletes.Clear();
        }

        public void AddFolder(string path, string mediaType)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return;

            if (_watchers.ContainsKey(path)) return;

            try
            {
                var watcher = new FileSystemWatcher(path)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
                };

                watcher.Created += (s, e) => OnFileChanged(e.FullPath, mediaType);
                watcher.Changed += (s, e) => OnFileChanged(e.FullPath, mediaType);
                watcher.Deleted += (s, e) => OnFileDeleted(e.FullPath, mediaType);
                watcher.Renamed += (s, e) => OnFileRenamed(e.OldFullPath, e.FullPath, mediaType);

                watcher.EnableRaisingEvents = true;

                _watchers.TryAdd(path, (watcher, mediaType));
            }
            catch
            {
                // Ignore transient watch errors (e.g. access denied)
            }
        }

        public void RemoveFolder(string path)
        {
            if (_watchers.TryRemove(path, out var entry))
            {
                try
                {
                    entry.Watcher.EnableRaisingEvents = false;
                    entry.Watcher.Dispose();
                }
                catch
                {
                    // Ignore disposal errors
                }
            }
        }

        private void OnFileChanged(string filePath, string mediaType)
        {
            if (IsTempFile(filePath)) return;

            _pendingScans[filePath] = mediaType;
            ResetDebounceTimer();
        }

        private void OnFileDeleted(string filePath, string mediaType)
        {
            if (IsTempFile(filePath)) return;

            _pendingDeletes.Enqueue((filePath, mediaType));
            ResetDebounceTimer();
        }

        private void OnFileRenamed(string oldPath, string newPath, string mediaType)
        {
            OnFileDeleted(oldPath, mediaType);
            OnFileChanged(newPath, mediaType);
        }

        private bool IsTempFile(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            return ext.EndsWith("~") || ext.StartsWith(".tmp") || ext == ".crdownload";
        }

        private void ResetDebounceTimer()
        {
            lock (_timerLock)
            {
                _debounceTimer?.Dispose();
                _debounceTimer = new Timer(DebounceCallback, null, DebounceDelayMs, Timeout.Infinite);
            }
        }

        private void DebounceCallback(object? state)
        {
            // Drain deletes
            while (_pendingDeletes.TryDequeue(out var delete))
            {
                try
                {
                    if (delete.MediaType == "Audio")
                    {
                        var item = _audioRepo.GetByFilePath(delete.FilePath);
                        if (item != null)
                        {
                            _audioRepo.Delete(item.Id);
                            _thumbnailService.InvalidateCache(delete.FilePath);
                        }
                    }
                    else if (delete.MediaType == "Video")
                    {
                        var item = _videoRepo.GetByFilePath(delete.FilePath);
                        if (item != null)
                        {
                            _videoRepo.Delete(item.Id);
                            _thumbnailService.InvalidateCache(delete.FilePath);
                        }
                    }
                }
                catch
                {
                    // Fail-safe per item deletion
                }
            }

            // Drain scans
            var scans = _pendingScans.ToArray();
            _pendingScans.Clear();

            foreach (var scan in scans)
            {
                Task.Run(async () =>
                {
                    try
                    {
                        await _scanService.ScanFileAsync(scan.Key, scan.Value);
                    }
                    catch
                    {
                        // Fail-safe per item scanning
                    }
                });
            }
        }

        public void Dispose()
        {
            StopMonitoring();
        }
    }
}
