using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using Microsoft.Extensions.DependencyInjection;
using MediaPlayer.App.ViewModels;
using MediaPlayer.Core.Playback;

namespace MediaPlayer.App.Views
{
    public partial class PlayerBarView : UserControl
    {
        private bool _isUserSeeking = false;
        private bool _showRemaining = false;

        public PlayerBarView()
        {
            InitializeComponent();
            
            // Resolve ViewModel from DI if not set
            if (!System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            {
                DataContextChanged += OnDataContextChanged;
                DataContext = App.ServiceProvider?.GetService<PlayerViewModel>();
            }
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is PlayerViewModel oldVm)
            {
                oldVm.PropertyChanged -= Vm_PropertyChanged;
            }
            if (e.NewValue is PlayerViewModel newVm)
            {
                newVm.PropertyChanged += Vm_PropertyChanged;
                UpdateTotalTimecode();
            }
        }

        private void Vm_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PlayerViewModel.CurrentPosition) || e.PropertyName == nameof(PlayerViewModel.Duration))
            {
                // Only update TxtTotal programmatically if showing remaining time,
                // otherwise let the OneWay binding handle standard duration.
                UpdateTotalTimecode();
            }
        }

        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double width = e.NewSize.Width;

            // Responsive behavior: hide/show elements based on width
            if (width < 960)
            {
                BtnShuffle.Visibility = Visibility.Collapsed;
                BtnRepeat.Visibility = Visibility.Collapsed;
            }
            else
            {
                BtnShuffle.Visibility = Visibility.Visible;
                BtnRepeat.Visibility = Visibility.Visible;
            }

            if (width < 800)
            {
                TxtSubtitle.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (DataContext is PlayerViewModel vm && vm.NowPlayingItem != null)
                {
                    TxtSubtitle.Visibility = Visibility.Visible;
                }
            }
        }

        // Seek Bar Dragging Handlers
        private void SldPosition_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isUserSeeking = true;
            if (DataContext is PlayerViewModel vm)
            {
                vm.IsUserSeeking = true;
            }
        }

        private void SldPosition_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isUserSeeking)
            {
                _isUserSeeking = false;
                if (DataContext is PlayerViewModel vm)
                {
                    vm.IsUserSeeking = false;
                    
                    // Final seek to current slider position
                    var service = App.ServiceProvider?.GetService<IPlayerService>();
                    service?.Seek(TimeSpan.FromMilliseconds(SldPosition.Value));
                }
            }
        }

        private void SldPosition_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // If dragging, update seek live in PlayerService
            if (_isUserSeeking && DataContext is PlayerViewModel vm)
            {
                var service = App.ServiceProvider?.GetService<IPlayerService>();
                service?.Seek(TimeSpan.FromMilliseconds(e.NewValue));
            }
        }

        // Total vs Remaining Timecode toggle
        private void TxtTotal_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _showRemaining = !_showRemaining;
            UpdateTotalTimecode();
        }

        private void UpdateTotalTimecode()
        {
            if (DataContext is PlayerViewModel vm)
            {
                if (_showRemaining)
                {
                    var remaining = vm.Duration - vm.CurrentPosition;
                    if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
                    TxtTotal.Text = "-" + remaining.ToString(@"mm\:ss");
                }
                else
                {
                    TxtTotal.Text = vm.Duration.ToString(@"mm\:ss");
                }
            }
        }

        // Settings flyout opening
        private void BtnSettingsFlyout_Click(object sender, RoutedEventArgs e)
        {
            SettingsPopup.IsOpen = !SettingsPopup.IsOpen;
        }
    }
}
