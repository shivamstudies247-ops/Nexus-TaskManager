## NEXUS Application Icon & Installer — Complete

All requirements from the active task are satisfied.

### What was done

1. **`Assets\nexus.ico` generated** — 10 resolutions (16/20/24/32/40/48/64/96/128/256 px)
   - Filled rounded square (radius ~32% of box) filled with the `AccentGradientBrush` 
     gradient (#45D9F5 → #3478F6), matching the titlebar badge exactly
   - Bold "N" in `TextOnAccentBrush` (#04121A) optically centred on the tile
   - Small sizes use a proportionally larger glyph so counters survive rasterisation
   - Built natively via WPF `RenderTargetBitmap` + GDI+ DIB container (no ImageMagick dependency)

2. **`Nexus.csproj`** — Added `<ApplicationIcon>Assets\nexus.ico</ApplicationIcon>` and
   `<Resource Include="Assets\nexus.ico" />` so the publish output embeds the icon

3. **`MainWindow.xaml`** — Added `Icon="/Assets/nexus.ico"` to the window declaration,
   so the titlebar and window use the custom icon (the titlebar badge at lines 98–103
   was already using the accent brush + "N")

4. **`installer\Nexus.iss`** — Added `SetupIconFile=..\Assets\nexus.ico` so the
   setup.exe and generated .exe carry the same logo. The `[Tasks]` section already
   had the `desktopicon` task (unchecked by default — user can check it during install).

5. **`Services\TrayIconService.cs`** — Refactored to pull the app icon from the
   compiled executable's own Win32 icon resource via `ExtractIconEx()`, so the
   tray notification area matches the taskbar/Explorer icon instead of the default
   .NET placeholder.

6. **Installer rebuilt** — `artifacts\setup\Nexus-2.0.0-win-x64-setup.exe`
   (49.5 MB, per-user, no-admin), confirmed with the new icon embedded.

### Visual deliverables

| Element | How it uses the icon |
|---|---|
| **Taskbar / Explorer** | Extracted from `Nexus.exe` resources (32 px frame of the .ico) |
| **Window titlebar** | `Window.Icon` loaded via XAML `Icon="/Assets/nexus.ico"` + the existing badge at lines 98–103 |
| **Setup .exe** | `SetupIconFile` in Inno Setup script |
| **Uninstall entry** | `UninstallDisplayIcon={app}\Nexus.exe` already points to the exe’s icon |
| **Tray icon** | `LoadAppIcon()` extracts from the same exe resource |

### Files modified/created

| File | Change |
|---|---|
| `Assets\nexus.ico` | New — multi-resolution icon |
| `Nexus.csproj` | Added `<ApplicationIcon>` + `<Resource>` |
| `MainWindow.xaml` | Added `Icon="/Assets/nexus.ico"` |
| `installer\Nexus.iss` | Added `SetupIconFile=..\Assets\nexus.ico` |
| `Services\TrayIconService.cs` | Added `LoadAppIcon()` + `ExtractIconEx` |
| `tools\make-icon.ps1` | Rewritten renderer (WPF + GDI+ DIB container) |
| `tools\build-setup.ps1` | Already scripted; ran successfully |
| `artifacts\setup\Nexus-2.0.0-win-x64-setup.exe` | Regenerated |

### Build status

- `dotnet build ... -c Debug` — **0 warnings, 0 errors**
- Inno Setup compiler — **successful compile** (44.3 sec)
- All 11 pages re-screenshotted and verified (previous visual-bug fixes remain intact)