using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LibVLCSharp.Shared;

namespace MediaPlayer.Core.Playback
{
    public class PlayerService : IPlayerService
    {
        private LibVLC? _libVLC;
        private LibVLCSharp.Shared.MediaPlayer? _mediaPlayer;
        private string? _currentMediaPath;
        private readonly List<string> _recentVlcErrors = new();
        private bool _isDisposed;
        private long _audioDelayMs;
        private long _subtitleDelayMs;

        public PlaybackState State { get; private set; } = PlaybackState.Stopped;
        public TimeSpan Position { get; private set; } = TimeSpan.Zero;
        public TimeSpan Duration { get; private set; } = TimeSpan.Zero;

        public event EventHandler<TimeSpan>? PositionChanged;
        public event EventHandler<TimeSpan>? DurationChanged;
        public event EventHandler<PlaybackState>? StateChanged;
        public event EventHandler? EndReached;
        public event EventHandler<PlaybackException>? PlaybackErrorOccurred;

        public const float MinRate = 0.5f;
        public const float MaxRate = 2.0f;

        public float Volume
        {
            get => _mediaPlayer?.Volume ?? 0f;
            set
            {
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.Volume = (int)value;
                }
            }
        }

        public float PlaybackRate
        {
            get => _mediaPlayer?.Rate ?? 1.0f;
            set => SetRate(value);
        }

        public long AudioDelay
        {
            get => _audioDelayMs;
            set
            {
                _audioDelayMs = value;
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.SetAudioDelay(value * 1000);
                }
            }
        }

        public long SubtitleDelay
        {
            get => _subtitleDelayMs;
            set
            {
                _subtitleDelayMs = value;
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.SetSpuDelay(value * 1000);
                }
            }
        }

        public LibVLCSharp.Shared.MediaPlayer? UnderlyingPlayer => _mediaPlayer;

        public PlayerService()
        {
            LibVLCSharp.Shared.Core.Initialize();
            _libVLC = new LibVLC(enableDebugLogs: true);
            _libVLC.Log += LibVLC_Log;
            
            _mediaPlayer = new LibVLCSharp.Shared.MediaPlayer(_libVLC);
            SetupPlayerEvents();
        }

        private void SetupPlayerEvents()
        {
            if (_mediaPlayer == null) return;

            _mediaPlayer.TimeChanged += (s, e) =>
            {
                Position = TimeSpan.FromMilliseconds(e.Time);
                PositionChanged?.Invoke(this, Position);
            };

            _mediaPlayer.LengthChanged += (s, e) =>
            {
                Duration = TimeSpan.FromMilliseconds(e.Length);
                DurationChanged?.Invoke(this, Duration);
            };

            _mediaPlayer.Playing += (s, e) =>
            {
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.SetAudioDelay(_audioDelayMs * 1000);
                    _mediaPlayer.SetSpuDelay(_subtitleDelayMs * 1000);
                }
                UpdateState(PlaybackState.Playing);
            };
            _mediaPlayer.Paused += (s, e) => UpdateState(PlaybackState.Paused);
            _mediaPlayer.Stopped += (s, e) => UpdateState(PlaybackState.Stopped);

            _mediaPlayer.EndReached += (s, e) =>
            {
                UpdateState(PlaybackState.Ended);
                EndReached?.Invoke(this, EventArgs.Empty);
            };

            _mediaPlayer.EncounteredError += (s, e) =>
            {
                UpdateState(PlaybackState.Error);
                string errorMsg;
                lock (_recentVlcErrors)
                {
                    errorMsg = string.Join("; ", _recentVlcErrors);
                }
                var path = _currentMediaPath ?? "unknown";
                var ex = new PlaybackException($"LibVLC encountered playback error: {errorMsg}", path);
                PlaybackErrorOccurred?.Invoke(this, ex);
            };

            _mediaPlayer.Buffering += (s, e) =>
            {
                if (e.Cache < 100.0f)
                {
                    UpdateState(PlaybackState.Buffering);
                }
                else if (State == PlaybackState.Buffering)
                {
                    UpdateState(PlaybackState.Playing);
                }
            };
        }

        private void UpdateState(PlaybackState newState)
        {
            if (State != newState)
            {
                State = newState;
                StateChanged?.Invoke(this, State);
            }
        }

        private void LibVLC_Log(object? sender, LogEventArgs e)
        {
            if (e.Level == LogLevel.Error)
            {
                lock (_recentVlcErrors)
                {
                    if (_recentVlcErrors.Count >= 5)
                    {
                        _recentVlcErrors.RemoveAt(0);
                    }
                    _recentVlcErrors.Add(e.Message);
                }
            }
        }

        public void Play(string pathOrUrl)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl)) return;

            Stop();
            _currentMediaPath = pathOrUrl;

            lock (_recentVlcErrors)
            {
                _recentVlcErrors.Clear();
            }

            bool isLocation = Uri.TryCreate(pathOrUrl, UriKind.Absolute, out var uri) && uri.Scheme != Uri.UriSchemeFile;
            var type = isLocation ? FromType.FromLocation : FromType.FromPath;

            var media = new Media(_libVLC!, pathOrUrl, type);
            _mediaPlayer!.Media = media;
            _mediaPlayer.Play();
        }

        public void Pause()
        {
            _mediaPlayer?.Pause();
        }

        public void Stop()
        {
            _mediaPlayer?.Stop();
            Position = TimeSpan.Zero;
            Duration = TimeSpan.Zero;
            UpdateState(PlaybackState.Stopped);
        }

        public void Resume()
        {
            if (State == PlaybackState.Paused || State == PlaybackState.Stopped || State == PlaybackState.Ended)
            {
                _mediaPlayer?.Play();
            }
        }

        public void Seek(TimeSpan position)
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Time = (long)position.TotalMilliseconds;
            }
        }

        public void SetRate(float rate)
        {
            if (rate < MinRate) rate = MinRate;
            if (rate > MaxRate) rate = MaxRate;

            if (_mediaPlayer != null)
            {
                _mediaPlayer.SetRate(rate);
            }
        }

        public void SetAudioDelay(long delayMs)
        {
            AudioDelay = delayMs;
        }

        public void SetSubtitleDelay(long delayMs)
        {
            SubtitleDelay = delayMs;
        }

        public IEnumerable<MediaTrack> GetAudioTracks()
        {
            if (_mediaPlayer == null) return Enumerable.Empty<MediaTrack>();
            return _mediaPlayer.AudioTrackDescription.Select(t => new MediaTrack(t.Id, t.Name));
        }

        public void SetAudioTrack(int id)
        {
            _mediaPlayer?.SetAudioTrack(id);
        }

        public IEnumerable<MediaTrack> GetSubtitleTracks()
        {
            if (_mediaPlayer == null) return Enumerable.Empty<MediaTrack>();
            return _mediaPlayer.SpuDescription.Select(t => new MediaTrack(t.Id, t.Name));
        }

        public void SetSubtitleTrack(int id)
        {
            _mediaPlayer?.SetSpu(id);
        }

        public bool LoadExternalSubtitle(string path)
        {
            if (_mediaPlayer == null || string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;

            return _mediaPlayer.AddSlave(MediaSlaveType.Subtitle, path, select: true);
        }

        public void OpenNetworkStream(string url)
        {
            Play(url);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                if (disposing)
                {
                    if (_mediaPlayer != null)
                    {
                        _mediaPlayer.Stop();
                        _mediaPlayer.Dispose();
                        _mediaPlayer = null;
                    }
                    if (_libVLC != null)
                    {
                        _libVLC.Log -= LibVLC_Log;
                        _libVLC.Dispose();
                        _libVLC = null;
                    }
                }
                _isDisposed = true;
            }
        }
    }
}
