using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Core.Interfaces;
using Nexus.Core.Services;
using Nexus.Services;
using Nexus.Services.Monitoring;
using Nexus.ViewModels;
using Nexus.ViewModels.Pages;

namespace Nexus;

public partial class App : Application
{
    private ServiceProvider? _services;

    public static IServiceProvider? Container => (Current as App)?._services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();

        services.AddSingleton<DatabaseService>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<ActivityService>();
        services.AddSingleton<ToastService>();
        services.AddSingleton<DialogService>();
        services.AddSingleton<HistoryStore>();
        services.AddSingleton<TrayIconService>();

        services.AddSingleton<HardwareSensorHub>();
        services.AddSingleton<ICpuMonitor, CpuMonitor>();
        services.AddSingleton<IGpuMonitor, GpuMonitor>();
        services.AddSingleton<IMemoryMonitor, MemoryMonitor>();
        services.AddSingleton<IStorageMonitor, StorageMonitor>();
        services.AddSingleton<INetworkMonitor, NetworkMonitor>();
        services.AddSingleton<IProcessMonitor, ProcessMonitor>();
        services.AddSingleton<IHardwareInfoService, HardwareInfoService>();
        services.AddSingleton<ISystemHealthService, SystemHealthService>();

        services.AddSingleton<StartupService>();
        services.AddSingleton<AnalysisService>();
        services.AddSingleton<OptimizeService>();
        services.AddSingleton<ProcessActions>();
        services.AddSingleton<NavigationService>();

        services.AddSingleton<MonitoringCoordinator>();
        services.AddSingleton<LiveMetricsService>();

        services.AddSingleton<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<MyPcViewModel>();
        services.AddTransient<VpnViewModel>();
        services.AddTransient<AnalyzeViewModel>();
        services.AddTransient<OptimizeViewModel>();
        services.AddTransient<HealthCenterViewModel>();
        services.AddTransient<PerformanceViewModel>();
        services.AddTransient<ProcessesViewModel>();
        services.AddTransient<StartupViewModel>();
        services.AddTransient<SystemInfoViewModel>();
        services.AddTransient<SettingsViewModel>();

        services.AddSingleton<MainWindow>();

        _services = services.BuildServiceProvider();

        var settings = _services.GetRequiredService<SettingsService>();
        ThemeService.Apply(settings.Current);
        settings.AppearanceChanged += () => ThemeService.Apply(settings.Current);

        var live = _services.GetRequiredService<LiveMetricsService>();
        live.Initialize();
        if (!settings.Current.MonitorOnLaunch)
            live.Pause();

        var window = _services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        _services = null;
        base.OnExit(e);
    }
}
