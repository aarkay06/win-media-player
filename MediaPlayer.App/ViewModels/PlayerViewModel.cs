using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MediaPlayer.Core.Playback;

namespace MediaPlayer.App.ViewModels
{
    public class NowPlayingItem : ObservableObject
    {
        private string _title = string.Empty;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string _subtitle = string.Empty;
        public string Subtitle
        {
            get => _subtitle;
            set => SetProperty(ref _subtitle, value);
        }

        private string _thumbnailPath = string.Empty;
        public string ThumbnailPath
        {
            get => _thumbnailPath;
            set => SetProperty(ref _thumbnailPath, value);
        }
    }

    public partial class PlayerViewModel : ObservableObject
    {
        private readonly IPlayerService _playerService;
        private readonly DispatcherTimer _throttledTimer;
        private float _lastVolume = 80f;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        private TimeSpan _currentPosition = TimeSpan.Zero;

        [ObservableProperty]
        private TimeSpan _duration = TimeSpan.Zero;

        [ObservableProperty]
        private float _volume = 80f;

        [ObservableProperty]
        private float _playbackRate = 1.0f;

        [ObservableProperty]
        private NowPlayingItem? _nowPlayingItem;

        [ObservableProperty]
        private bool _hasError;

        [ObservableProperty]
        private bool _isBuffering;

        [ObservableProperty]
        private bool _isMuted;

        [ObservableProperty]
        private bool _isShuffleEnabled;

        [ObservableProperty]
        private bool _isRepeatAll;

        [ObservableProperty]
        private bool _isRepeatOne;

        [ObservableProperty]
        private long _audioDelay;

        [ObservableProperty]
        private long _subtitleDelay;

        [ObservableProperty]
        private MediaTrack? _selectedAudioTrack;

        [ObservableProperty]
        private MediaTrack? _selectedSubtitleTrack;

        [ObservableProperty]
        private bool _isUserSeeking;

        public ObservableCollection<MediaTrack> AvailableAudioTracks { get; } = new();
        public ObservableCollection<MediaTrack> AvailableSubtitleTracks { get; } = new();

        public IRelayCommand PlayPauseCommand { get; }
        public IRelayCommand StopCommand { get; }
        public IRelayCommand NextCommand { get; }
        public IRelayCommand PreviousCommand { get; }
        public IRelayCommand ToggleMuteCommand { get; }
        public IRelayCommand ToggleShuffleCommand { get; }
        public IRelayCommand ToggleRepeatCommand { get; }
        public IRelayCommand IncrementAudioDelayCommand { get; }
        public IRelayCommand DecrementAudioDelayCommand { get; }
        public IRelayCommand IncrementSubtitleDelayCommand { get; }
        public IRelayCommand DecrementSubtitleDelayCommand { get; }
        public IRelayCommand LoadExternalSubtitleCommand { get; }

        public PlayerViewModel(IPlayerService playerService)
        {
            _playerService = playerService ?? throw new ArgumentNullException(nameof(playerService));

            // Initialize command bindings
            PlayPauseCommand = new RelayCommand(ExecutePlayPause, CanExecuteControls);
            StopCommand = new RelayCommand(ExecuteStop, CanExecuteControls);
            NextCommand = new RelayCommand(ExecuteNext, CanExecuteControls);
            PreviousCommand = new RelayCommand(ExecutePrevious, CanExecuteControls);
            ToggleMuteCommand = new RelayCommand(ExecuteToggleMute);
            ToggleShuffleCommand = new RelayCommand(ExecuteToggleShuffle);
            ToggleRepeatCommand = new RelayCommand(ExecuteToggleRepeat);
            IncrementAudioDelayCommand = new RelayCommand(ExecuteIncrementAudioDelay);
            DecrementAudioDelayCommand = new RelayCommand(ExecuteDecrementAudioDelay);
            IncrementSubtitleDelayCommand = new RelayCommand(ExecuteIncrementSubtitleDelay);
            DecrementSubtitleDelayCommand = new RelayCommand(ExecuteDecrementSubtitleDelay);
            LoadExternalSubtitleCommand = new RelayCommand(ExecuteLoadExternalSubtitle);

            // Initialize throttled timer for position/duration updates
            _throttledTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _throttledTimer.Tick += ThrottledTimer_Tick;

            // Wire service events (marshal to UI thread)
            _playerService.StateChanged += PlayerService_StateChanged;
            _playerService.PlaybackErrorOccurred += PlayerService_PlaybackErrorOccurred;

            // Sync initial state
            SyncWithPlayerService();
        }

        private void SyncWithPlayerService()
        {
            Volume = _playerService.Volume;
            PlaybackRate = _playerService.PlaybackRate;
            AudioDelay = _playerService.AudioDelay;
            SubtitleDelay = _playerService.SubtitleDelay;
            UpdatePlaybackState(_playerService.State);
        }

        private void ThrottledTimer_Tick(object? sender, EventArgs e)
        {
            if (!IsUserSeeking)
            {
                CurrentPosition = _playerService.Position;
                Duration = _playerService.Duration;
            }
        }

        private void PlayerService_StateChanged(object? sender, PlaybackState state)
        {
            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                UpdatePlaybackState(state);
            }));
        }

        private void PlayerService_PlaybackErrorOccurred(object? sender, PlaybackException ex)
        {
            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                HasError = true;
                IsBuffering = false;
                IsPlaying = false;
                _throttledTimer.Stop();

                if (NowPlayingItem != null)
                {
                    // Warning badge state is active. Note: we don't display raw red error everywhere, just the de-emphasized details.
                    NowPlayingItem.Subtitle = "Playback Error";
                }
            }));
        }

        private void UpdatePlaybackState(PlaybackState state)
        {
            switch (state)
            {
                case PlaybackState.Playing:
                    IsPlaying = true;
                    IsBuffering = false;
                    HasError = false;
                    _throttledTimer.Start();
                    RefreshTracks();
                    break;
                case PlaybackState.Paused:
                    IsPlaying = false;
                    IsBuffering = false;
                    _throttledTimer.Stop();
                    break;
                case PlaybackState.Stopped:
                case PlaybackState.Ended:
                    IsPlaying = false;
                    IsBuffering = false;
                    _throttledTimer.Stop();
                    CurrentPosition = TimeSpan.Zero;
                    Duration = TimeSpan.Zero;
                    AvailableAudioTracks.Clear();
                    AvailableSubtitleTracks.Clear();
                    break;
                case PlaybackState.Buffering:
                    IsBuffering = true;
                    break;
            }

            PlayPauseCommand.NotifyCanExecuteChanged();
            StopCommand.NotifyCanExecuteChanged();
            NextCommand.NotifyCanExecuteChanged();
            PreviousCommand.NotifyCanExecuteChanged();
        }

        private bool CanExecuteControls()
        {
            // Allowed if media is loaded / not stopped
            return _playerService.State != PlaybackState.Stopped;
        }

        private void ExecutePlayPause()
        {
            if (_playerService.State == PlaybackState.Playing)
            {
                _playerService.Pause();
            }
            else
            {
                _playerService.Resume();
            }
        }

        private void ExecuteStop()
        {
            _playerService.Stop();
        }

        private void ExecuteNext()
        {
            // Stub for queue management next phase
        }

        private void ExecutePrevious()
        {
            // Stub for queue management next phase
        }

        private void ExecuteToggleMute()
        {
            IsMuted = !IsMuted;
            if (IsMuted)
            {
                _lastVolume = Volume;
                Volume = 0;
            }
            else
            {
                Volume = _lastVolume > 0 ? _lastVolume : 80f;
            }
        }

        private void ExecuteToggleShuffle()
        {
            IsShuffleEnabled = !IsShuffleEnabled;
        }

        private void ExecuteToggleRepeat()
        {
            if (!IsRepeatAll && !IsRepeatOne)
            {
                IsRepeatAll = true;
            }
            else if (IsRepeatAll)
            {
                IsRepeatAll = false;
                IsRepeatOne = true;
            }
            else
            {
                IsRepeatOne = false;
            }
        }

        private void ExecuteIncrementAudioDelay()
        {
            AudioDelay += 50;
        }

        private void ExecuteDecrementAudioDelay()
        {
            AudioDelay -= 50;
        }

        private void ExecuteIncrementSubtitleDelay()
        {
            SubtitleDelay += 50;
        }

        private void ExecuteDecrementSubtitleDelay()
        {
            SubtitleDelay -= 50;
        }

        private void ExecuteLoadExternalSubtitle()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Subtitle files (*.srt;*.ass)|*.srt;*.ass|All files (*.*)|*.*",
                Title = "Select Subtitle File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                bool loaded = _playerService.LoadExternalSubtitle(openFileDialog.FileName);
                if (loaded)
                {
                    RefreshTracks();
                }
            }
        }

        private void RefreshTracks()
        {
            // Load Audio Tracks
            var audioTracks = _playerService.GetAudioTracks().ToList();
            AvailableAudioTracks.Clear();
            foreach (var track in audioTracks)
            {
                AvailableAudioTracks.Add(track);
            }

            int activeAudioTrackId = _playerService.UnderlyingPlayer?.AudioTrack ?? -1;
            SelectedAudioTrack = AvailableAudioTracks.FirstOrDefault(t => t.Id == activeAudioTrackId);

            // Load Subtitle Tracks
            var subtitleTracks = _playerService.GetSubtitleTracks().ToList();
            AvailableSubtitleTracks.Clear();
            foreach (var track in subtitleTracks)
            {
                AvailableSubtitleTracks.Add(track);
            }

            int activeSubTrackId = _playerService.UnderlyingPlayer?.Spu ?? -1;
            SelectedSubtitleTrack = AvailableSubtitleTracks.FirstOrDefault(t => t.Id == activeSubTrackId);
        }

        // Partial methods invoked on property changes by CommunityToolkit.Mvvm source generators
        partial void OnVolumeChanged(float value)
        {
            if (value > 0 && IsMuted)
            {
                IsMuted = false;
            }
            _playerService.Volume = value;
        }

        partial void OnPlaybackRateChanged(float value)
        {
            _playerService.PlaybackRate = value;
        }

        partial void OnAudioDelayChanged(long value)
        {
            _playerService.AudioDelay = value;
        }

        partial void OnSubtitleDelayChanged(long value)
        {
            _playerService.SubtitleDelay = value;
        }

        partial void OnSelectedAudioTrackChanged(MediaTrack? value)
        {
            if (value != null)
            {
                _playerService.SetAudioTrack(value.Id);
            }
        }

        partial void OnSelectedSubtitleTrackChanged(MediaTrack? value)
        {
            if (value != null)
            {
                _playerService.SetSubtitleTrack(value.Id);
            }
        }

        // Public helper to force mock states during QA testing
        public void SetMockState(string title, string subtitle, string thumbnailPath, PlaybackState state, bool isBuffering, bool hasError)
        {
            if (state == PlaybackState.Stopped)
            {
                NowPlayingItem = null;
                IsPlaying = false;
                IsBuffering = false;
                HasError = false;
                _throttledTimer.Stop();
                CurrentPosition = TimeSpan.Zero;
                Duration = TimeSpan.Zero;
                return;
            }

            NowPlayingItem = new NowPlayingItem
            {
                Title = title,
                Subtitle = subtitle,
                ThumbnailPath = thumbnailPath
            };

            IsPlaying = (state == PlaybackState.Playing);
            IsBuffering = isBuffering;
            HasError = hasError;

            if (IsPlaying)
            {
                _throttledTimer.Start();
            }
            else
            {
                _throttledTimer.Stop();
            }
        }
    }
}
