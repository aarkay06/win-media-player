using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Library;
using MediaPlayer.Core.Models;
using MediaPlayer.Core.Playback;

namespace MediaPlayer.App.ViewModels
{
    public partial class LibraryViewModel : ObservableObject
    {
        private readonly IAudioRepository _audioRepository;
        private readonly IVideoRepository _videoRepository;
        private readonly IWatchedFolderRepository _watchedFolderRepository;
        private readonly ISettingsRepository _settingsRepository;
        private readonly ILibraryScanService _libraryScanService;
        private readonly IPlayerService _playerService;
        private readonly PlayerViewModel _playerViewModel;

        private CancellationTokenSource? _searchCts;
        private string _searchText = string.Empty;

        [ObservableProperty]
        private string _mediaType = "Audio"; // Audio or Video

        [ObservableProperty]
        private string _audioViewMode = "Default"; // Default, Compact, List, Grid

        [ObservableProperty]
        private string _videoViewMode = "Default";

        [ObservableProperty]
        private bool _isScanInProgress;

        [ObservableProperty]
        private int _scanProcessedCount;

        [ObservableProperty]
        private int _scanTotalCount;

        [ObservableProperty]
        private bool _hasWatchedFolders;

        [ObservableProperty]
        private bool _isEmptyLibrary;

        [ObservableProperty]
        private object? _heroItem;

        [ObservableProperty]
        private bool _hasHero;

        [ObservableProperty]
        private int _selectedCount;

        [ObservableProperty]
        private bool _isSelectionActive;

        public List<object> SelectedItems { get; } = new();

        public ObservableCollection<AudioItem> FilteredAudioItems { get; } = new();
        public ObservableCollection<VideoItem> FilteredVideoItems { get; } = new();

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    DebounceSearch();
                }
            }
        }

        public string CurrentViewMode
        {
            get => MediaType == "Audio" ? AudioViewMode : VideoViewMode;
            set
            {
                if (MediaType == "Audio")
                {
                    AudioViewMode = value;
                    _settingsRepository.Set("ViewMode_Audio", value);
                }
                else
                {
                    VideoViewMode = value;
                    _settingsRepository.Set("ViewMode_Video", value);
                }
                OnPropertyChanged(nameof(CurrentViewMode));
            }
        }

        public IRelayCommand CycleViewModeCommand { get; }
        public IRelayCommand<object> PlayItemCommand { get; }
        public IRelayCommand AddWatchedFolderCommand { get; }
        public IRelayCommand PlaySelectedCommand { get; }
        public IRelayCommand DeleteSelectedCommand { get; }
        public IRelayCommand ClearSelectionCommand { get; }

        public LibraryViewModel(
            IAudioRepository audioRepository,
            IVideoRepository videoRepository,
            IWatchedFolderRepository watchedFolderRepository,
            ISettingsRepository settingsRepository,
            ILibraryScanService libraryScanService,
            IPlayerService playerService,
            PlayerViewModel playerViewModel)
        {
            _audioRepository = audioRepository ?? throw new ArgumentNullException(nameof(audioRepository));
            _videoRepository = videoRepository ?? throw new ArgumentNullException(nameof(videoRepository));
            _watchedFolderRepository = watchedFolderRepository ?? throw new ArgumentNullException(nameof(watchedFolderRepository));
            _settingsRepository = settingsRepository ?? throw new ArgumentNullException(nameof(settingsRepository));
            _libraryScanService = libraryScanService ?? throw new ArgumentNullException(nameof(libraryScanService));
            _playerService = playerService ?? throw new ArgumentNullException(nameof(playerService));
            _playerViewModel = playerViewModel ?? throw new ArgumentNullException(nameof(playerViewModel));

            CycleViewModeCommand = new RelayCommand(ExecuteCycleViewMode);
            PlayItemCommand = new RelayCommand<object>(ExecutePlayItem);
            AddWatchedFolderCommand = new RelayCommand(ExecuteAddWatchedFolder);
            PlaySelectedCommand = new RelayCommand(ExecutePlaySelected);
            DeleteSelectedCommand = new RelayCommand(ExecuteDeleteSelected);
            ClearSelectionCommand = new RelayCommand(ExecuteClearSelection);

            // Load saved settings
            AudioViewMode = _settingsRepository.Get("ViewMode_Audio", "Default");
            VideoViewMode = _settingsRepository.Get("ViewMode_Video", "Default");

            // Subscribe to scanning progress events
            _libraryScanService.ScanProgressChanged += LibraryScanService_ScanProgressChanged;

            // Initial load
            LoadLibrary();
        }

        public void SetMediaType(string type)
        {
            MediaType = type;
            OnPropertyChanged(nameof(CurrentViewMode));
            LoadLibrary();
        }

        public void LoadLibrary()
        {
            var watched = _watchedFolderRepository.GetAll().ToList();
            HasWatchedFolders = watched.Any();

            RefreshFilteredCollections();
        }

        private void RefreshFilteredCollections()
        {
            if (MediaType == "Audio")
            {
                var allAudio = string.IsNullOrWhiteSpace(SearchText) 
                    ? _audioRepository.GetAll().ToList() 
                    : _audioRepository.Search(SearchText).ToList();

                FilteredAudioItems.Clear();
                foreach (var item in allAudio)
                {
                    FilteredAudioItems.Add(item);
                }

                IsEmptyLibrary = !HasWatchedFolders || !FilteredAudioItems.Any();
            }
            else
            {
                var allVideos = string.IsNullOrWhiteSpace(SearchText) 
                    ? _videoRepository.GetAll().ToList() 
                    : _videoRepository.Search(SearchText).ToList();

                FilteredVideoItems.Clear();
                foreach (var item in allVideos)
                {
                    FilteredVideoItems.Add(item);
                }

                IsEmptyLibrary = !HasWatchedFolders || !FilteredVideoItems.Any();
            }

            UpdateHeroItem();
        }

        private void UpdateHeroItem()
        {
            if (MediaType == "Audio")
            {
                HeroItem = FilteredAudioItems.FirstOrDefault();
            }
            else
            {
                HeroItem = FilteredVideoItems.FirstOrDefault();
            }
            HasHero = HeroItem != null;
        }

        private void DebounceSearch()
        {
            _searchCts?.Cancel();
            _searchCts = new CancellationTokenSource();
            var token = _searchCts.Token;

            Task.Delay(150, token).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                {
                    Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        RefreshFilteredCollections();
                    }));
                }
            }, TaskScheduler.Default);
        }

        private void LibraryScanService_ScanProgressChanged(object? sender, ScanProgressEventArgs e)
        {
            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                IsScanInProgress = !e.IsComplete;
                ScanProcessedCount = e.FilesProcessed;
                ScanTotalCount = e.TotalFiles;
                if (e.IsComplete)
                {
                    LoadLibrary();
                }
            }));
        }

        private void ExecuteCycleViewMode()
        {
            var modes = new[] { "Default", "Compact", "List", "Grid" };
            int index = Array.IndexOf(modes, CurrentViewMode);
            int nextIndex = (index + 1) % modes.Length;
            CurrentViewMode = modes[nextIndex];
        }

        private void ExecutePlayItem(object? parameter)
        {
            if (parameter is AudioItem audioItem)
            {
                _playerService.Play(audioItem.FilePath);
                _playerViewModel.NowPlayingItem = new NowPlayingItem
                {
                    Title = audioItem.Title,
                    Subtitle = audioItem.Artist ?? "Unknown Artist",
                    ThumbnailPath = audioItem.AlbumArtPath ?? string.Empty
                };
            }
            else if (parameter is VideoItem videoItem)
            {
                _playerService.Play(videoItem.FilePath);
                _playerViewModel.NowPlayingItem = new NowPlayingItem
                {
                    Title = videoItem.Title,
                    Subtitle = videoItem.Resolution ?? "Unknown Video",
                    ThumbnailPath = videoItem.ThumbnailPath ?? string.Empty
                };
            }
        }

        private void ExecuteAddWatchedFolder()
        {
            // Triggers navigation to Settings where they can add folders
            if (Application.Current.MainWindow?.DataContext is ShellViewModel shellVm)
            {
                shellVm.NavigateCommand.Execute("Settings");
            }
        }

        public void DeleteAudioItem(AudioItem item)
        {
            _audioRepository.Delete(item.Id);
            LoadLibrary();
        }

        public void DeleteVideoItem(VideoItem item)
        {
            _videoRepository.Delete(item.Id);
            LoadLibrary();
        }

        public event EventHandler? RequestClearSelection;

        private void ExecuteClearSelection()
        {
            SelectedItems.Clear();
            SelectedCount = 0;
            IsSelectionActive = false;
            RequestClearSelection?.Invoke(this, EventArgs.Empty);
        }

        private void ExecutePlaySelected()
        {
            if (!SelectedItems.Any()) return;
            var first = SelectedItems.First();
            ExecutePlayItem(first);
        }

        private void ExecuteDeleteSelected()
        {
            if (!SelectedItems.Any()) return;

            var result = MessageBox.Show(
                $"Are you sure you want to delete the {SelectedCount} selected items from your library?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var itemsToDelete = SelectedItems.ToList();
                foreach (var item in itemsToDelete)
                {
                    if (item is AudioItem audioItem)
                    {
                        _audioRepository.Delete(audioItem.Id);
                    }
                    else if (item is VideoItem videoItem)
                    {
                        _videoRepository.Delete(videoItem.Id);
                    }
                }
                ExecuteClearSelection();
                LoadLibrary();
            }
        }
    }
}

