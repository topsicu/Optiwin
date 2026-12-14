# AGENTS.md — Optiwin Project Guide & Change Log

> **Important for all future agents & sessions:**
> Read this file completely before modifying code, adding tabs, or adjusting Windows tweaks. Every feature, architectural boundary, and safety rule is documented here.

---

## Non-Negotiable Hard Rules

1. **NEVER `git push` without explicit user review and approval.** You may commit locally on `main`, inspect diffs, and run tests, but never push to GitHub (`https://github.com/topsicu/Optiwin.git`) unless the user explicitly tells you to push after reviewing.
2. **Pure native desktop app only — NOT a web app.** Optiwin is built with **C# / WPF on .NET 8** (`Wpf.Ui` Fluent Design) and ships as a **self-contained single-file portable `.exe`** (`dist/Optiwin.exe`). Never introduce Electron, WebView2, Node/React/web UI servers, or external installers.
3. **Keep the directory next to `Optiwin.exe` completely clean.** All runtime data (`settings.json`, `backups/`, `profiles/`, `logs/`) MUST be stored under `%LocalAppData%\Optiwin\` via `AppDataPaths`.
4. **Keep Windows 10 and Windows 11 mini-versions cleanly separated.** OS-specific tweaks belong exclusively in `Win10EditionModule` or `Win11EditionModule` — never leak Win10 tweaks into Win11 or vice versa.
5. **Update `AGENTS.md` on every feature or architectural change** so future agents and chats stay aligned.
6. **Never modify the host OS during automated tests.** All xUnit tests must stay read-only or operate inside isolated temporary directories (`AppDataPaths(tempRoot)`).

---

## Project Architecture

```text
Optiwin/
├── Optiwin.sln
├── AGENTS.md
├── scripts/
│   ├── compile-shaders.ps1         # Compiles HLSL ps_3_0 pixel shader via d3dcompiler_47.dll
│   ├── generate-icon.ps1           # Generates multi-resolution Liquid Glass Optiwin.ico
│   └── publish-portable.ps1        # Auto-closes running app, runs tests + publishes dist/Optiwin.exe
├── src/
│   ├── Optiwin.Core/               # OS-agnostic engine, models, storage, Win10 & Win11 editions
│   │   ├── Detection/              # OsVersionDetector (Build < 22000 => Win10, >= 22000 => Win11), SystemInfoService
│   │   ├── Editions/
│   │   │   ├── IWindowsEditionModule.cs
│   │   │   ├── SharedTweaksCatalog.cs
│   │   │   ├── Win10/Win10EditionModule.cs
│   │   │   └── Win11/Win11EditionModule.cs
│   │   ├── Engine/                 # RegistryHelper, ServiceHelper, ScheduledTaskHelper, AppxHelper,
│   │   │                           # NetworkHelper, PowerPlanHelper, CleanupEngine, RestorePointService,
│   │   │                           # ExplorerHelper, OptimizationScoreCalculator, OptimizationEngine
│   │   ├── Models/                 # TweakDefinition, TweakActions, BackupSnapshot, PresetProfile, etc.
│   │   ├── Software/               # SoftwareCatalog, WingetOutputParser, WingetService (Winget Hub)
│   │   ├── Startup/                # StartupPathResolver, StartupApprovedHelper, StartupManagerService
│   │   └── Storage/                # AppDataPaths, AppLogger, SettingsStore, BackupStore, ProfileStore
│   └── Optiwin.App/                # Native WPF (.NET 8) Liquid Glass UI shell
│       ├── app.manifest            # UAC requireAdministrator + PerMonitorV2 DPI + Win10/11 GUID
│       ├── Assets/                 # Multi-resolution Optiwin.ico (embedded app & window icon)
│       ├── Navigation/             # IAppTab + BuiltInTabs (Optimize, Apps, Startup, Backups, Settings)
│       ├── Controls/               # LiquidGlassPanel + LiquidGlassShaderEffect (ps_3_0), TweakCard, ConsoleDrawer
│       ├── Shaders/                # LiquidGlass.hlsl + compiled LiquidGlass.ps (embedded resource)
│       ├── ViewModels/             # MainWindow, Optimize, Apps, Startup, Backups, Settings ViewModels
│       ├── Views/                  # MainWindow (macOS top bar + sliding glass menu), Optimize, Apps, Startup, Backups, Settings Views
│       ├── Converters/             # Risk colors, log severity colors, byte formatting, reversibility text
│       └── Resources/              # GlassThemeDark.xaml, GlassThemeLight.xaml, ThemeManager.cs, ThemeStyles.xaml
└── tests/
    └── Optiwin.Core.Tests/         # xUnit tests (OS detection, dual-edition integrity, backup/profile JSON, cleanup)
```

### Dual-Edition Bootstrap ("2 Mini-Versions")
- On startup (`App.xaml.cs`), `SystemInfoService` calls `OsVersionDetector.DetectHost(args)`.
- Build `< 22000` loads **`Win10EditionModule`**; Build `>= 22000` loads **`Win11EditionModule`**.
- Optional CLI flag `--force-edition=win10` or `--force-edition=win11` overrides the loaded module for UI/catalog inspection across OS versions.

### Extensible Multi-Tab Sidebar (`IAppTab`)
Future major tabs (e.g., Software Installer, Startup Manager, System Monitor) plug into the left navigation rail cleanly:
1. Create a View (`Views/MyNewView.xaml`) and ViewModel (`ViewModels/MyNewViewModel.cs`).
2. Implement `IAppTab` (`Id`, `Title`, `Icon`, `Order`, `Placement`, `ViewModelType`, `ViewType`).
3. Register the `IAppTab`, ViewModel, and View in `App.xaml.cs` `ConfigureServices(...)`. `MainWindow` binds dynamically to `PrimaryTabs` and `FooterTabs`.

---

## Implemented Features (v1 — Windows Optimization Tab)

### Shell & Global UX
- **Immediate UAC Elevation** via `app.manifest`.
- **Compact Header Status Strip**: Active Edition (`Windows 10 Edition` / `Windows 11 Edition` + Build), Admin badge, CPU + RAM snapshot, live Pending changes badge, and Light/Dark theme toggle.
- **Collapsible Live Console Drawer**: Real-time color-coded log output from `AppLogger` (also written daily to `%LocalAppData%\Optiwin\logs\optiwin_yyyyMMdd.log`) with `Clear` and `Export Log`.
- **Contextual Restart Banner**: Automatically prompts after applying Explorer UI tweaks (with a one-click **`Restart Explorer`** button) or reboot-requiring tweaks (e.g., HAGS, Winsock reset).

### Optimize Tab (`OptimizeView`)
- **Live State Detection**: Scans Registry (64-bit view), Win32 Services, Scheduled Tasks (single batch query), Appx packages (single batch query), Power Plan, Hibernation, and DNS on launch so toggles reflect actual PC state.
- **Batch Select & Apply**: Toggle switches mark pending deltas (`Pending` pill) without mutating Windows until clicking **`Apply Selected`**.
- **Optional System Restore Point**: Checkbox `[ ] Create System Restore Point before applying` in the sticky bottom Apply bar (user-controlled; default configurable in Settings).
- **Automatic Pre-Apply JSON Backup**: Every batch saves exact pre-edit values (Registry values & absence, Registry keys, Service startup modes & running status, Scheduled Task states, Power Plan GUID, and per-adapter DNS config) to `%LocalAppData%\Optiwin\backups\`.
- **Presets & Profiles**: Built-in `Safe Recommended`, `Gaming / Low Latency`, and `Max Privacy & Debloat` presets (tailored per Win10/Win11 edition), plus **`Import JSON`** and **`Export JSON`**.
- **Search & Filters**: Real-time search (matches title, description, and technical details/registry paths) + Risk Level filter + State filter (`All`, `Enabled`, `Disabled`, `Pending Changes`).
- **Hover Tooltips & Risk Badges**: Every tweak card shows `Safe` / `Moderate` / `Advanced` badges, reversibility indicators (`Store Reinstall`, `One-Shot`), and a tooltip detailing exact Registry keys, service names, Appx IDs, or commands.

### All 8 Optimization Categories
1. **Bloatware / Appx**:
   - *Shared*: Xbox/Gaming Overlay apps, Bing Weather/News/Finance/Sports, Solitaire, Feedback Hub/Get Help/Tips, Phone Link, Windows Maps, Sound Recorder, OneDrive official uninstaller (`Moderate`).
   - *Win10*: Cortana App, People, Skype, Mixed Reality Portal, 3D Viewer, Paint 3D, Print 3D, Mail & Calendar, Groove Music, Movies & TV.
   - *Win11*: Clipchamp, Copilot & Bing Search Appx, Consumer Teams / MSTeams, New Outlook, Quick Assist, Dev Home, Microsoft To Do.
2. **Privacy & Telemetry**:
   - *Shared*: Diagnostic Telemetry (`AllowTelemetry=0`), Advertising ID & App Launch Tracking, Tailored Experiences & Input Personalization, Activity History & Cloud Sync, Bing Web Search in Start off, System Location (`Moderate`), Telemetry Scheduled Tasks group (`Microsoft Compatibility Appraiser`, `ProgramDataUpdater`, `Consolidator`, `UsbCeip`, `QueueReporting`, `DmClient`, `XblGameSaveTask`).
   - *Win10*: Disable Cortana Policy (`AllowCortana=0`), Disable Timeline (`EnableTimeline=0`).
   - *Win11*: Disable Windows Copilot (`TurnOffWindowsCopilot=1`), Disable Recall AI Snapshots (`DisableAIDataAnalysis=1`), Disable Search Highlights.
3. **Services Optimizer** (Win32 `ChangeServiceConfigW`):
   - `DiagTrack` & `dmwappushservice`, Legacy services (`Fax`, `MapsBroker`, `RemoteRegistry`, `RetailDemo`), Diagnostic Policy (`DPS`, `WdiServiceHost` -> Manual), Xbox services (`Moderate`), `SysMain` (`Moderate`), `WSearch` (`Moderate`), `Spooler` (`Moderate`), Geolocation/Biometrics `lfsvc`/`WbioSrvc` (`Advanced`).
4. **Network & Internet**:
   - Fast DNS Switcher (Cloudflare, Google, Quad9, AdGuard, DHCP), Disable Delivery Optimization P2P (`DODownloadMode=0`), Disable Network Throttling Index & `SystemResponsiveness=0`, TCP Autotuning & RSS optimization, Disable Nagle's Algorithm (`Moderate`), Flush DNS Cache (`One-Shot`), Reset Winsock Catalog (`Advanced`, `One-Shot`, Reboot).
5. **Storage & Cleanup**:
   - Live MB/GB size scanner + safe locked-file-tolerant cleaner for: User `%TEMP%`, `C:\Windows\Temp`, `C:\Windows\Prefetch`, Windows Update Download Cache (safely stops/restarts `wuauserv`), Delivery Optimization Cache, Explorer Thumbnail Cache, DirectX/NVIDIA/AMD Shader Caches, Windows Error Reporting & Crash Dumps, Recycle Bin (`SHEmptyRecycleBinW`), Windows CBS & DISM Logs (`Moderate`).
   - Toggle: Disable Hibernation (`powercfg /h off`, `Moderate`).
6. **Performance & Gaming**:
   - Ultimate Performance Power Plan, Game Mode ON, Disable Game Bar & Game DVR, Disable Mouse Acceleration, Optimize Visual Effects (preserving smooth fonts & thumbnails), Remove Startup App Delay, Hardware-Accelerated GPU Scheduling / HAGS (`Moderate`, Reboot), Disable Fullscreen Optimizations (`Moderate`), Disable CPU Power Throttling (`Moderate`), Background Apps policy (`Win10` vs `Win11`).
7. **UI & Explorer**:
   - *Shared*: Show File Extensions, Show Hidden Files, Open Explorer to `This PC`, Disable Start/Settings/Lockscreen Ads & Suggestions, Disable Sticky Keys Popup.
   - *Win10*: Disable News & Interests, Hide Meet Now, Hide Cortana Button, Hide Task View Button.
   - *Win11*: Restore Classic Right-Click Context Menu (`{86ca1aa0-...}`), Left-Align Taskbar, Hide Widgets Button, Hide Chat/Teams Button, Hide Copilot Button, Disable Start Recommended Ads.
8. **Windows Update**:
   - Prevent Auto-Reboot While Logged On, Disable Store Auto-Updates, Exclude Drivers from Windows Update (`Moderate`), Security-Only Deferral (Feature 365d / Quality 4d, `Moderate`), Pause Updates 35 Days (`Moderate`).

### Backups & Undo (`BackupsView`) & Settings (`SettingsView`)
- **Backups & Undo**: Lists saved JSON snapshots newest-first, lets the user expand and inspect exact captured values, click **`Restore Snapshot`** for full rollback, or **`Delete`** old snapshots.
- **Settings**: Light/Dark theme switch, default Restore Point toggle, detected OS Edition/hardware summary, and **`Open Data Folder`** shortcut to `%LocalAppData%\Optiwin`.

---

## Build, Test & Portable Publish Commands

> Note: `.NET 8 SDK` is installed at `%LocalAppData%\Microsoft\dotnet`.

```powershell
# Build Release
dotnet build Optiwin.sln -c Release

# Run automated xUnit tests
dotnet test Optiwin.sln -c Release

# Test + publish single-file self-contained portable dist\Optiwin.exe
.\scripts\publish-portable.ps1
```

---

## Changelog

### v1.3.0 — Faza 3: `Apps` (Winget Hub) & `Startup` (Startup Manager) Tabs
- **Apps Tab (`AppsView` / `WingetService`)**:
  - Added curated 50+ app catalog across 6 categories (*Browsers*, *Gaming*, *Communication*, *Media*, *Utilities*, *Dev & Runtimes*) with responsive 2-column cards, live `winget list` Installed detection, batch silent install queue (`Install Selected`), inline `Uninstall` confirmation, **Updates** mode (`winget upgrade` selective & `Upgrade All`), and free **Winget Search** across the entire repository.
- **Startup Tab (`StartupView` / `StartupManagerService`)**:
  - Scans `HKCU`/`HKLM` `Run` & `RunOnce`, `WOW6432Node\...\Run`, User & All Users Startup folders, and non-Microsoft Logon Scheduled Tasks.
  - Supports non-destructive Task-Manager-synced ON/OFF toggling (`StartupApproved` 12-byte binary format) with automatic JSON backup to `BackupStore`, `Open File Location`, search/source/state filters, and inline-confirmed entry deletion.
- **Navigation Order**: Updated `BuiltInTabs` to `Optimize · Apps · Startup · Backups | Settings` with lazy initialization on first tab open.

### v1.2.0 — Faza 2: Visual Polish, Custom `.ico`, Live Liquid Glass Controls, 2-Col Grid & Optimize/Backups Pro
- **Custom Multi-Resolution `.ico`**: Added `scripts/generate-icon.ps1` producing `Assets/Optiwin.ico` (16–256px macOS/iOS 26 obsidian squircle + cyan-blue bolt) embedded as the executable and `MainWindow` icon.
- **Sliding Liquid Glass Nav Pill & Page Transitions**: Added spring-eased (`BackEase`) `ActiveNavIndicator` sliding pill inside `MainWindow`'s floating menu (using compact tab labels ready for Phase 3–5 tabs) plus smooth fade/slide transitions on tab and category switches.
- **Live Liquid Glass Personalization & Accent Colors**: Extended `AppSettings` (`SettingsStore.cs`) and `ThemeManager.cs` with 6 custom Accent Colors (`Blue`, `Violet`, `Emerald`, `Amber`, `Rose`, `Monochrome`), 3 Glass Material presets (`Clear`, `Frosted`, `Smoked`), and 4 live sliders (*Blur*, *Refraction*, *Darkness*, *Edge Dispersion*) updating all `LiquidGlassPanel` instances in real time.
- **Responsive 2-Column Tweak Grid**: `OptimizeView` dynamically switches between 2 columns (`>= 1060px`) and 1 column using `UniformGrid`.
- **PC Optimization Score & Recommendations**: Added `OptimizationScoreCalculator` + discreet score chip in `OptimizeView` with one-click Safe baseline recommendations.
- **Inline Liquid Glass Pre-Apply Summary & Warnings**: Clicking `Apply Selected` opens an inline review drawer above the bottom capsule highlighting `Advanced` or non-JSON-reversible changes (`Warning20`) before confirming.
- **Granular Single-Entry Undo**: Added `OptimizationEngine.RestoreEntryAsync` and per-entry `Restore` buttons inside `BackupsView` snapshots.
- **Extended Gaming & Latency Tweaks**: Added `perf-disable-mpo`, `perf-usb-selective-suspend`, `perf-disable-fast-startup`, `perf-mmcss-gaming`, and `perf-audio-low-latency` to `SharedTweaksCatalog` and both `Gaming / Low Latency` presets.

### v1.1.2 — Native HLSL Port of `ybouane/liquidglass`
- Ported [`ybouane/liquidglass`](https://github.com/ybouane/liquidglass)'s optical GLSL pipeline (`rrSDF`, `bevelHeight` curved cross-section, dual-surface biconvex & dome refraction, edge chromatic aberration, edge-weighted 8-tap optical blur, multi-light Blinn-Phong specular, top-biased inner stroke, Fresnel rim, and padded `20px` outer/contact shadow) into `Shaders/LiquidGlass.hlsl` (`ps_3_0`).
- Updated `LiquidGlassShaderEffect` (`Point4D` register constants `c0..c5`) and `LiquidGlassPanel` (`ShadowPad = 20`, padded `BackdropTarget` Viewbox sampling, `brightness = -0.28` dark-glass preset).

### v1.1.1 — iPhone iOS 26 GPU HLSL Liquid Glass Shader & Smoked Dark Tuning
- Replaced the bright XAML glass overlays in `LiquidGlassPanel` with a real GPU-compiled **HLSL `ps_3_0` Pixel Shader** (`Shaders/LiquidGlass.hlsl` -> `LiquidGlass.ps` via `scripts/compile-shaders.ps1` + `d3dcompiler_47.dll`, exposed by `Controls/LiquidGlassShaderEffect.cs`).
- Shader implements signed-distance-field (`sdRoundedBox`) anti-aliased pill geometry, curved-perimeter optical lens refraction, subtle chromatic RGB edge dispersion, inner bezel depth shadow, razor-thin directional Fresnel catch-light, and cursor-tracking specular sheen.
- Tuned `GlassThemeDark.xaml` and shader dark-mode tint to sleek smoked obsidian glass (eliminating overly bright/milky glare) and added `ThemeManager.ThemeChanged` so live `LiquidGlassPanel` instances sync Light/Dark mode immediately.

### v1.1.0 — Minimalist Liquid Glass Floating Menu & Custom macOS Top Bar
- Replaced standard Windows window chrome and heavy side rail with a borderless custom **macOS-style top bar** (`WindowChrome` + `WM_GETMINMAXINFO` taskbar-safe maximize, interactive traffic lights `×` `−` `+`, compact edition & RAM indicators, console drawer toggle, and Light/Dark theme toggle).
- Built native **`LiquidGlassPanel`** control (`Controls/LiquidGlassPanel.xaml(.cs)`) using live sibling `VisualBrush` refraction/zoom, GPU `BlurEffect`, translucent tint, top caustic sheen, mouse-tracking specular glow, and Fresnel rim border.
- Moved `IAppTab` navigation into a centered **floating Liquid Glass pill** at the top of the workspace and converted the Optimize action bar into a **floating Liquid Glass capsule** at the bottom, with translucent glass cards across all views and `GlassThemeDark` / `GlassThemeLight` theme switching via `ThemeManager`.
- Hid the category strip's horizontal scrollbar (`OptimizeView.xaml`) and added hover mouse-wheel horizontal scrolling (`CategoryScrollViewer_PreviewMouseWheel`).

### v1.0.1 — Startup XAML & Backdrop Hardening
- Fixed startup `XamlParseException` in `Controls/ConsoleDrawer.xaml` (`Terminal24` -> valid `WindowConsole20` symbol in `WPF-UI 3.0.5`).
- Added `BoolToAppearanceConverter` in `Converters/ValueConverters.cs` and `ThemeStyles.xaml`, replacing inline `ui:Button` style triggers in `MainWindow.xaml` and `OptimizeView.xaml`.
- Changed `MainWindow.xaml` `WindowBackdropType` to `Auto` for clean Windows 10 & Windows 11 compatibility.
- Added global unhandled exception handlers in `App.xaml.cs` logging fatal errors to `%LocalAppData%\Optiwin\logs\crash.log` with a user-visible `MessageBox`.

### v1.0.0 — Initial Release (Optimization Tab + Core Engine)
- Created `Optiwin.Core`, `Optiwin.App` (WPF + `Wpf.Ui` Fluent UI), and `Optiwin.Core.Tests`.
- Implemented dual-edition `Win10EditionModule` & `Win11EditionModule` auto-routing via `OsVersionDetector`.
- Implemented all 8 optimization categories, live PC state scanner, batch apply engine, optional System Restore Point, automatic pre-apply JSON backup & one-click Undo, preset/profile JSON import/export, live search & risk/state filters, collapsible live Console Drawer, and `scripts/publish-portable.ps1`.
