using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Microsoft.Extensions.DependencyInjection;
using MediaPlayer.Core.Playback;
using LibVLCSharp.Shared;

namespace MediaPlayer.App
{
    public partial class MainWindow : Window
    {
        private readonly IPlayerService _playerService;
        private bool _isUpdatingSlider;
        private bool _isRefreshingTracks;

        public MainWindow() : this(App.ServiceProvider?.GetRequiredService<IPlayerService>() ?? throw new InvalidOperationException("DI not initialized"))
        {
        }

        public MainWindow(IPlayerService playerService)
        {
            _playerService = playerService;
            InitializeComponent();

            Loaded += MainWindow_Loaded;
            Unloaded += MainWindow_Unloaded;

            // Register event handlers
            _playerService.PositionChanged += PlayerService_PositionChanged;
            _playerService.DurationChanged += PlayerService_DurationChanged;
            _playerService.StateChanged += PlayerService_StateChanged;
            _playerService.PlaybackErrorOccurred += PlayerService_PlaybackErrorOccurred;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Bind VideoView
            VideoView.MediaPlayer = _playerService.UnderlyingPlayer;
            UpdateDelayTexts();
            TxtVolume_Update();
        }

        private void MainWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            _playerService.PositionChanged -= PlayerService_PositionChanged;
            _playerService.DurationChanged -= PlayerService_DurationChanged;
            _playerService.StateChanged -= PlayerService_StateChanged;
            _playerService.PlaybackErrorOccurred -= PlayerService_PlaybackErrorOccurred;
        }

        private void PlayerService_PositionChanged(object? sender, TimeSpan position)
        {
            Dispatcher.Invoke(() =>
            {
                if (_playerService.Duration.TotalMilliseconds > 0)
                {
                    _isUpdatingSlider = true;
                    SldPosition.Value = (position.TotalMilliseconds / _playerService.Duration.TotalMilliseconds) * 100.0;
                    _isUpdatingSlider = false;
                }
                UpdatePositionText(position, _playerService.Duration);
            });
        }

        private void PlayerService_DurationChanged(object? sender, TimeSpan duration)
        {
            Dispatcher.Invoke(() =>
            {
                UpdatePositionText(_playerService.Position, duration);
            });
        }

        private void PlayerService_StateChanged(object? sender, PlaybackState state)
        {
            Dispatcher.Invoke(() =>
            {
                TxtState.Text = state.ToString();

                if (state == PlaybackState.Playing)
                {
                    RefreshTrackDropdowns();
                    TxtErrors.Text = "None";
                    UpdateFormatText();
                }
                else if (state == PlaybackState.Stopped)
                {
                    TxtFormat.Text = "Unknown";
                    CboAudioTracks.Items.Clear();
                    CboSubtitleTracks.Items.Clear();
                }
            });
        }

        private void PlayerService_PlaybackErrorOccurred(object? sender, PlaybackException ex)
        {
            Dispatcher.Invoke(() =>
            {
                TxtErrors.Text = ex.Message;
            });
        }

        private void UpdatePositionText(TimeSpan current, TimeSpan duration)
        {
            TxtTimecode.Text = $"{current:hh\\:mm\\:ss} / {duration:hh\\:mm\\:ss}";
        }

        private void UpdateFormatText()
        {
            try
            {
                if (_playerService.UnderlyingPlayer?.Media != null)
                {
                    var media = _playerService.UnderlyingPlayer.Media;
                    var tracks = media.Tracks;
                    if (tracks != null && tracks.Length > 0)
                    {
                        bool hasVideo = tracks.Any(t => t.TrackType == TrackType.Video);
                        var videoTrack = tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                        bool hasAudio = tracks.Any(t => t.TrackType == TrackType.Audio);
                        var audioTrack = tracks.FirstOrDefault(t => t.TrackType == TrackType.Audio);

                        string videoDesc = hasVideo ? $"Video: {videoTrack.Data.Video.Width}x{videoTrack.Data.Video.Height}" : "Audio only";
                        string audioDesc = hasAudio ? $"Audio: {audioTrack.Data.Audio.Channels}ch" : "";
                        TxtFormat.Text = string.IsNullOrEmpty(audioDesc) ? videoDesc : $"{videoDesc}, {audioDesc}";
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to retrieve format info: {ex.Message}");
            }
            TxtFormat.Text = "Unknown";
        }

        private void RefreshTrackDropdowns()
        {
            Dispatcher.Invoke(() =>
            {
                _isRefreshingTracks = true;

                // Audio Tracks
                CboAudioTracks.Items.Clear();
                // Add default/disable option if applicable
                CboAudioTracks.Items.Add(new ComboBoxItem { Content = "Default/None", Tag = -1 });
                
                var audioTracks = _playerService.GetAudioTracks().ToList();
                foreach (var track in audioTracks)
                {
                    CboAudioTracks.Items.Add(new ComboBoxItem { Content = track.Name, Tag = track.Id });
                }

                // Set selected audio track
                if (_playerService.UnderlyingPlayer != null)
                {
                    var activeAudioId = _playerService.UnderlyingPlayer.AudioTrack;
                    var itemToSelect = CboAudioTracks.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (int)i.Tag == activeAudioId);
                    if (itemToSelect != null)
                        CboAudioTracks.SelectedItem = itemToSelect;
                    else
                        CboAudioTracks.SelectedIndex = 0;
                }

                // Subtitle Tracks
                CboSubtitleTracks.Items.Clear();
                CboSubtitleTracks.Items.Add(new ComboBoxItem { Content = "Disable Subtitles", Tag = -1 });
                
                var subTracks = _playerService.GetSubtitleTracks().ToList();
                foreach (var track in subTracks)
                {
                    CboSubtitleTracks.Items.Add(new ComboBoxItem { Content = track.Name, Tag = track.Id });
                }

                // Set selected subtitle track
                if (_playerService.UnderlyingPlayer != null)
                {
                    var activeSubId = _playerService.UnderlyingPlayer.Spu;
                    var itemToSelect = CboSubtitleTracks.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (int)i.Tag == activeSubId);
                    if (itemToSelect != null)
                        CboSubtitleTracks.SelectedItem = itemToSelect;
                    else
                        CboSubtitleTracks.SelectedIndex = 0;
                }

                _isRefreshingTracks = false;
            });
        }

        private void BtnBrowseFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Media Files|*.mp4;*.mkv;*.avi;*.mov;*.mp3;*.flac;*.wav;*.m4a;*.ogg|All Files|*.*"
            };
            if (openFileDialog.ShowDialog() == true)
            {
                TxtFilePath.Text = openFileDialog.FileName;
                _playerService.Play(openFileDialog.FileName);
            }
        }

        private void BtnPlayUrl_Click(object sender, RoutedEventArgs e)
        {
            var url = TxtStreamUrl.Text;
            if (!string.IsNullOrWhiteSpace(url))
            {
                _playerService.Play(url);
            }
        }

        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            if (_playerService.State == PlaybackState.Stopped || _playerService.State == PlaybackState.Ended || _playerService.State == PlaybackState.Error)
            {
                if (File.Exists(TxtFilePath.Text))
                {
                    _playerService.Play(TxtFilePath.Text);
                }
                else
                {
                    _playerService.Play(TxtStreamUrl.Text);
                }
            }
            else
            {
                _playerService.Resume();
            }
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            _playerService.Pause();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            _playerService.Stop();
        }

        private void BtnResume_Click(object sender, RoutedEventArgs e)
        {
            _playerService.Resume();
        }

        private void SldPosition_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUpdatingSlider && _playerService.Duration.TotalMilliseconds > 0)
            {
                var targetMs = (e.NewValue / 100.0) * _playerService.Duration.TotalMilliseconds;
                _playerService.Seek(TimeSpan.FromMilliseconds(targetMs));
            }
        }

        private void SldVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_playerService != null)
            {
                _playerService.Volume = (float)e.NewValue;
            }
        }

        private void TxtVolume_Update()
        {
            if (SldVolume != null && _playerService != null)
            {
                SldVolume.Value = _playerService.Volume;
            }
        }

        private void CboSpeed_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboSpeed == null || _playerService == null) return;
            if (CboSpeed.SelectedItem is ComboBoxItem item && float.TryParse(item.Tag?.ToString(), out float speed))
            {
                _playerService.SetRate(speed);
            }
        }

        private void CboAudioTracks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRefreshingTracks || _playerService == null) return;
            if (CboAudioTracks.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int id))
            {
                _playerService.SetAudioTrack(id);
            }
        }

        private void CboSubtitleTracks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRefreshingTracks || _playerService == null) return;
            if (CboSubtitleTracks.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int id))
            {
                _playerService.SetSubtitleTrack(id);
            }
        }

        private void BtnLoadSub_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Subtitle Files|*.srt;*.ass|All Files|*.*"
            };
            if (openFileDialog.ShowDialog() == true)
            {
                bool success = _playerService.LoadExternalSubtitle(openFileDialog.FileName);
                TxtExternalSubLoaded.Text = success ? Path.GetFileName(openFileDialog.FileName) : "Failed to load subtitle";
                
                // Color formatting
                var resourceName = success ? "SuccessBrush" : "ErrorBrush";
                if (TryFindResource(resourceName) is System.Windows.Media.Brush brush)
                {
                    TxtExternalSubLoaded.Foreground = brush;
                }
                
                RefreshTrackDropdowns();
            }
        }

        private void BtnAudioDelayDec_Click(object sender, RoutedEventArgs e)
        {
            _playerService.AudioDelay -= 50;
            UpdateDelayTexts();
        }

        private void BtnAudioDelayInc_Click(object sender, RoutedEventArgs e)
        {
            _playerService.AudioDelay += 50;
            UpdateDelayTexts();
        }

        private void BtnSubDelayDec_Click(object sender, RoutedEventArgs e)
        {
            _playerService.SubtitleDelay -= 50;
            UpdateDelayTexts();
        }

        private void BtnSubDelayInc_Click(object sender, RoutedEventArgs e)
        {
            _playerService.SubtitleDelay += 50;
            UpdateDelayTexts();
        }

        private void UpdateDelayTexts()
        {
            if (TxtAudioDelay != null)
                TxtAudioDelay.Text = $"{_playerService.AudioDelay} ms";
            if (TxtSubDelay != null)
                TxtSubDelay.Text = $"{_playerService.SubtitleDelay} ms";
        }
    }
}