using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LibVLCSharp.Shared;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Library
{
    public class ScanProgressEventArgs : EventArgs
    {
        public string CurrentFile { get; }
        public int FilesProcessed { get; }
        public int TotalFiles { get; }
        public bool IsComplete { get; }

        public ScanProgressEventArgs(string currentFile, int filesProcessed, int totalFiles, bool isComplete)
        {
            CurrentFile = currentFile;
            FilesProcessed = filesProcessed;
            TotalFiles = totalFiles;
            IsComplete = isComplete;
        }
    }

    public interface ILibraryScanService
    {
        event EventHandler<ScanProgressEventArgs>? ScanProgressChanged;
        Task StartScanAsync();
        void AddWatchedFolder(string path, string mediaType);
        void RemoveWatchedFolder(int id);
        IEnumerable<WatchedFolder> GetWatchedFolders();
        Task ScanFileAsync(string filePath, string mediaType);
    }

    public class LibraryScanService : ILibraryScanService
    {
        private readonly IWatchedFolderRepository _folderRepo;
        private readonly IAudioRepository _audioRepo;
        private readonly IVideoRepository _videoRepo;
        private readonly IMetadataService _metadataService;
        private readonly IThumbnailService _thumbnailService;
        private readonly LibVLC? _libVLC;

        public event EventHandler<ScanProgressEventArgs>? ScanProgressChanged;

        private static readonly string[] AudioExtensions = { ".mp3", ".flac", ".wav", ".m4a", ".ogg" };
        private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".mov" };

        public LibraryScanService(
            IWatchedFolderRepository folderRepo,
            IAudioRepository audioRepo,
            IVideoRepository videoRepo,
            IMetadataService metadataService,
            IThumbnailService thumbnailService)
        {
            _folderRepo = folderRepo ?? throw new ArgumentNullException(nameof(folderRepo));
            _audioRepo = audioRepo ?? throw new ArgumentNullException(nameof(audioRepo));
            _videoRepo = videoRepo ?? throw new ArgumentNullException(nameof(videoRepo));
            _metadataService = metadataService ?? throw new ArgumentNullException(nameof(metadataService));
            _thumbnailService = thumbnailService ?? throw new ArgumentNullException(nameof(thumbnailService));

            try
            {
                LibVLCSharp.Shared.Core.Initialize();
                _libVLC = new LibVLC("--quiet");
            }
            catch
            {
                // head-less VLC fail safe
            }
        }

        public void AddWatchedFolder(string path, string mediaType)
        {
            if (string.IsNullOrWhiteSpace(path)) return;

            var existing = _folderRepo.GetByPath(path);
            if (existing == null)
            {
                _folderRepo.Insert(new WatchedFolder { Path = path, MediaType = mediaType });
            }
        }

        public void RemoveWatchedFolder(int id)
        {
            _folderRepo.Delete(id);
        }

        public IEnumerable<WatchedFolder> GetWatchedFolders()
        {
            return _folderRepo.GetAll();
        }

        public async Task StartScanAsync()
        {
            var folders = _folderRepo.GetAll().ToList();
            if (folders.Count == 0)
            {
                ScanProgressChanged?.Invoke(this, new ScanProgressEventArgs(string.Empty, 0, 0, true));
                return;
            }

            // Gather all candidate files
            var filesToProcess = new List<(string FilePath, string MediaType)>();
            foreach (var folder in folders)
            {
                if (!Directory.Exists(folder.Path))
                {
                    // Unreachable watched folder (e.g. drive unplugged)
                    // Log and skip for this scan run
                    continue;
                }

                try
                {
                    var files = Directory.EnumerateFiles(folder.Path, "*.*", SearchOption.AllDirectories);
                    foreach (var file in files)
                    {
                        string ext = Path.GetExtension(file).ToLower();
                        if (folder.MediaType == "Audio" && AudioExtensions.Contains(ext))
                        {
                            filesToProcess.Add((file, "Audio"));
                        }
                        else if (folder.MediaType == "Video" && VideoExtensions.Contains(ext))
                        {
                            filesToProcess.Add((file, "Video"));
                        }
                    }
                }
                catch
                {
                    // Ignore transient folder read access errors
                }
            }

            int total = filesToProcess.Count;
            if (total == 0)
            {
                ScanProgressChanged?.Invoke(this, new ScanProgressEventArgs(string.Empty, 0, 0, true));
                return;
            }

            for (int i = 0; i < total; i++)
            {
                var current = filesToProcess[i];
                ScanProgressChanged?.Invoke(this, new ScanProgressEventArgs(current.FilePath, i, total, false));

                try
                {
                    await ScanFileAsync(current.FilePath, current.MediaType);
                }
                catch
                {
                    // Ignore per-file scan failure gracefully and skip corrupt tracks
                }
            }

            ScanProgressChanged?.Invoke(this, new ScanProgressEventArgs(string.Empty, total, total, true));
        }

        public async Task ScanFileAsync(string filePath, string mediaType)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            if (mediaType == "Audio")
            {
                var existing = _audioRepo.GetByFilePath(filePath);
                if (existing != null)
                {
                    // Verify if file has changed
                    if (File.GetLastWriteTimeUtc(filePath) <= existing.DateAdded.ToUniversalTime())
                    {
                        return; // Cache hit - unchanged
                    }
                }

                await ScanAudioFileInternalAsync(filePath, existing);
            }
            else if (mediaType == "Video")
            {
                var existing = _videoRepo.GetByFilePath(filePath);
                if (existing != null)
                {
                    // Verify if file has changed
                    if (File.GetLastWriteTimeUtc(filePath) <= existing.DateAdded.ToUniversalTime())
                    {
                        return; // Cache hit - unchanged
                    }
                }

                await ScanVideoFileInternalAsync(filePath, existing);
            }
        }

        private async Task ScanAudioFileInternalAsync(string filePath, AudioItem? existing)
        {
            string? title = null;
            string? artist = null;
            string? album = null;
            string? genre = null;
            int? trackNo = null;
            long durationMs = 0;

            // 1. TagLibSharp pipeline (highly reliable for audio tags)
            try
            {
                using var tagFile = TagLib.File.Create(filePath);
                title = tagFile.Tag.Title;
                artist = tagFile.Tag.FirstPerformer;
                album = tagFile.Tag.Album;
                genre = tagFile.Tag.FirstGenre;
                if (tagFile.Tag.Track > 0) trackNo = (int)tagFile.Tag.Track;
                durationMs = (long)tagFile.Properties.Duration.TotalMilliseconds;
            }
            catch
            {
                // TagLib fail-safe, fall through to VLC parse
            }

            // 2. LibVLC parse fallback if details are still empty
            if (_libVLC != null && (durationMs == 0 || string.IsNullOrWhiteSpace(title)))
            {
                try
                {
                    using var media = new Media(_libVLC, filePath, FromType.FromPath);
                    var parseResult = await media.Parse(MediaParseOptions.ParseLocal);
                    if (parseResult == MediaParsedStatus.Done)
                    {
                        if (durationMs == 0) durationMs = media.Duration;
                        if (string.IsNullOrWhiteSpace(title)) title = media.Meta(MetadataType.Title);
                        if (string.IsNullOrWhiteSpace(artist)) artist = media.Meta(MetadataType.Artist);
                        if (string.IsNullOrWhiteSpace(album)) album = media.Meta(MetadataType.Album);
                        if (string.IsNullOrWhiteSpace(genre)) genre = media.Meta(MetadataType.Genre);

                        if (trackNo == null && int.TryParse(media.Meta(MetadataType.TrackNumber), out int tn))
                        {
                            trackNo = tn;
                        }
                    }
                }
                catch
                {
                    // LibVLC fallback error
                }
            }

            // 3. Normalize metadata
            var normalized = _metadataService.NormalizeMetadata(filePath, title, artist, album);

            // 4. Extract album art
            string? albumArtPath = _thumbnailService.GetAudioThumbnail(filePath);

            if (existing == null)
            {
                var audioItem = new AudioItem
                {
                    FilePath = filePath,
                    Title = normalized.Title,
                    Artist = normalized.Artist,
                    Album = normalized.Album,
                    Genre = genre,
                    TrackNo = trackNo,
                    DurationMs = durationMs,
                    AlbumArtPath = albumArtPath,
                    DateAdded = DateTime.UtcNow,
                    PlayCount = 0
                };
                _audioRepo.Insert(audioItem);
            }
            else
            {
                existing.Title = normalized.Title;
                existing.Artist = normalized.Artist;
                existing.Album = normalized.Album;
                existing.Genre = genre;
                existing.TrackNo = trackNo;
                existing.DurationMs = durationMs;
                existing.AlbumArtPath = albumArtPath;
                // Preserve DateAdded and PlayCount
                _audioRepo.Update(existing);
            }
        }

        private async Task ScanVideoFileInternalAsync(string filePath, VideoItem? existing)
        {
            string? title = null;
            string? resolution = null;
            string? codec = null;
            long durationMs = 0;

            // 1. LibVLC parse (best for video tracks, codecs, and resolution)
            if (_libVLC != null)
            {
                try
                {
                    using var media = new Media(_libVLC, filePath, FromType.FromPath);
                    var parseResult = await media.Parse(MediaParseOptions.ParseLocal);
                    if (parseResult == MediaParsedStatus.Done)
                    {
                        durationMs = media.Duration;
                        title = media.Meta(MetadataType.Title);

                        if (media.Tracks.Any(t => t.TrackType == TrackType.Video))
                        {
                            var videoTrack = media.Tracks.First(t => t.TrackType == TrackType.Video);
                            resolution = $"{videoTrack.Data.Video.Width}x{videoTrack.Data.Video.Height}";
                            codec = FourCCToString(videoTrack.Codec);
                        }
                    }
                }
                catch
                {
                    // VLC video parse error
                }
            }

            // 2. TagLibSharp fallback for duration if VLC failed
            if (durationMs == 0)
            {
                try
                {
                    using var tagFile = TagLib.File.Create(filePath);
                    durationMs = (long)tagFile.Properties.Duration.TotalMilliseconds;
                    if (string.IsNullOrWhiteSpace(title)) title = tagFile.Tag.Title;
                }
                catch
                {
                    // TagLib video parse error
                }
            }

            // 3. Normalize metadata
            var normalized = _metadataService.NormalizeMetadata(filePath, title, null, null);

            // 4. Capture thumbnail frame
            string? thumbnailPath = _thumbnailService.GetVideoThumbnail(filePath);

            if (existing == null)
            {
                var videoItem = new VideoItem
                {
                    FilePath = filePath,
                    Title = normalized.Title,
                    DurationMs = durationMs,
                    Resolution = resolution,
                    Codec = codec,
                    ThumbnailPath = thumbnailPath,
                    DateAdded = DateTime.UtcNow,
                    PlayCount = 0
                };
                _videoRepo.Insert(videoItem);
            }
            else
            {
                existing.Title = normalized.Title;
                existing.DurationMs = durationMs;
                existing.Resolution = resolution;
                existing.Codec = codec;
                existing.ThumbnailPath = thumbnailPath;
                _videoRepo.Update(existing);
            }
        }

        private static string FourCCToString(uint fourcc)
        {
            if (fourcc == 0) return "Unknown";
            byte[] bytes = BitConverter.GetBytes(fourcc);
            try
            {
                string codecStr = Encoding.ASCII.GetString(bytes).Trim();
                // Ensure printable characters only
                if (codecStr.All(c => c >= 32 && c <= 126))
                {
                    return codecStr;
                }
            }
            catch
            {
                // Fall through to hexadecimal representation
            }
            return $"0x{fourcc:X}";
        }
    }
}
