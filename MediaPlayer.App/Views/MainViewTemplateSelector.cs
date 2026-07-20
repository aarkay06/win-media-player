using System.Windows;
using System.Windows.Controls;
using MediaPlayer.App.ViewModels;

namespace MediaPlayer.App.Views
{
    public class MainViewTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? AudioTemplate { get; set; }
        public DataTemplate? VideoTemplate { get; set; }
        public DataTemplate? SettingsTemplate { get; set; }
        public DataTemplate? StatisticsTemplate { get; set; }
        public DataTemplate? FallbackTemplate { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        {
            if (item is LibraryViewModel libVm)
            {
                return libVm.MediaType == "Audio" ? AudioTemplate : VideoTemplate;
            }
            if (item is SettingsViewModel)
            {
                return SettingsTemplate;
            }
            if (item is StatisticsViewModel)
            {
                return StatisticsTemplate;
            }
            if (item is ShellViewModel)
            {
                return FallbackTemplate;
            }

            return base.SelectTemplate(item, container);
        }
    }
}
