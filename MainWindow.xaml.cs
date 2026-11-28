using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Nexus.Core.Services;
using Nexus.Services;
using Nexus.ViewModels;

namespace Nexus;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly SettingsService _settings;
    private readonly LiveMetricsService _live;
    private readonly TrayIconService _tray;

    private bool _exiting;
    private bool _pausedForTray;
    private bool _backdropActive;

    public MainWindow(MainViewModel viewModel, SettingsService settings, LiveMetricsService live, TrayIconService tray)
    {
        _viewModel = viewModel;
        _settings = settings;
        _live = live;
        _tray = tray;

        InitializeComponent();
        DataContext = viewModel;

        SourceInitialized += OnSourceInitialized;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        Closed += OnClosed;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _settings.AppearanceChanged += OnAppearanceChanged;

        ApplyTextScale();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        ApplyComposition();
        _tray.Initialize(this);
        _tray.OpenRequested += RestoreFromTray;
        _tray.ExitRequested += ExitFromTray;
    }

    private void ApplyComposition()
    {
        WindowEffects.Apply(this, _settings.Current.BackgroundBlur);
        _backdropActive = WindowEffects.BackdropApplied;

        if (_backdropActive)
        {
            Background = Brushes.Transparent;
            if (PresentationSource.FromVisual(this) is HwndSource source && source.CompositionTarget is not null)
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
            BackdropLayer.Opacity = 0.8;
        }
        else
        {
            Background = TryFindResource("AppBackgroundBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(0x08, 0x0A, 0x10));
            BackdropLayer.Opacity = 1;
        }
    }

    private void OnAppearanceChanged()
    {
        ApplyComposition();
        ApplyTextScale();
    }

    private void ApplyTextScale()
    {
        var scale = Math.Clamp(_settings.Current.TextScale, 0.9, 1.25);
        PageHost.LayoutTransform = Math.Abs(scale - 1) < 0.001
            ? Transform.Identity
            : new ScaleTransform(scale, scale);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
            AnimatePage();
    }

    private void AnimatePage()
    {
        PageHost.BeginAnimation(OpacityProperty, null);
        if (Motion.Reduced)
        {
            PageHost.Opacity = 1;
            PageHost.RenderTransform = Transform.Identity;
            return;
        }

        PageHost.RenderTransformOrigin = new Point(0, 0.1);
        PageHost.RenderTransform = new TranslateTransform(0, 10);
        PageHost.Opacity = 0;

        var fade = new DoubleAnimation(0, 1, Motion.Span(260, 0.7)) { EasingFunction = Motion.Ease };
        PageHost.BeginAnimation(OpacityProperty, fade);

        var translate = new DoubleAnimation(10, 0, Motion.Span(300, 0.6)) { EasingFunction = Motion.Soft };
        ((TranslateTransform)PageHost.RenderTransform).BeginAnimation(TranslateTransform.YProperty, translate);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            MaximizeGlyph.Data = TryFindResource("IconRestore") as Geometry;
        else
            MaximizeGlyph.Data = TryFindResource("IconMaximize") as Geometry;

        if (WindowState == WindowState.Minimized && _settings.Current.MinimizeToTray)
            HideToTray();
    }

    private void HideToTray()
    {
        if (!_settings.Current.BackgroundMonitoring && !_live.IsPaused)
        {
            _pausedForTray = true;
            _live.Pause();
        }

        Hide();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();

        if (_pausedForTray)
        {
            _pausedForTray = false;
            _live.Resume();
        }
    }

    private void ExitFromTray()
    {
        _exiting = true;
        _tray.Dispose();
        Close();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_exiting && _settings.Current.MinimizeToTray)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        _exiting = true;
        _tray.Dispose();
        _settings.AppearanceChanged -= OnAppearanceChanged;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _tray.Dispose();
        _settings.AppearanceChanged -= OnAppearanceChanged;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }
}
