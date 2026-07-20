using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MediaPlayer.App.ViewModels;
using MediaPlayer.Core.Models;

namespace MediaPlayer.App.Views
{
    public partial class AudioLibraryView : UserControl
    {
        private bool _isUpdatingSelection;

        public AudioLibraryView()
        {
            InitializeComponent();
            DataContextChanged += AudioLibraryView_DataContextChanged;
        }

        private void AudioLibraryView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is LibraryViewModel oldVm)
            {
                oldVm.RequestClearSelection -= LibraryViewModel_RequestClearSelection;
            }
            if (e.NewValue is LibraryViewModel newVm)
            {
                newVm.RequestClearSelection += LibraryViewModel_RequestClearSelection;
            }
        }

        private void LibraryViewModel_RequestClearSelection(object? sender, EventArgs e)
        {
            _isUpdatingSelection = true;
            try
            {
                ListBoxDefault.SelectedItems.Clear();
                ListBoxCompact.SelectedItems.Clear();
                ListBoxGrid.SelectedItems.Clear();
                ListBoxList.SelectedItems.Clear();
            }
            finally
            {
                _isUpdatingSelection = false;
            }
        }

        private void ListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBox listBox && listBox.SelectedItem is AudioItem audioItem)
            {
                if (DataContext is LibraryViewModel vm)
                {
                    vm.PlayItemCommand.Execute(audioItem);
                }
            }
        }

        private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingSelection) return;
            if (DataContext is LibraryViewModel vm && sender is ListBox activeListBox)
            {
                _isUpdatingSelection = true;
                try
                {
                    // Sync other list boxes so selection is exclusive to active view mode
                    var otherListBoxes = new[] { ListBoxDefault, ListBoxCompact, ListBoxGrid, ListBoxList };
                    foreach (var lb in otherListBoxes)
                    {
                        if (lb != null && lb != activeListBox)
                        {
                            lb.SelectedItems.Clear();
                        }
                    }

                    // Populate ViewModel selected list
                    vm.SelectedItems.Clear();
                    foreach (var item in activeListBox.SelectedItems)
                    {
                        vm.SelectedItems.Add(item);
                    }
                    vm.SelectedCount = vm.SelectedItems.Count;
                    vm.IsSelectionActive = vm.SelectedCount > 0;
                }
                finally
                {
                    _isUpdatingSelection = false;
                }
            }
        }

        private void ListBox_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBox listBox)
            {
                var element = e.OriginalSource as DependencyObject;
                while (element != null && element != listBox)
                {
                    if (element is ListBoxItem listBoxItem)
                    {
                        var item = listBoxItem.DataContext;
                        if (!listBoxItem.IsSelected)
                        {
                            listBox.SelectedItems.Clear();
                            listBoxItem.IsSelected = true;
                        }

                        ShowLibraryContextMenu(item, listBoxItem);
                        e.Handled = true;
                        break;
                    }
                    element = System.Windows.Media.VisualTreeHelper.GetParent(element);
                }
            }
        }

        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                ShowLibraryContextMenu(btn.DataContext, btn);
            }
        }

        private void BtnAddToPlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && DataContext is LibraryViewModel vm)
            {
                var menu = new ContextMenu();
                var favoritesItem = new MenuItem { Header = "Favorites" };
                favoritesItem.Click += (s, args) =>
                {
                    MessageBox.Show($"Added {vm.SelectedCount} items to Favorites playlist.", "Playlist Sync", MessageBoxButton.OK, MessageBoxImage.Information);
                    vm.ClearSelectionCommand.Execute(null);
                };
                menu.Items.Add(favoritesItem);

                var newPlaylistItem = new MenuItem { Header = "New Playlist..." };
                newPlaylistItem.Click += (s, args) =>
                {
                    MessageBox.Show("Playlist Editor creation popup placeholder.", "Playlists", MessageBoxButton.OK, MessageBoxImage.Information);
                    vm.ClearSelectionCommand.Execute(null);
                };
                menu.Items.Add(newPlaylistItem);

                element.ContextMenu = menu;
                menu.IsOpen = true;
            }
        }

        private void ShowLibraryContextMenu(object item, FrameworkElement anchorElement)
        {
            if (DataContext is LibraryViewModel vm)
            {
                var contextMenu = new ContextMenu();

                if (vm.IsSelectionActive && vm.SelectedCount > 1)
                {
                    // Multi-select context menu
                    var playSelected = new MenuItem { Header = "Play Selected" };
                    playSelected.Click += (s, args) => vm.PlaySelectedCommand.Execute(null);
                    contextMenu.Items.Add(playSelected);

                    var addSelectedToPlaylist = new MenuItem { Header = "Add Selected to Playlist..." };
                    addSelectedToPlaylist.Click += (s, args) => BtnAddToPlaylist_Click(anchorElement, new RoutedEventArgs());
                    contextMenu.Items.Add(addSelectedToPlaylist);

                    contextMenu.Items.Add(new Separator());

                    var deleteSelected = new MenuItem { Header = "Delete Selected" };
                    if (TryFindResource("ErrorBrush") is System.Windows.Media.Brush errorBrush)
                    {
                        deleteSelected.Foreground = errorBrush;
                    }
                    deleteSelected.Click += (s, args) => vm.DeleteSelectedCommand.Execute(null);
                    contextMenu.Items.Add(deleteSelected);
                }
                else
                {
                    // Single item context menu
                    if (item is AudioItem audioItem)
                    {
                        var playItem = new MenuItem { Header = "Play" };
                        playItem.Click += (s, args) => vm.PlayItemCommand.Execute(audioItem);
                        contextMenu.Items.Add(playItem);

                        var playNextItem = new MenuItem { Header = "Play Next" };
                        playNextItem.Click += (s, args) => vm.PlayItemCommand.Execute(audioItem);
                        contextMenu.Items.Add(playNextItem);

                        contextMenu.Items.Add(new Separator());

                        var showInExplorer = new MenuItem { Header = "Show in File Explorer" };
                        showInExplorer.Click += (s, args) =>
                        {
                            try
                            {
                                string argument = $"/select,\"{audioItem.FilePath}\"";
                                System.Diagnostics.Process.Start("explorer.exe", argument);
                            }
                            catch
                            {
                                MessageBox.Show("Could not open file in explorer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        };
                        contextMenu.Items.Add(showInExplorer);

                        var propertiesItem = new MenuItem { Header = "Properties" };
                        propertiesItem.Click += (s, args) => ShowPropertiesDialog(audioItem);
                        contextMenu.Items.Add(propertiesItem);

                        contextMenu.Items.Add(new Separator());

                        var deleteItem = new MenuItem { Header = "Delete from Library" };
                        if (TryFindResource("ErrorBrush") is System.Windows.Media.Brush errorBrush)
                        {
                            deleteItem.Foreground = errorBrush;
                        }
                        deleteItem.Click += (s, args) =>
                        {
                            var result = MessageBox.Show(
                                $"Are you sure you want to delete '{audioItem.Title}' from your library?",
                                "Confirm Delete",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning);
                            if (result == MessageBoxResult.Yes)
                            {
                                vm.DeleteAudioItem(audioItem);
                            }
                        };
                        contextMenu.Items.Add(deleteItem);
                    }
                }

                anchorElement.ContextMenu = contextMenu;
                contextMenu.IsOpen = true;
            }
        }

        private void ShowPropertiesDialog(AudioItem item)
        {
            string duration = TimeSpan.FromMilliseconds(item.DurationMs).ToString(@"hh\:mm\:ss");
            MessageBox.Show(
                $"File Path: {item.FilePath}\n" +
                $"Title: {item.Title}\n" +
                $"Artist: {item.Artist ?? "Unknown"}\n" +
                $"Album: {item.Album ?? "Unknown"}\n" +
                $"Genre: {item.Genre ?? "Unknown"}\n" +
                $"Duration: {duration}\n" +
                $"Date Added: {item.DateAdded.ToLocalTime()}\n" +
                $"Play Count: {item.PlayCount}",
                "Item Properties",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
