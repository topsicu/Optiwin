using Microsoft.Win32;
using Optiwin.Core.Models;

namespace Optiwin.Core.Editions.Win10;

public sealed class Win10EditionModule : IWindowsEditionModule
{
    public WindowsEdition Edition => WindowsEdition.Windows10;
    public string EditionDisplayName => "Windows 10 Edition";

    public IReadOnlyList<TweakDefinition> GetTweaks()
    {
        var list = new List<TweakDefinition>(SharedTweaksCatalog.GetSharedTweaks());
        list.AddRange(GetWin10SpecificTweaks());
        return list;
    }

    public IReadOnlyList<CleanupTarget> GetCleanupTargets() =>
        SharedTweaksCatalog.GetSharedCleanupTargets();

    public IReadOnlyList<PresetProfile> GetBuiltInPresets() =>
    [
        new()
        {
            Id = "win10-safe",
            Name = "Safe Recommended",
            Description = "Privacy essentials, telemetry tasks/services, local Start search, UI polish, Game Mode ON, Game DVR OFF, and P2P updates OFF.",
            TargetEdition = WindowsEdition.Windows10,
            TweakStates = new(StringComparer.OrdinalIgnoreCase)
            {
                ["priv-diagnostic-telemetry"] = true,
                ["priv-advertising-id"] = true,
                ["priv-tailored-experiences"] = true,
                ["priv-activity-history"] = true,
                ["priv-bing-start-search"] = true,
                ["priv-telemetry-tasks"] = true,
                ["priv-win10-cortana"] = true,
                ["priv-win10-timeline"] = true,
                ["svc-diagtrack"] = true,
                ["svc-legacy-bloat"] = true,
                ["svc-diagnostics"] = true,
                ["net-delivery-optimization"] = true,
                ["perf-game-mode"] = true,
                ["perf-disable-gamedvr"] = true,
                ["ui-show-extensions"] = true,
                ["ui-launch-this-pc"] = true,
                ["ui-disable-ads-suggestions"] = true,
                ["ui-disable-sticky-keys"] = true,
                ["ui-win10-news-interests"] = true,
                ["ui-win10-meet-now"] = true,
                ["wu-no-auto-reboot"] = true
            }
        },
        new()
        {
            Id = "win10-gaming",
            Name = "Gaming / Low Latency",
            Description = "Safe preset + Ultimate Performance plan, HAGS, Mouse Accel OFF, Nagle OFF, Network Throttling OFF, SysMain OFF, and Background Apps OFF.",
            TargetEdition = WindowsEdition.Windows10,
            TweakStates = new(StringComparer.OrdinalIgnoreCase)
            {
                ["priv-diagnostic-telemetry"] = true,
                ["priv-advertising-id"] = true,
                ["priv-tailored-experiences"] = true,
                ["priv-bing-start-search"] = true,
                ["priv-telemetry-tasks"] = true,
                ["svc-diagtrack"] = true,
                ["svc-legacy-bloat"] = true,
                ["svc-sysmain"] = true,
                ["net-delivery-optimization"] = true,
                ["net-throttling-index"] = true,
                ["net-tcp-autotuning"] = true,
                ["net-disable-nagle"] = true,
                ["perf-ultimate-power"] = true,
                ["perf-game-mode"] = true,
                ["perf-disable-gamedvr"] = true,
                ["perf-mouse-accel"] = true,
                ["perf-visual-effects"] = true,
                ["perf-startup-delay"] = true,
                ["perf-hags"] = true,
                ["perf-power-throttling"] = true,
                ["perf-disable-mpo"] = true,
                ["perf-usb-selective-suspend"] = true,
                ["perf-mmcss-gaming"] = true,
                ["perf-audio-low-latency"] = true,
                ["perf-win10-background-apps"] = true,
                ["ui-disable-ads-suggestions"] = true,
                ["ui-disable-sticky-keys"] = true,
                ["ui-win10-news-interests"] = true,
                ["wu-no-auto-reboot"] = true
            }
        },
        new()
        {
            Id = "win10-privacy",
            Name = "Max Privacy & Debloat",
            Description = "Full Win10 telemetry lockdown, location off, Cortana/Timeline off, non-essential UWP bloatware removal, and WU driver blocks.",
            TargetEdition = WindowsEdition.Windows10,
            TweakStates = new(StringComparer.OrdinalIgnoreCase)
            {
                ["bloat-bing-suite"] = true,
                ["bloat-solitaire"] = true,
                ["bloat-help-tips-feedback"] = true,
                ["bloat-maps"] = true,
                ["bloat-win10-cortana"] = true,
                ["bloat-win10-people-skype"] = true,
                ["bloat-win10-mixed-reality-3d"] = true,
                ["priv-diagnostic-telemetry"] = true,
                ["priv-advertising-id"] = true,
                ["priv-tailored-experiences"] = true,
                ["priv-activity-history"] = true,
                ["priv-bing-start-search"] = true,
                ["priv-location-tracking"] = true,
                ["priv-telemetry-tasks"] = true,
                ["priv-win10-cortana"] = true,
                ["priv-win10-timeline"] = true,
                ["svc-diagtrack"] = true,
                ["svc-legacy-bloat"] = true,
                ["svc-diagnostics"] = true,
                ["net-delivery-optimization"] = true,
                ["perf-win10-background-apps"] = true,
                ["ui-disable-ads-suggestions"] = true,
                ["ui-win10-news-interests"] = true,
                ["ui-win10-meet-now"] = true,
                ["ui-win10-cortana-btn"] = true,
                ["wu-no-auto-reboot"] = true,
                ["wu-exclude-drivers"] = true,
                ["wu-store-auto-updates"] = true
            }
        }
    ];

    private static IReadOnlyList<TweakDefinition> GetWin10SpecificTweaks() =>
    [
        // Win10 Bloatware
        new()
        {
            Id = "bloat-win10-cortana",
            Name = "Remove Cortana App (Win10)",
            Description = "Uninstalls the standalone Windows 10 Cortana UWP package.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.549981C3F5F10 (Cortana)",
            Actions = [new AppxRemovalAction("Microsoft.549981C3F5F10", "Cortana")]
        },
        new()
        {
            Id = "bloat-win10-people-skype",
            Name = "Remove People & Skype Apps (Win10)",
            Description = "Uninstalls Windows 10 People bar integration and preinstalled Skype Store app.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.People, Microsoft.SkypeApp",
            Actions =
            [
                new AppxRemovalAction("Microsoft.People", "Microsoft People"),
                new AppxRemovalAction("Microsoft.SkypeApp", "Skype")
            ]
        },
        new()
        {
            Id = "bloat-win10-mixed-reality-3d",
            Name = "Remove Mixed Reality Portal, 3D Viewer & Paint 3D (Win10)",
            Description = "Removes Windows 10 3D and Mixed Reality bundled UWP apps.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.MixedReality.Portal, Microsoft.Microsoft3DViewer, Microsoft.MSPaint, Microsoft.Print3D",
            Actions =
            [
                new AppxRemovalAction("Microsoft.MixedReality.Portal", "Mixed Reality Portal"),
                new AppxRemovalAction("Microsoft.Microsoft3DViewer", "3D Viewer"),
                new AppxRemovalAction("Microsoft.MSPaint", "Paint 3D"),
                new AppxRemovalAction("Microsoft.Print3D", "Print 3D")
            ]
        },
        new()
        {
            Id = "bloat-win10-mail-groove",
            Name = "Remove Mail/Calendar & Groove Music (Win10)",
            Description = "Uninstalls legacy Windows 10 Mail & Calendar and Groove Music apps.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: microsoft.windowscommunicationsapps, Microsoft.ZuneMusic, Microsoft.ZuneVideo",
            Actions =
            [
                new AppxRemovalAction("microsoft.windowscommunicationsapps", "Mail and Calendar"),
                new AppxRemovalAction("Microsoft.ZuneMusic", "Groove Music"),
                new AppxRemovalAction("Microsoft.ZuneVideo", "Movies & TV")
            ]
        },

        // Win10 Privacy
        new()
        {
            Id = "priv-win10-cortana",
            Name = "Disable Cortana Assistant Policy (Win10)",
            Description = "Disables Cortana background listening, indexing, and search integration via Group Policy key.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search\\AllowCortana = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "priv-win10-timeline",
            Name = "Disable Windows 10 Timeline",
            Description = "Disables Task View Timeline history tracking on Windows 10.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System\\EnableTimeline = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableTimeline", 0, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },

        // Win10 Performance
        new()
        {
            Id = "perf-win10-background-apps",
            Name = "Disable UWP Background Apps (Win10)",
            Description = "Stops Windows 10 Store apps from running silently in the background via GlobalUserDisabled.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications\\GlobalUserDisabled = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, RegistryValueKind.DWord, 0)
            ]
        },

        // Win10 UI & Explorer
        new()
        {
            Id = "ui-win10-news-interests",
            Name = "Disable Taskbar News & Interests Widget (Win10)",
            Description = "Removes the Windows 10 weather/news feed widget from the taskbar.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Feeds\\ShellFeedsTaskbarViewMode = 2",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Feeds", "ShellFeedsTaskbarViewMode", 2, RegistryValueKind.DWord, 0)
            ]
        },
        new()
        {
            Id = "ui-win10-meet-now",
            Name = "Hide 'Meet Now' Icon on Taskbar (Win10)",
            Description = "Removes the Skype Meet Now camera button from the Windows 10 system tray.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer\\HideSCAMeetNow = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "HideSCAMeetNow", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "ui-win10-cortana-btn",
            Name = "Hide Cortana Button on Taskbar (Win10)",
            Description = "Hides the Cortana circle icon from the Windows 10 taskbar.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\ShowCortanaButton = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCortanaButton", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-win10-task-view",
            Name = "Hide Task View Button on Taskbar (Win10)",
            Description = "Removes the Task View icon from the Windows 10 taskbar for a cleaner layout.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\ShowTaskViewButton = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowTaskViewButton", 0, RegistryValueKind.DWord, 1)
            ]
        }
    ];
}
