using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using MediaPlayer.App.ViewModels;

namespace MediaPlayer.App.Views
{
    public partial class ShellWindow : Window
    {
        public ShellWindow() : this(App.ServiceProvider?.GetService(typeof(ShellViewModel)) as ShellViewModel ?? throw new InvalidOperationException("DI not initialized"))
        {
        }

        public ShellWindow(ShellViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
        }
    }

    /// <summary>
    /// Simulates responsive window margins according to window width:
    /// - Width >= 1280px: 32px padding (Spacing.xl)
    /// - Width 960px - 1279px: 24px padding (Spacing.lg)
    /// - Width < 960px: 16px padding (Spacing.md)
    /// </summary>
    public class WidthToPaddingConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double width)
            {
                if (width >= 1280)
                    return new Thickness(32, 32, 32, 0); // Spacing.xl
                if (width >= 960)
                    return new Thickness(24, 24, 24, 0);  // Spacing.lg
                
                return new Thickness(16, 16, 16, 0);    // Spacing.md
            }
            return new Thickness(24, 24, 24, 0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Converts millisecond durations to hh:mm:ss or mm:ss formatting
    /// </summary>
    public class MillisecondsToTimecodeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is long ms)
            {
                var time = TimeSpan.FromMilliseconds(ms);
                if (time.Hours > 0)
                    return time.ToString(@"h\:mm\:ss");
                return time.ToString(@"m\:ss");
            }
            if (value is int msInt)
            {
                var time = TimeSpan.FromMilliseconds(msInt);
                if (time.Hours > 0)
                    return time.ToString(@"h\:mm\:ss");
                return time.ToString(@"m\:ss");
            }
            return "0:00";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
