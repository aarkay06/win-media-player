using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Library;
using MediaPlayer.Core.Models;

namespace MediaPlayer.App.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly ILibraryScanService _libraryScanService;
        private readonly IWatchedFolderRepository _watchedFolderRepository;

        public ObservableCollection<WatchedFolder> AudioFolders { get; } = new();
        public ObservableCollection<WatchedFolder> VideoFolders { get; } = new();

        public IRelayCommand AddAudioFolderCommand { get; }
        public IRelayCommand AddVideoFolderCommand { get; }
        public IRelayCommand<WatchedFolder> RemoveFolderCommand { get; }
        public IRelayCommand StartScanCommand { get; }

        public SettingsViewModel(
            ILibraryScanService libraryScanService,
            IWatchedFolderRepository watchedFolderRepository)
        {
            _libraryScanService = libraryScanService ?? throw new ArgumentNullException(nameof(libraryScanService));
            _watchedFolderRepository = watchedFolderRepository ?? throw new ArgumentNullException(nameof(watchedFolderRepository));

            AddAudioFolderCommand = new RelayCommand(() => AddFolder("Audio"));
            AddVideoFolderCommand = new RelayCommand(() => AddFolder("Video"));
            RemoveFolderCommand = new RelayCommand<WatchedFolder>(RemoveFolder);
            StartScanCommand = new AsyncRelayCommand(StartScanAsync);

            LoadFolders();
        }

        public void LoadFolders()
        {
            var folders = _watchedFolderRepository.GetAll().ToList();
            AudioFolders.Clear();
            VideoFolders.Clear();
            foreach (var folder in folders)
            {
                if (folder.MediaType == "Audio")
                    AudioFolders.Add(folder);
                else
                    VideoFolders.Add(folder);
            }
        }

        private void AddFolder(string mediaType)
        {
            // OpenFolderDialog is available in .NET 8 WPF
            var dialog = new OpenFolderDialog
            {
                Title = $"Select Folder to Watch for {mediaType}"
            };

            if (dialog.ShowDialog() == true)
            {
                string path = dialog.FolderName;
                if (!string.IsNullOrWhiteSpace(path))
                {
                    _libraryScanService.AddWatchedFolder(path, mediaType);
                    LoadFolders();
                    
                    // Trigger scan
                    _ = StartScanAsync();

                    // Refresh Library VM if available
                    if (Application.Current.MainWindow?.DataContext is ShellViewModel shellVm)
                    {
                        shellVm.Library.LoadLibrary();
                    }
                }
            }
        }

        private void RemoveFolder(WatchedFolder? folder)
        {
            if (folder == null) return;

            var result = MessageBox.Show(
                $"Are you sure you want to stop watching the folder: {folder.Path}?",
                "Confirm Remove Folder",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _libraryScanService.RemoveWatchedFolder(folder.Id);
                LoadFolders();

                // Refresh Library VM
                if (Application.Current.MainWindow?.DataContext is ShellViewModel shellVm)
                {
                    shellVm.Library.LoadLibrary();
                }
            }
        }

        private async System.Threading.Tasks.Task StartScanAsync()
        {
            try
            {
                await _libraryScanService.StartScanAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Scan failed: {ex.Message}", "Scan Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

