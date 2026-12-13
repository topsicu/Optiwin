# Optiwin

Native, portable **C# / WPF (.NET 8)** Windows 10 & Windows 11 optimization desktop utility.

## Highlights
- **Portable Single-File `.exe`**: Runs standalone with zero installers (`dist/Optiwin.exe`).
- **Dual Windows 10 / Windows 11 Edition Modules**: Automatically detects OS build (`< 22000` vs `>= 22000`) and loads the matching module (or `--force-edition=win10` / `--force-edition=win11` for previewing).
- **8 Optimization Categories**: Bloatware/Appx, Privacy & Telemetry (including Telemetry Scheduled Tasks), Services Optimizer, Network & Internet (DNS Switcher, Nagle, TCP Autotuning, Flush/Reset), Storage & Cleanup (with live MB/GB scan), Performance & Gaming, UI & Explorer, and Windows Update Control.
- **Safe Batch Workflow**: Live PC state detection, `Safe` / `Moderate` / `Advanced` risk badges, technical tooltips, optional System Restore Point, automatic pre-apply JSON backups with one-click Undo, built-in presets + JSON profile import/export, and a collapsible Live Console Drawer.
- **Clean Portable Storage**: All settings, backups, profiles, and logs live in `%LocalAppData%\Optiwin\`.

## Build & Package

```powershell
# Build Release
dotnet build Optiwin.sln -c Release

# Run automated xUnit tests
dotnet test Optiwin.sln -c Release

# Test and publish self-contained single-file portable dist\Optiwin.exe
.\scripts\publish-portable.ps1
```

See [AGENTS.md](AGENTS.md) for architecture details and contributor guidelines.
