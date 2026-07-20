using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace MediaPlayer.App.ViewModels
{
    public partial class ShellViewModel : ObservableObject
    {
        private readonly LibraryViewModel _libraryViewModel;
        private readonly SettingsViewModel _settingsViewModel;
        private readonly PlayerViewModel _playerViewModel;
        private readonly StatisticsViewModel _statisticsViewModel;

        [ObservableProperty]
        private object? _currentViewModel;

        [ObservableProperty]
        private bool _isSidebarCollapsed;

        [ObservableProperty]
        private string _activeViewName = "Audio"; // Audio, Video, Playlists, Statistics, Settings

        public PlayerViewModel Player => _playerViewModel;
        public LibraryViewModel Library => _libraryViewModel;
        public SettingsViewModel Settings => _settingsViewModel;
        public StatisticsViewModel Statistics => _statisticsViewModel;

        public IRelayCommand<string> NavigateCommand { get; }
        public IRelayCommand ToggleSidebarCommand { get; }

        public ShellViewModel(
            LibraryViewModel libraryViewModel,
            SettingsViewModel settingsViewModel,
            PlayerViewModel playerViewModel,
            StatisticsViewModel statisticsViewModel)
        {
            _libraryViewModel = libraryViewModel ?? throw new ArgumentNullException(nameof(libraryViewModel));
            _settingsViewModel = settingsViewModel ?? throw new ArgumentNullException(nameof(settingsViewModel));
            _playerViewModel = playerViewModel ?? throw new ArgumentNullException(nameof(playerViewModel));
            _statisticsViewModel = statisticsViewModel ?? throw new ArgumentNullException(nameof(statisticsViewModel));

            NavigateCommand = new RelayCommand<string>(ExecuteNavigate);
            ToggleSidebarCommand = new RelayCommand(ExecuteToggleSidebar);

            // Default view is Audio Library
            ExecuteNavigate("Audio");
        }

        private void ExecuteNavigate(string? destination)
        {
            if (string.IsNullOrEmpty(destination)) return;

            ActiveViewName = destination;
            switch (destination)
            {
                case "Audio":
                    _libraryViewModel.SetMediaType("Audio");
                    CurrentViewModel = _libraryViewModel;
                    break;
                case "Video":
                    _libraryViewModel.SetMediaType("Video");
                    CurrentViewModel = _libraryViewModel;
                    break;
                case "Settings":
                    _settingsViewModel.LoadFolders();
                    CurrentViewModel = _settingsViewModel;
                    break;
                case "Statistics":
                    _statisticsViewModel.RefreshStatistics();
                    CurrentViewModel = _statisticsViewModel; 
                    break;
                case "Playlists":
                    // Playlists view/viewmodel will be bound here
                    CurrentViewModel = this; // Temporary fallback
                    break;
            }
        }

        private void ExecuteToggleSidebar()
        {
            IsSidebarCollapsed = !IsSidebarCollapsed;
        }
    }
}

