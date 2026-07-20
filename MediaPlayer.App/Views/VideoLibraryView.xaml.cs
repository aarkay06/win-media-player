using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MediaPlayer.App.ViewModels;
using MediaPlayer.Core.Models;

namespace MediaPlayer.App.Views
{
    public partial class VideoLibraryView : UserControl
    {
        public VideoLibraryView()
        {
            InitializeComponent();
        }

        private void ListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBox listBox && listBox.SelectedItem is VideoItem videoItem)
            {
                if (DataContext is LibraryViewModel vm)
                {
                    vm.PlayItemCommand.Execute(videoItem);
                }
            }
        }

        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is VideoItem videoItem)
            {
                var contextMenu = new ContextMenu();
                
                var playItem = new MenuItem { Header = "Play" };
                playItem.Click += (s, args) => 
                {
                    if (DataContext is LibraryViewModel vm)
                        vm.PlayItemCommand.Execute(videoItem);
                };
                contextMenu.Items.Add(playItem);

                var playNextItem = new MenuItem { Header = "Play Next" };
                playNextItem.Click += (s, args) => 
                {
                    if (DataContext is LibraryViewModel vm)
                        vm.PlayItemCommand.Execute(videoItem);
                };
                contextMenu.Items.Add(playNextItem);

                contextMenu.Items.Add(new Separator());

                var showInExplorer = new MenuItem { Header = "Show in File Explorer" };
                showInExplorer.Click += (s, args) =>
                {
                    try
                    {
                        string argument = $"/select,\"{videoItem.FilePath}\"";
                        System.Diagnostics.Process.Start("explorer.exe", argument);
                    }
                    catch
                    {
                        MessageBox.Show("Could not open file in explorer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                contextMenu.Items.Add(showInExplorer);

                var propertiesItem = new MenuItem { Header = "Properties" };
                propertiesItem.Click += (s, args) =>
                {
                    ShowPropertiesDialog(videoItem);
                };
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
                        $"Are you sure you want to delete '{videoItem.Title}' from your library?",
                        "Confirm Delete",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (result == MessageBoxResult.Yes)
                    {
                        if (DataContext is LibraryViewModel vm)
                            vm.DeleteVideoItem(videoItem);
                    }
                };
                contextMenu.Items.Add(deleteItem);

                btn.ContextMenu = contextMenu;
                contextMenu.IsOpen = true;
            }
        }

        private void ShowPropertiesDialog(VideoItem item)
        {
            string duration = TimeSpan.FromMilliseconds(item.DurationMs).ToString(@"hh\:mm\:ss");
            MessageBox.Show(
                $"File Path: {item.FilePath}\n" +
                $"Title: {item.Title}\n" +
                $"Resolution: {item.Resolution ?? "Unknown"}\n" +
                $"Codec: {item.Codec ?? "Unknown"}\n" +
                $"Duration: {duration}\n" +
                $"Date Added: {item.DateAdded.ToLocalTime()}\n" +
                $"Play Count: {item.PlayCount}",
                "Item Properties",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
