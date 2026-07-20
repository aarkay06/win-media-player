using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MediaPlayer.App.ViewModels;
using MediaPlayer.Core.Playback;

namespace MediaPlayer.App.Views
{
    public partial class StyleGalleryWindow : Window
    {
        public StyleGalleryWindow()
        {
            InitializeComponent();
            PopulateIcons();
        }

        private void PopulateIcons()
        {
            var resourceKeys = Application.Current.Resources.MergedDictionaries
                .SelectMany(d => d.Keys.Cast<object>())
                .Select(k => k.ToString())
                .Where(k => k != null && k.StartsWith("Icon"))
                .Select(k => k!)
                .Distinct()
                .OrderBy(k => k)
                .ToList();

            foreach (var key in resourceKeys)
            {
                if (Application.Current.Resources[key] is Geometry geom)
                {
                    // Create a visual card for the icon
                    var border = new Border
                    {
                        Width = 110,
                        Height = 70,
                        Margin = new Thickness(6),
                        CornerRadius = new CornerRadius(6),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(8)
                    };
                    border.SetResourceReference(Border.BackgroundProperty, "SurfaceRaisedBrush");
                    border.SetResourceReference(Border.BorderBrushProperty, "BorderSubtleBrush");

                    var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    
                    var path = new Path
                    {
                        Data = geom,
                        StrokeThickness = 1.5,
                        Width = 20,
                        Height = 20,
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    // Setup stroke colors and fills dynamically
                    if (key.Contains("Filled"))
                    {
                        path.SetResourceReference(Shape.FillProperty, "LikeBrush");
                        path.SetResourceReference(Shape.StrokeProperty, "LikeBrush");
                    }
                    else
                    {
                        path.SetResourceReference(Shape.StrokeProperty, "TextPrimaryBrush");
                    }

                    var text = new TextBlock
                    {
                        Text = key.Replace("Icon", ""),
                        FontSize = 10,
                        Margin = new Thickness(0, 6, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    text.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");

                    stack.Children.Add(path);
                    stack.Children.Add(text);
                    border.Child = stack;
                    IconsContainer.Children.Add(border);
                }
            }
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            var mergedDicts = Application.Current.Resources.MergedDictionaries;
            var themeDict = mergedDicts.FirstOrDefault(d => d.Source != null && 
                (d.Source.OriginalString.Contains("Dark.xaml") || d.Source.OriginalString.Contains("Light.xaml")));

            if (themeDict != null)
            {
                bool isDark = themeDict.Source.OriginalString.Contains("Dark.xaml");
                string newSource = isDark ? "Themes/Light.xaml" : "Themes/Dark.xaml";
                
                // Swap the source
                themeDict.Source = new Uri(newSource, UriKind.Relative);
                
                // Update toggle button content
                ThemeToggleButton.Content = isDark ? "Switch to Dark Theme" : "Switch to Light Theme";
            }
        }

        private void SimulateEmptyState_Click(object sender, RoutedEventArgs e)
        {
            if (QaPlayerBar.DataContext is PlayerViewModel vm)
            {
                vm.SetMockState(string.Empty, string.Empty, string.Empty, PlaybackState.Stopped, false, false);
            }
        }

        private void SimulatePlayingState_Click(object sender, RoutedEventArgs e)
        {
            if (QaPlayerBar.DataContext is PlayerViewModel vm)
            {
                vm.SetMockState("Arcane - Enemy (from the series League of Legends)", "Imagine Dragons feat. JID", "", PlaybackState.Playing, false, false);
                vm.Duration = TimeSpan.FromSeconds(209);
                vm.CurrentPosition = TimeSpan.FromSeconds(45);
            }
        }

        private void SimulateBufferingState_Click(object sender, RoutedEventArgs e)
        {
            if (QaPlayerBar.DataContext is PlayerViewModel vm)
            {
                vm.SetMockState("Piped Network Audio Stream", "http://example.com/stream.mp3", "", PlaybackState.Playing, true, false);
                vm.Duration = TimeSpan.Zero;
                vm.CurrentPosition = TimeSpan.Zero;
            }
        }

        private void SimulateErrorState_Click(object sender, RoutedEventArgs e)
        {
            if (QaPlayerBar.DataContext is PlayerViewModel vm)
            {
                vm.SetMockState("Corrupt Video File.mkv", "DirectShow Decoder Error", "", PlaybackState.Playing, false, true);
            }
        }
    }
}
