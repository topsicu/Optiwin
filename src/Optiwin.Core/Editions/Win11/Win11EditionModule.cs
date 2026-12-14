using Microsoft.Win32;
using Optiwin.Core.Models;

namespace Optiwin.Core.Editions.Win11;

public sealed class Win11EditionModule : IWindowsEditionModule
{
    public WindowsEdition Edition => WindowsEdition.Windows11;
    public string EditionDisplayName => "Windows 11 Edition";

    public IReadOnlyList<TweakDefinition> GetTweaks()
    {
        var list = new List<TweakDefinition>(SharedTweaksCatalog.GetSharedTweaks());
        list.AddRange(GetWin11SpecificTweaks());
        return list;
    }

    public IReadOnlyList<CleanupTarget> GetCleanupTargets() =>
        SharedTweaksCatalog.GetSharedCleanupTargets();

    public IReadOnlyList<PresetProfile> GetBuiltInPresets() =>
    [
        new()
        {
            Id = "win11-safe",
            Name = "Safe Recommended",
            Description = "Privacy essentials, telemetry tasks/services, Copilot/Search Highlights off, classic Win11 polish, Game Mode ON, Game DVR OFF.",
            TargetEdition = WindowsEdition.Windows11,
            TweakStates = new(StringComparer.OrdinalIgnoreCase)
            {
                ["priv-diagnostic-telemetry"] = true,
                ["priv-advertising-id"] = true,
                ["priv-tailored-experiences"] = true,
                ["priv-activity-history"] = true,
                ["priv-bing-start-search"] = true,
                ["priv-telemetry-tasks"] = true,
                ["priv-win11-copilot"] = true,
                ["priv-win11-search-highlights"] = true,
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
                ["ui-win11-widgets"] = true,
                ["ui-win11-chat-button"] = true,
                ["ui-win11-start-ads"] = true,
                ["wu-no-auto-reboot"] = true
            }
        },
        new()
        {
            Id = "win11-gaming",
            Name = "Gaming / Low Latency",
            Description = "Safe preset + Ultimate Performance plan, HAGS, Mouse Accel OFF, Nagle OFF, Network Throttling OFF, SysMain OFF.",
            TargetEdition = WindowsEdition.Windows11,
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
                ["perf-win11-background-apps"] = true,
                ["ui-disable-ads-suggestions"] = true,
                ["ui-disable-sticky-keys"] = true,
                ["ui-win11-widgets"] = true,
                ["wu-no-auto-reboot"] = true
            }
        },
        new()
        {
            Id = "win11-privacy",
            Name = "Max Privacy & Debloat",
            Description = "Full Win11 telemetry lockdown, Copilot & Recall AI off, location off, Win11 bloatware removal, and WU driver blocks.",
            TargetEdition = WindowsEdition.Windows11,
            TweakStates = new(StringComparer.OrdinalIgnoreCase)
            {
                ["bloat-bing-suite"] = true,
                ["bloat-solitaire"] = true,
                ["bloat-help-tips-feedback"] = true,
                ["bloat-maps"] = true,
                ["bloat-win11-clipchamp"] = true,
                ["bloat-win11-copilot-bing"] = true,
                ["bloat-win11-teams-outlook"] = true,
                ["bloat-win11-devhome-todo"] = true,
                ["priv-diagnostic-telemetry"] = true,
                ["priv-advertising-id"] = true,
                ["priv-tailored-experiences"] = true,
                ["priv-activity-history"] = true,
                ["priv-bing-start-search"] = true,
                ["priv-location-tracking"] = true,
                ["priv-telemetry-tasks"] = true,
                ["priv-win11-copilot"] = true,
                ["priv-win11-recall"] = true,
                ["priv-win11-search-highlights"] = true,
                ["svc-diagtrack"] = true,
                ["svc-legacy-bloat"] = true,
                ["svc-diagnostics"] = true,
                ["net-delivery-optimization"] = true,
                ["perf-win11-background-apps"] = true,
                ["ui-disable-ads-suggestions"] = true,
                ["ui-win11-widgets"] = true,
                ["ui-win11-chat-button"] = true,
                ["ui-win11-copilot-button"] = true,
                ["ui-win11-start-ads"] = true,
                ["wu-no-auto-reboot"] = true,
                ["wu-exclude-drivers"] = true,
                ["wu-store-auto-updates"] = true
            }
        }
    ];

    private static IReadOnlyList<TweakDefinition> GetWin11SpecificTweaks() =>
    [
        // Win11 Bloatware
        new()
        {
            Id = "bloat-win11-clipchamp",
            Name = "Remove Clipchamp Video Editor (Win11)",
            Description = "Uninstalls the bundled Clipchamp UWP web-wrapper app.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Clipchamp.Clipchamp",
            Actions = [new AppxRemovalAction("Clipchamp.Clipchamp", "Clipchamp")]
        },
        new()
        {
            Id = "bloat-win11-copilot-bing",
            Name = "Remove Copilot & Bing Search Apps (Win11)",
            Description = "Uninstalls the Microsoft Copilot and Bing Search Store packages on Windows 11.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.Copilot, Microsoft.BingSearch",
            Actions =
            [
                new AppxRemovalAction("Microsoft.Copilot", "Microsoft Copilot"),
                new AppxRemovalAction("Microsoft.BingSearch", "Bing Search")
            ]
        },
        new()
        {
            Id = "bloat-win11-teams-outlook",
            Name = "Remove Consumer Teams, New Outlook & Quick Assist (Win11)",
            Description = "Uninstalls personal Microsoft Teams/MSTeams, New Outlook for Windows, and Quick Assist.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: MicrosoftTeams, MSTeams, Microsoft.OutlookForWindows, MicrosoftCorporationII.QuickAssist",
            Actions =
            [
                new AppxRemovalAction("MicrosoftTeams", "Microsoft Teams (Consumer)"),
                new AppxRemovalAction("MSTeams", "Microsoft Teams"),
                new AppxRemovalAction("Microsoft.OutlookForWindows", "New Outlook"),
                new AppxRemovalAction("MicrosoftCorporationII.QuickAssist", "Quick Assist")
            ]
        },
        new()
        {
            Id = "bloat-win11-devhome-todo",
            Name = "Remove Dev Home & Microsoft To Do (Win11)",
            Description = "Uninstalls Windows 11 Dev Home and Microsoft To Do bundled apps.",
            Category = TweakCategory.Bloatware,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.ReinstallViaStore,
            TechnicalDetails = "Appx removal: Microsoft.Windows.DevHome, Microsoft.Todos",
            Actions =
            [
                new AppxRemovalAction("Microsoft.Windows.DevHome", "Dev Home"),
                new AppxRemovalAction("Microsoft.Todos", "Microsoft To Do")
            ]
        },

        // Win11 Privacy
        new()
        {
            Id = "priv-win11-copilot",
            Name = "Disable Windows Copilot Policy (Win11)",
            Description = "Disables Windows 11 Copilot AI integration via Group Policy.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsCopilot\\TurnOffWindowsCopilot = 1\nHKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsCopilot\\TurnOffWindowsCopilot = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "priv-win11-recall",
            Name = "Disable Windows Recall AI Snapshots (Win11)",
            Description = "Blocks Windows 11 Recall screen snapshot indexing via policy.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKCU\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsAI\\DisableAIDataAnalysis = 1\nHKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsAI\\DisableAIDataAnalysis = 1",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1, RegistryValueKind.DWord, DeleteOnDisable: true),
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },
        new()
        {
            Id = "priv-win11-search-highlights",
            Name = "Disable Search Highlights & Dynamic Content (Win11)",
            Description = "Removes daily promotional doodles/trends from the Windows 11 Search box.",
            Category = TweakCategory.Privacy,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SearchSettings\\IsDynamicSearchBoxEnabled = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 0, RegistryValueKind.DWord, 1)
            ]
        },

        // Win11 Performance
        new()
        {
            Id = "perf-win11-background-apps",
            Name = "Disable UWP Background Apps Policy (Win11)",
            Description = "Prevents Store/UWP apps from running background tasks on Windows 11.",
            Category = TweakCategory.Performance,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            TechnicalDetails = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy\\LetAppsRunInBackground = 2",
            Actions =
            [
                new RegistryAction(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2, RegistryValueKind.DWord, DeleteOnDisable: true)
            ]
        },

        // Win11 UI & Explorer
        new()
        {
            Id = "ui-win11-classic-context",
            Name = "Restore Classic Right-Click Context Menu (Win11)",
            Description = "Restores the full Windows 10-style Explorer right-click menu without needing 'Show more options'.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32 (Default = empty)",
            Actions =
            [
                new RegistryKeyPresenceAction(RegistryHive.CurrentUser, @"SOFTWARE\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", string.Empty)
            ]
        },
        new()
        {
            Id = "ui-win11-taskbar-left",
            Name = "Left-Align Taskbar Icons (Win11)",
            Description = "Moves the Windows 11 Start button and taskbar icons to the classic bottom-left position.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\TaskbarAl = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-win11-widgets",
            Name = "Hide Taskbar Widgets Button (Win11)",
            Description = "Removes the MSN Widgets board button from the Windows 11 taskbar.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\TaskbarDa = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-win11-chat-button",
            Name = "Hide Taskbar Chat / Teams Button (Win11)",
            Description = "Hides the built-in Chat icon from the Windows 11 taskbar.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\TaskbarMn = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-win11-copilot-button",
            Name = "Hide Taskbar Copilot Button (Win11)",
            Description = "Hides the Copilot button from the Windows 11 taskbar.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\ShowCopilotButton = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0, RegistryValueKind.DWord, 1)
            ]
        },
        new()
        {
            Id = "ui-win11-start-ads",
            Name = "Disable Start Menu Recommended Ads & Account Notifications (Win11)",
            Description = "Hides promotional tips, shortcuts, and Microsoft account nagging badges in the Win11 Start Menu.",
            Category = TweakCategory.UiExplorer,
            RiskLevel = RiskLevel.Safe,
            Reversibility = Reversibility.FullBackup,
            RestartRequirement = RestartRequirement.ExplorerRestart,
            TechnicalDetails = "HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\Start_AccountNotifications = 0\nStart_IrisRecommendations = 0",
            Actions =
            [
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_AccountNotifications", 0, RegistryValueKind.DWord, 1),
                new RegistryAction(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0, RegistryValueKind.DWord, 1)
            ]
        }
    ];
}
