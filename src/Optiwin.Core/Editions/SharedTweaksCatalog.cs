using Microsoft.Win32;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;

namespace Optiwin.Core.Editions;

public static class SharedTweaksCatalog
{
    public static IReadOnlyList<TweakDefinition> GetSharedTweaks() =>
    [
        // ======================== 1. BLOATWARE / APPX ========================
        new()
        {
            Id = "bloat-xbox-apps",
            Name = "Remove Xbox & Gaming Overlay Apps",
            Description = "Uninstalls Xbox App, Xbox Gaming Overlay, Xbox Speech To Text, and Identity Provider.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.XboxApp, Microsoft.XboxGamingOverlay, Microsoft.XboxGameOverlay, Microsoft.XboxSpeechToTextOverlay, Microsoft.XboxIdentityProvider",
            Actions =
            [
                new AppxRemovalAction("Microsoft.XboxApp", "Xbox App"),
                new AppxRemovalAction("Microsoft.XboxGamingOverlay", "Xbox Gaming Overlay"),
                new AppxRemovalAction("Microsoft.XboxGameOverlay", "Xbox Game Overlay"),
                new AppxRemovalAction("Microsoft.XboxSpeechToTextOverlay", "Xbox Speech To Text"),
                new AppxRemovalAction("Microsoft.XboxIdentityProvider", "Xbox Identity Provider")
            ]
        },
        new()
        {
            Id = "bloat-bing-suite",
            Name = "Remove Bing Weather, News, Finance & Sports",
            Description = "Removes preinstalled MSN/Bing consumer information apps.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.BingWeather, Microsoft.BingNews, Microsoft.BingFinance, Microsoft.BingSports",
            Actions =
            [
                new AppxRemovalAction("Microsoft.BingWeather", "Bing Weather"),
                new AppxRemovalAction("Microsoft.BingNews", "Bing News"),
                new AppxRemovalAction("Microsoft.BingFinance", "Bing Finance"),
                new AppxRemovalAction("Microsoft.BingSports", "Bing Sports")
            ]
        },
        new()
        {
            Id = "bloat-solitaire",
            Name = "Remove Microsoft Solitaire Collection",
            Description = "Uninstalls the bundled Solitaire ad-supported game suite.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.MicrosoftSolitaireCollection",
            Actions = [new AppxRemovalAction("Microsoft.MicrosoftSolitaireCollection", "Microsoft Solitaire")]
        },
        new()
        {
            Id = "bloat-help-tips-feedback",
            Name = "Remove Feedback Hub, Get Help & Tips",
            Description = "Removes built-in Microsoft feedback, help, and onboarding apps.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.WindowsFeedbackHub, Microsoft.GetHelp, Microsoft.Getstarted",
            Actions =
            [
                new AppxRemovalAction("Microsoft.WindowsFeedbackHub", "Feedback Hub"),
                new AppxRemovalAction("Microsoft.GetHelp", "Get Help"),
                new AppxRemovalAction("Microsoft.Getstarted", "Tips / Get Started")
            ]
        },
        new()
        {
            Id = "bloat-phone-link",
            Name = "Remove Phone Link (Your Phone)",
            Description = "Uninstalls the Phone Link mobile companion background app.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.YourPhone",
            Actions = [new AppxRemovalAction("Microsoft.YourPhone", "Phone Link")]
        },
        new()
        {
            Id = "bloat-maps",
            Name = "Remove Windows Maps",
            Description = "Uninstalls the built-in Windows Maps application.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.WindowsMaps",
            Actions = [new AppxRemovalAction("Microsoft.WindowsMaps", "Windows Maps")]
        },
        new()
        {
            Id = "bloat-sound-recorder",
            Name = "Remove Windows Sound Recorder",
            Description = "Uninstalls the built-in voice/sound recording app.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.WindowsSoundRecorder",
            Actions = [new AppxRemovalAction("Microsoft.WindowsSoundRecorder", "Sound Recorder")]
        },
        new()
        {
            Id = "bloat-onedrive",
            Name = "Uninstall Microsoft OneDrive",
            Description = "Stops OneDrive and runs its official uninstaller (only enable if you do not sync with OneDrive).",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Runs OneDriveSetup.exe /uninstall and terminates OneDrive.exe",
            Actions = [new OneDriveUninstallAction()]
        },

        // ======================== 2. PRIVACY & TELEMETRY ========================
        new()
        {
            Id = "priv-diagnostic-telemetry",
            Name = "Minimize Diagnostic Telemetry Data",
            Description = "Sets Windows diagnostic telemetry to minimum/Security level and disables CEIP/feedback prompts.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection\\AllowTelemetry = 0\nHKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection\\AllowTelemetry = 0\nHKCU\\SOFTWARE\\Microsoft\\Siuf\\Rules\\NumberOfSIUFInPeriod = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "priv-advertising-id",
            Name = "Disable Advertising ID & App Launch Tracking",
            Description = "Prevents apps from tracking your advertising ID or recording which apps you launch in Start.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo\\Enabled = 0\nHKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\Start_TrackProgs = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "priv-tailored-experiences",
            Name = "Disable Tailored Experiences & Input Personalization",
            Description = "Stops Windows from using diagnostic data for personalized tips/ads and disables typing/inking data harvesting.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Privacy\\TailoredExperiencesWithDiagnosticDataEnabled = 0\nHKCU\\SOFTWARE\\Microsoft\\InputPersonalization\\RestrictImplicitInkCollection = 1\nHKCU\\SOFTWARE\\Microsoft\\InputPersonalization\\RestrictImplicitTextCollection = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1, RegistryValueKind.DWord, 0),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1, RegistryValueKind.DWord, 0)
            ]
        },
        new()
        {
            Id = "priv-activity-history",
            Name = "Disable Activity History & Cloud Sync",
            Description = "Prevents Windows from collecting and uploading your app/file activity history to Microsoft.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System\\EnableActivityFeed = 0\nPublishUserActivities = 0\nUploadUserActivities = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "priv-bing-start-search",
            Name = "Disable Bing Web Search in Start Menu",
            Description = "Keeps Start Menu searches strictly local and much faster by disabling Bing web queries.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Policies\\Microsoft\\Windows\\Explorer\\DisableSearchBoxSuggestions = 1\nHKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search\\BingSearchEnabled = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "priv-location-tracking",
            Name = "Disable System-Wide Location Tracking",
            Description = "Disables Windows Location Services globally (apps like Weather/Maps will not detect location).",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\location\\Value = Deny",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Deny", RegistryValueKind.String, "Allow")
            ]
        },
        new()
        {
            Id = "priv-telemetry-tasks",
            Name = "Disable Telemetry Scheduled Tasks",
            Description = "Disables background Microsoft CEIP, Compatibility Appraiser, Error Reporting, and Feedback scheduled tasks.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Disables tasks: Microsoft Compatibility Appraiser, ProgramDataUpdater, Consolidator, UsbCeip, QueueReporting, DmClient, XblGameSaveTask",
            Actions =
            [
                new ScheduledTaskAction(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser"),
                new ScheduledTaskAction(@"\Microsoft\Windows\Application Experience\ProgramDataUpdater"),
                new ScheduledTaskAction(@"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"),
                new ScheduledTaskAction(@"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip"),
                new ScheduledTaskAction(@"\Microsoft\Windows\Windows Error Reporting\QueueReporting"),
                new ScheduledTaskAction(@"\Microsoft\Windows\Feedback\Siuf\DmClient"),
                new ScheduledTaskAction(@"\Microsoft\XblGameSave\XblGameSaveTask")
            ]
        },

        // ======================== 3. SERVICES OPTIMIZER ========================
        new()
        {
            Id = "svc-diagtrack",
            Name = "Disable Connected User Experiences & Telemetry (DiagTrack)",
            Description = "Stops and disables the primary Windows telemetry collection service.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Services: DiagTrack (Disabled), dmwappushservice (Disabled)",
            Actions =
            [
                new ServiceAction("DiagTrack", ServiceStartType.Disabled, ServiceStartType.Automatic),
                new ServiceAction("dmwappushservice", ServiceStartType.Disabled, ServiceStartType.Manual)
            ]
        },
        new()
        {
            Id = "svc-legacy-bloat",
            Name = "Disable Legacy & Unused Windows Services",
            Description = "Disables Fax, Downloaded Maps Manager (MapsBroker), Remote Registry, and Retail Demo services.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Services: Fax, MapsBroker, RemoteRegistry, RetailDemo -> Disabled",
            Actions =
            [
                new ServiceAction("Fax", ServiceStartType.Disabled, ServiceStartType.Manual),
                new ServiceAction("MapsBroker", ServiceStartType.Disabled, ServiceStartType.Automatic),
                new ServiceAction("RemoteRegistry", ServiceStartType.Disabled, ServiceStartType.Disabled),
                new ServiceAction("RetailDemo", ServiceStartType.Disabled, ServiceStartType.Manual)
            ]
        },
        new()
        {
            Id = "svc-diagnostics",
            Name = "Set Diagnostic Policy Services to Manual",
            Description = "Switches DPS and WdiServiceHost from Automatic to Manual so they only run when troubleshooting.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Services: DPS, WdiServiceHost -> Manual",
            Actions =
            [
                new ServiceAction("DPS", ServiceStartType.Manual, ServiceStartType.Automatic, StopWhenDisabled: false),
                new ServiceAction("WdiServiceHost", ServiceStartType.Manual, ServiceStartType.Manual, StopWhenDisabled: false)
            ]
        },
        new()
        {
            Id = "svc-xbox",
            Name = "Disable Xbox Live Background Services",
            Description = "Disables Xbox Accessory Management, Auth Manager, Game Save, and Networking services (skip if playing Xbox Game Pass PC games).",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Services: XblAuthManager, XblGameSave, XboxGipSvc, XboxNetApiSvc -> Disabled",
            Actions =
            [
                new ServiceAction("XblAuthManager", ServiceStartType.Disabled, ServiceStartType.Manual),
                new ServiceAction("XblGameSave", ServiceStartType.Disabled, ServiceStartType.Manual),
                new ServiceAction("XboxGipSvc", ServiceStartType.Disabled, ServiceStartType.Manual),
                new ServiceAction("XboxNetApiSvc", ServiceStartType.Disabled, ServiceStartType.Manual)
            ]
        },
        new()
        {
            Id = "svc-sysmain",
            Name = "Disable SysMain (Superfetch)",
            Description = "Stops background RAM/disk preloading. Recommended for SSDs and gaming; keep enabled on older mechanical HDDs.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Service: SysMain -> Disabled",
            Actions = [new ServiceAction("SysMain", ServiceStartType.Disabled, ServiceStartType.Automatic)]
        },
        new()
        {
            Id = "svc-wsearch",
            Name = "Disable Windows Search Indexing (WSearch)",
            Description = "Eliminates background disk indexing overhead; Start/Explorer searches remain functional but slightly slower on huge folders.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Service: WSearch -> Disabled",
            Actions = [new ServiceAction("WSearch", ServiceStartType.Disabled, ServiceStartType.Automatic)]
        },
        new()
        {
            Id = "svc-spooler",
            Name = "Disable Print Spooler (Spooler)",
            Description = "Disables printing support for users without printers (reduces background attack surface and memory).",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Service: Spooler -> Disabled",
            Actions = [new ServiceAction("Spooler", ServiceStartType.Disabled, ServiceStartType.Automatic)]
        },
        new()
        {
            Id = "svc-geolocation-biometrics",
            Name = "Disable Geolocation & Biometrics Services",
            Description = "Disables lfsvc (Geolocation) and WbioSrvc (Windows Hello Fingerprint/Face). Do not enable if you use Windows Hello biometrics.",
            Category = TweakCategory.Services,
            RiskLevel = RiskLevel.Advanced,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Services: lfsvc, WbioSrvc -> Disabled",
            Actions =
            [
                new ServiceAction("lfsvc", ServiceStartType.Disabled, ServiceStartType.Manual),
                new ServiceAction("WbioSrvc", ServiceStartType.Disabled, ServiceStartType.Manual)
            ]
        },

        // ======================== 4. NETWORK & INTERNET ========================
        new()
        {
            Id = "net-dns-preset",
            Name = "Use Fast Privacy DNS Provider",
            Description = "Configures active Ethernet/Wi-Fi adapters with fast low-latency DNS instead of slower ISP resolvers.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            Options = NetworkHelper.GetDnsChoices(),
            DefaultOptionKey = NetworkHelper.OptionCloudflare,
            TechnicalDetails = "Applies IPv4 Primary/Secondary DNS via netsh interface ip set/add dns on active physical adapters (backed up before change).",
            Actions = [new DnsPresetAction()]
        },
        new()
        {
            Id = "net-delivery-optimization",
            Name = "Disable Windows Update P2P Bandwidth Sharing",
            Description = "Stops Windows from uploading your update cache to other PCs over the internet or LAN.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization\\DODownloadMode = 0 (HTTP only, no P2P)",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "net-throttling-index",
            Name = "Disable Network Throttling & Multimedia Latency Cap",
            Description = "Removes Windows' 10-packets/ms multimedia throttling cap and prioritizes foreground low-latency traffic.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\NetworkThrottlingIndex = 0xFFFFFFFF\nSystemResponsiveness = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord, 10),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0, RegistryValueKind.DWord, 20)
            ]
        },
        new()
        {
            Id = "net-tcp-autotuning",
            Name = "Optimize TCP Autotuning & RSS",
            Description = "Ensures TCP Receive Window Auto-Tuning is set to Normal and Receive Side Scaling (RSS) is enabled for max throughput.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Runs: netsh int tcp set global autotuninglevel=normal & rss=enabled",
            Actions =
            [
                new CommandAction("netsh.exe", "int tcp set global autotuninglevel=normal"),
                new CommandAction("netsh.exe", "int tcp set global rss=enabled")
            ]
        },
        new()
        {
            Id = "net-disable-nagle",
            Name = "Disable Nagle's Algorithm (Lower Gaming Ping)",
            Description = "Sets TcpAckFrequency=1 and TCPNoDelay=1 on active network adapters so small packets send immediately without batch delay.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{ActiveNIC}\\TcpAckFrequency = 1, TCPNoDelay = 1",
            Actions = [new NagleAction()]
        },
        new()
        {
            Id = "net-flush-dns",
            Name = "Flush DNS Resolver Cache",
            Description = "One-shot command to purge stale/cached DNS records immediately on Apply.",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.DestructiveCleanup,
            TechnicalDetails = "Runs: ipconfig.exe /flushdns",
            Actions = [new CommandAction("ipconfig.exe", "/flushdns")]
        },
        new()
        {
            Id = "net-reset-winsock",
            Name = "Reset Winsock Catalog (Fix Network Glitches)",
            Description = "One-shot repair resetting the Windows Sockets catalog to a clean state (requires reboot afterward).",
            Category = TweakCategory.Network,
            RiskLevel = RiskLevel.Advanced,
            Reversibility = Reversibility.DestructiveCleanup,
            RestartRequirement = RestartRequirement.SystemReboot,
            TechnicalDetails = "Runs: netsh.exe winsock reset (requires system reboot)",
            Actions = [new CommandAction("netsh.exe", "winsock reset")]
        },

        // ======================== 5. STORAGE & CLEANUP (TOGGLE) ========================
        new()
        {
            Id = "cleanup-disable-hibernation",
            Name = "Disable Hibernation (Reclaim hiberfil.sys GBs)",
            Description = "Disables Windows Hibernation and deletes C:\\hiberfil.sys, freeing ~40% of your RAM size on disk (skip on laptops if you rely on Hibernate).",
            Category = TweakCategory.Cleanup,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "Runs: powercfg.exe /h off (reversible via toggle / powercfg /h on)",
            Actions = [new HibernationAction()]
        },

        // ======================== 6. PERFORMANCE & GAMING ========================
        new()
        {
            Id = "perf-ultimate-power",
            Name = "Activate Ultimate Performance Power Plan",
            Description = "Duplicates (if needed) and activates Microsoft's Ultimate Performance power scheme to eliminate CPU parking/ramp delays.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "powercfg /duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & /setactive (falls back to High Performance if unavailable)",
            Actions = [new PowerPlanAction()]
        },
        new()
        {
            Id = "perf-game-mode",
            Name = "Enable Windows Game Mode",
            Description = "Prioritizes active games and suppresses background update/notification interruptions while gaming.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\GameBar\\AutoGameModeEnabled = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord, 0)
            ]
        },
        new()
        {
            Id = "perf-disable-gamedvr",
            Name = "Disable Game Bar & Game DVR Background Recording",
            Description = "Turns off background screen capture hooks that can add frame-time stutter in games.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\System\\GameConfigStore\\GameDVR_Enabled = 0\nHKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\GameDVR\\AppCaptureEnabled = 0\nHKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR\\AllowGameDVR = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "perf-mouse-accel",
            Name = "Disable Mouse Acceleration (1:1 Raw Aim)",
            Description = "Disables 'Enhance pointer precision' for predictable 1:1 mouse movement in games and desktop work.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\Control Panel\\Mouse\\MouseSpeed = 0, MouseThreshold1 = 0, MouseThreshold2 = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String, "1"),
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String, "6"),
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String, "10")
            ]
        },
        new()
        {
            Id = "perf-visual-effects",
            Name = "Optimize Visual Effects (Keep Smooth Fonts & Thumbnails)",
            Description = "Disables heavy window animations and shadows while preserving ClearType font smoothing and Explorer thumbnails.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects\\VisualFXSetting = 3\nHKCU\\Control Panel\\Desktop\\WindowMetrics\\MinAnimate = 0\nHKCU\\Control Panel\\Desktop\\FontSmoothing = 2",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 3, RegistryValueKind.DWord, 0),
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", RegistryValueKind.String, "1"),
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Desktop", "FontSmoothing", "2", RegistryValueKind.String, "2")
            ]
        },
        new()
        {
            Id = "perf-startup-delay",
            Name = "Remove Startup App Launch Delay",
            Description = "Removes Windows' artificial startup throttling delay so desktop and autostart apps launch immediately after sign-in.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize\\StartupDelayInMSec = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "perf-hags",
            Name = "Enable Hardware-Accelerated GPU Scheduling (HAGS)",
            Description = "Offloads GPU scheduling to dedicated GPU hardware (RTX 20xx+ / RDNA2+ recommended; requires reboot).",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.SystemReboot,
            TechnicalDetails = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers\\HwSchMode = 2",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "perf-fullscreen-opt",
            Name = "Disable Fullscreen Optimizations Globally",
            Description = "Forces legacy/exclusive fullscreen behavior where DWM flip-model causes micro-stutter.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\System\\GameConfigStore\\GameDVR_FSEBehaviorMode = 2\nGameDVR_HonorUserFSEBehaviorMode = 1\nGameDVR_DXGIHonorFSEWindowsCompatible = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord, 0),
                new RegistryAction(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord, 0),
                new RegistryAction(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord, 0)
            ]
        },
        new()
        {
            Id = "perf-power-throttling",
            Name = "Disable CPU Power Throttling",
            Description = "Prevents Windows from throttling background/minimized app threads on desktop PCs (best for plugged-in desktops).",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling\\PowerThrottlingOff = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "perf-disable-mpo",
            Name = "Disable Multi-Plane Overlay (MPO)",
            Description = "Fixes DWM frame-pacing stutter, black flickers, and alt-tab lag in windowed/borderless games on NVIDIA/AMD GPUs (requires reboot).",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.SystemReboot,
            TechnicalDetails = "HKLM\\SOFTWARE\\Microsoft\\Windows\\Dwm\\OverlayTestMode = 5 (DWORD)",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "perf-usb-selective-suspend",
            Name = "Disable USB Selective Suspend",
            Description = "Keeps USB ports continuously powered so gaming mice, keyboards, and USB DACs maintain rock-steady polling latency.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\USB\\DisableSelectiveSuspend = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Services\USB", "DisableSelectiveSuspend", 1, RegistryValueKind.DWord, 0)
            ]
        },
        new()
        {
            Id = "perf-disable-fast-startup",
            Name = "Disable Fast Startup (Hiberboot)",
            Description = "Forces a clean kernel/driver shutdown instead of saving kernel session state, preventing stale uptime and driver bugs.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power\\HiberbootEnabled = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "perf-mmcss-gaming",
            Name = "Optimize MMCSS Gaming & GPU Priority",
            Description = "Raises Windows Multimedia Class Scheduler priority for games (GPU Priority = 8, High Scheduling & SFIO Priority).",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games\\GPU Priority=8, Priority=6, Scheduling Category=High, SFIO Priority=High",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8, RegistryValueKind.DWord, 2),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6, RegistryValueKind.DWord, 2),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Scheduling Category", "High", RegistryValueKind.String, "Medium"),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "SFIO Priority", "High", RegistryValueKind.String, "Normal")
            ]
        },
        new()
        {
            Id = "perf-audio-low-latency",
            Name = "Optimize Audio Priority & Disable Ducking",
            Description = "Sets Windows MMCSS Audio task priority to High and stops Windows from auto-lowering audio volume during voice calls.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Multimedia\\Audio\\UserDuckingPreference = 3\nHKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Audio\\Priority=6, Scheduling Category=High",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Multimedia\Audio", "UserDuckingPreference", 3, RegistryValueKind.DWord, 0),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio", "Priority", 6, RegistryValueKind.DWord, 2),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Audio", "Scheduling Category", "High", RegistryValueKind.String, "Medium")
            ]
        },

        // ======================== 7. UI & EXPLORER ========================
        new()
        {
            Id = "ui-show-extensions",
            Name = "Show File Name Extensions",
            Description = "Always displays full file extensions (e.g., .exe, .pdf, .ps1) in File Explorer for clarity and security.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\HideFileExt = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-show-hidden",
            Name = "Show Hidden Files and Folders",
            Description = "Displays hidden files and folders (such as AppData) inside File Explorer.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\Hidden = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1, RegistryValueKind.DWord, 2)
            ]
        },
        new()
        {
            Id = "ui-launch-this-pc",
            Name = "Open File Explorer to 'This PC'",
            Description = "Changes File Explorer's default landing view from Quick Access / Home to 'This PC' drives overview.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\LaunchTo = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", 1, RegistryValueKind.DWord, 2)
            ]
        },
        new()
        {
            Id = "ui-disable-ads-suggestions",
            Name = "Disable Start, Settings & Lockscreen Ads/Suggestions",
            Description = "Turns off ContentDeliveryManager promotional app suggestions, 'Finish setting up your device' nag, and lockscreen tips.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager (SubscribedContent-338388Enabled, 338389Enabled, 338393Enabled, 353694Enabled, 353696Enabled, SilentInstalledAppsEnabled, SoftLandingEnabled = 0)",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-disable-sticky-keys",
            Name = "Disable Sticky Keys Shift-5x Popup",
            Description = "Prevents Windows from interrupting games when pressing Shift five times.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\Control Panel\\Accessibility\\StickyKeys\\Flags = 506",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String, "510")
            ]
        },

        // ======================== 8. WINDOWS UPDATE ========================
        new()
        {
            Id = "wu-no-auto-reboot",
            Name = "Prevent Automatic Reboot While Logged On",
            Description = "Stops Windows Update from forcibly restarting your PC while you are signed in.",
            Category = TweakCategory.WindowsUpdate,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\\NoAutoRebootWithLoggedOnUsers = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "wu-store-auto-updates",
            Name = "Disable Microsoft Store Auto-Updates",
            Description = "Stops Microsoft Store apps from silently downloading and updating in the background.",
            Category = TweakCategory.WindowsUpdate,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\WindowsStore\\AutoDownload = 2",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "wu-exclude-drivers",
            Name = "Exclude Drivers from Windows Update",
            Description = "Prevents Windows Update from overwriting your GPU/chipset drivers with older generic ones.",
            Category = TweakCategory.WindowsUpdate,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\ExcludeWUDriversInQualityUpdate = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "wu-security-only-defer",
            Name = "Security-Only Policy (Defer Feature 365d / Quality 4d)",
            Description = "Defers major Windows Feature Updates by 365 days and regular Quality Updates by 4 days to avoid buggy day-one patches.",
            Category = TweakCategory.WindowsUpdate,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\DeferFeatureUpdates = 1 (365d), DeferQualityUpdates = 1 (4d)",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "DeferFeatureUpdates", 1, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "DeferFeatureUpdatesPeriodInDays", 365, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "DeferQualityUpdates", 1, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "DeferQualityUpdatesPeriodInDays", 4, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "wu-pause-35days",
            Name = "Pause Windows Updates (35 Days)",
            Description = "Sets Windows Update's pause deadline 35 days into the future.",
            Category = TweakCategory.WindowsUpdate,
            RiskLevel = RiskLevel.Moderate,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings\\PauseUpdatesExpiryTime (UTC + 35 days)",
            Actions = [new PauseWindowsUpdatesAction(35)]
        }
    ];

    public static IReadOnlyList<CleanupTarget> GetSharedCleanupTargets() =>
    [
        new()
        {
            Id = "clean-user-temp",
            Name = "User Temporary Files (%TEMP%)",
            Description = "App installers, scratch files, and leftover temporary folders for the current user.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths = [@"%TEMP%"],
            DefaultSelected = true
        },
        new()
        {
            Id = "clean-win-temp",
            Name = "Windows System Temp (C:\\Windows\\Temp)",
            Description = "System-wide temporary logs and installer scraps.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths = [@"%SystemRoot%\Temp"],
            DefaultSelected = true
        },
        new()
        {
            Id = "clean-prefetch",
            Name = "Windows Prefetch Cache (C:\\Windows\\Prefetch)",
            Description = "Clears old app launch trace files (.pf). Windows automatically rebuilds active ones cleanly.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths = [@"%SystemRoot%\Prefetch"],
            FilePattern = "*.pf",
            DefaultSelected = false
        },
        new()
        {
            Id = "clean-wu-cache",
            Name = "Windows Update Download Cache",
            Description = "Safely pauses wuauserv, clears SoftwareDistribution\\Download, and restarts the service.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.WindowsUpdateDownloadCache,
            Paths = [@"%SystemRoot%\SoftwareDistribution\Download"],
            DefaultSelected = false
        },
        new()
        {
            Id = "clean-delivery-opt",
            Name = "Delivery Optimization Cache",
            Description = "Deletes cached P2P Windows Update chunks.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths = [@"%SystemRoot%\SoftwareDistribution\DeliveryOptimization\Cache"],
            DefaultSelected = true
        },
        new()
        {
            Id = "clean-thumbs",
            Name = "Explorer Thumbnail Cache",
            Description = "Deletes cached thumbcache_*.db files (recreated automatically as you browse folders).",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.ThumbnailCache,
            Paths = [@"%LocalAppData%\Microsoft\Windows\Explorer"],
            FilePattern = "thumbcache_*.db",
            DefaultSelected = true
        },
        new()
        {
            Id = "clean-shaders",
            Name = "DirectX, NVIDIA & AMD Shader Caches",
            Description = "Purges stale compiled GPU shader caches (useful after driver updates or stutter issues).",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.ShaderCaches,
            Paths =
            [
                @"%LocalAppData%\D3DSCache",
                @"%LocalAppData%\NVIDIA\DXCache",
                @"%LocalAppData%\NVIDIA\GLCache",
                @"%LocalAppData%\AMD\DxCache"
            ],
            DefaultSelected = false
        },
        new()
        {
            Id = "clean-wer-dumps",
            Name = "Windows Error Reporting & Crash Dumps",
            Description = "Removes archived crash dumps and WER diagnostic reports.",
            RiskLevel = RiskLevel.Safe,
            Kind = CleanupKind.DirectoryContents,
            Paths =
            [
                @"%LocalAppData%\CrashDumps",
                @"%ProgramData%\Microsoft\Windows\WER\ReportArchive",
                @"%ProgramData%\Microsoft\Windows\WER\ReportQueue"
            ],
            DefaultSelected = true
        },
        new()
        {
            Id = "clean-recycle-bin",
            Name = "Recycle Bin",
            Description = "Permanently empties all items currently sitting in the Windows Recycle Bin.",
            RiskLevel = RiskLevel.Moderate,
            Kind = CleanupKind.RecycleBin,
            Paths = Array.Empty<string>(),
            DefaultSelected = false
        },
        new()
        {
            Id = "clean-win-logs",
            Name = "Windows CBS & DISM Logs",
            Description = "Clears old Windows servicing and DISM log files (skips any log locked by active services).",
            RiskLevel = RiskLevel.Moderate,
            Kind = CleanupKind.DirectoryContents,
            Paths =
            [
                @"%SystemRoot%\Logs\CBS",
                @"%SystemRoot%\Logs\DISM"
            ],
            FilePattern = "*.log",
            DefaultSelected = false
        }
    ];
}
