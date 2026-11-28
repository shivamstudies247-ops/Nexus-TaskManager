# NEXUS — Windows System Analyzer

A local-first Windows system monitor built with WPF on .NET 10. It reports measurements only:
missing sensor data is shown as *unknown*, never as "healthy".

## Requirements

- Windows 10 (19041+) / Windows 11, x64
- .NET 10 SDK

> On this machine the SDK is installed per-user and is **not** on `PATH`.
> Use `C:\Users\Shivam\.dotnet\dotnet.exe`, or add that folder to `PATH`.

## Build & run

```powershell
$dotnet = "$env:USERPROFILE\.dotnet\dotnet.exe"

& $dotnet build .\Nexus.csproj -c Debug
& $dotnet run   --project .\Nexus.csproj
```

The build output lands in `bin\Debug\net10.0-windows10.0.19041.0\win-x64\Nexus.exe`.

Packages: `LibreHardwareMonitorLib`, `Microsoft.Data.Sqlite`, `Microsoft.Extensions.DependencyInjection`, `System.Management`.

## Architecture

```
MainWindow ──► MainViewModel ──► Views/Pages/*.xaml (via DataTemplate in App.xaml)
                   ▲
             ViewModels/Pages/*        (observable page state + commands)
                   ▲ events
             LiveMetricsService        (single shared snapshot/health hub)
                   ▲ SnapshotReady
             MonitoringCoordinator     (one background sampling loop)
                   ├── CpuMonitor / GpuMonitor / MemoryMonitor / StorageMonitor
                   ├── NetworkMonitor / ProcessMonitor
                   ├── HardwareSensorHub   (one LibreHardwareMonitor Computer)
                   ├── HistoryStore        (in-memory ring, 900 samples)
                   └── DatabaseService     (SQLite, persists every 5 s)
```

- **DI** — `App.xaml.cs` builds the container. Services are singletons, page view models are
  transient, and `MainViewModel` caches each page instance by navigation key.
- **Data flow** — monitors produce an immutable `SystemSnapshot`; the dispatcher raises it on
  `LiveMetricsService`, and page view models react. View models never poll hardware.
- **Navigation** — `NavigationService.Requested` → `MainViewModel.Navigate(key)`.
  Pages implementing `IPageLifecycle` receive `OnActivated`/`OnDeactivated`.
- **MVVM helpers** — `Core/Mvvm/ObservableObject`, `RelayCommand`, `AsyncRelayCommand`.

### Pages

| Key | Purpose |
| --- | --- |
| `home` | Gauges, health ring, activity feed, quick actions |
| `pc` | Full hardware inventory |
| `vpn` | Reserved module (no simulated state) |
| `analyze` | Threshold-based findings with evidence and actions |
| `optimize` | Temp cleanup, power plans, background apps |
| `health` | Scored health categories with documented thresholds |
| `performance` | Live charts, per-core load, history windows |
| `processes` | Process table, details, end/restart/priority |
| `startup` | Startup entries via reversible `StartupApproved` values |
| `system` | System specification and export |
| `settings` | Appearance, monitoring and startup preferences |

## Extending

- **New page**: add a view model in `ViewModels/Pages`, a view in `Views/Pages`, register the view
  model in `App.xaml.cs`, add a `DataTemplate` in `App.xaml`, and add a `NavItem` + `ResolvePage`
  case in `MainViewModel`.
- **New setting**: add a property to `Models/Settings/AppSettings.cs` (persistence and load are
  reflection-based) and clamp it in `Normalize()`.
- **New metric**: extend `Models/Monitoring/Readings.cs`, sample it in a monitor, then surface it
  through `MonitoringCoordinator` and `LiveMetricsService`.
- **Theme**: colors and brushes live in `Themes/Colors.xaml`; `ThemeService` rewrites them at
  runtime, so always use `DynamicResource`.

## Local data

`%LOCALAPPDATA%\Nexus\nexus.db` — settings, metrics history, activity log and analysis reports.
Nothing leaves the machine.
