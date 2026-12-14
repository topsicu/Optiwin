namespace Optiwin.Core.Software;

public static class SoftwareCatalog
{
    public static IReadOnlyList<SoftwareAppDefinition> GetAll() =>
    [
        // Browsers
        new("Brave.Brave", "Brave Browser", "Fast Chromium browser with built-in ad & tracker blocking.", SoftwareCategory.Browsers, "browser privacy"),
        new("Google.Chrome", "Google Chrome", "Popular Chromium browser with Google ecosystem sync.", SoftwareCategory.Browsers, "browser"),
        new("Mozilla.Firefox", "Mozilla Firefox", "Open-source privacy-focused browser using the Gecko engine.", SoftwareCategory.Browsers, "browser privacy"),
        new("Vivaldi.Vivaldi", "Vivaldi", "Highly customizable power-user browser with vertical tabs.", SoftwareCategory.Browsers, "browser"),
        new("Zen-Team.Zen-Browser", "Zen Browser", "Minimalist, privacy-first Firefox-based browser.", SoftwareCategory.Browsers, "browser privacy"),
        new("Opera.OperaGX", "Opera GX", "Gaming browser with CPU, RAM, and network limiters.", SoftwareCategory.Browsers, "browser gaming"),
        new("TorProject.TorBrowser", "Tor Browser", "Anonymous browsing routed over the Tor network.", SoftwareCategory.Browsers, "browser privacy"),

        // Gaming
        new("Valve.Steam", "Steam", "Primary PC gaming storefront, library, and Proton/overlay hub.", SoftwareCategory.Gaming, "games"),
        new("EpicGames.EpicGamesLauncher", "Epic Games Launcher", "Epic Games Store client and Unreal Engine hub.", SoftwareCategory.Gaming, "games"),
        new("Discord.Discord", "Discord", "Low-latency voice, chat, and screen-sharing for gamers.", SoftwareCategory.Gaming, "voice chat"),
        new("ElectronicArts.EADesktop", "EA App", "Electronic Arts PC games launcher.", SoftwareCategory.Gaming, "games"),
        new("Ubisoft.Connect", "Ubisoft Connect", "Ubisoft PC games client.", SoftwareCategory.Gaming, "games"),
        new("GOG.Galaxy", "GOG Galaxy", "DRM-free storefront and unified multi-platform game launcher.", SoftwareCategory.Gaming, "games"),
        new("Blizzard.BattleNet", "Battle.net", "Blizzard & Activision PC launcher.", SoftwareCategory.Gaming, "games"),
        new("Guru3D.Afterburner", "MSI Afterburner", "GPU overclocking, fan curves, and RivaTuner FPS overlay.", SoftwareCategory.Gaming, "gpu fps overlay"),
        new("Playnite.Playnite", "Playnite", "Lightweight open-source unified game library manager.", SoftwareCategory.Gaming, "games launcher"),
        new("OBSProject.OBSStudio", "OBS Studio", "High-performance recording and live streaming studio.", SoftwareCategory.Gaming, "record stream"),

        // Communication
        new("Telegram.TelegramDesktop", "Telegram Desktop", "Fast, lightweight encrypted desktop messenger.", SoftwareCategory.Communication, "chat"),
        new("Spotify.Spotify", "Spotify", "Music streaming desktop client.", SoftwareCategory.Communication, "music"),
        new("OpenWhisperSystems.Signal", "Signal", "End-to-end encrypted private messaging.", SoftwareCategory.Communication, "chat privacy"),
        new("Zoom.Zoom", "Zoom Workplace", "Video conferencing and screen sharing.", SoftwareCategory.Communication, "video"),
        new("SlackTechnologies.Slack", "Slack", "Team messaging and workspace collaboration.", SoftwareCategory.Communication, "chat work"),
        new("TeamSpeakSystems.TeamSpeakClient", "TeamSpeak 3", "Ultra-low-latency voice server client.", SoftwareCategory.Communication, "voice gaming"),

        // Media & Creative
        new("VideoLAN.VLC", "VLC Media Player", "Plays virtually every video and audio format with zero extra codecs.", SoftwareCategory.Media, "video player"),
        new("ShareX.ShareX", "ShareX", "Lightweight screenshot, GIF/video capture, and workflow tool.", SoftwareCategory.Media, "screenshot"),
        new("GIMP.GIMP", "GIMP", "Free open-source raster image editor.", SoftwareCategory.Media, "image editor"),
        new("Audacity.Audacity", "Audacity", "Open-source multi-track audio recorder and editor.", SoftwareCategory.Media, "audio"),
        new("dotPDN.PaintDotNet", "Paint.NET", "Fast, clean Windows image and photo editor.", SoftwareCategory.Media, "image editor"),
        new("BlenderFoundation.Blender", "Blender", "Open-source 3D modeling, rendering, and animation suite.", SoftwareCategory.Media, "3d"),
        new("HandBrake.HandBrake", "HandBrake", "Open-source hardware-accelerated video transcoder.", SoftwareCategory.Media, "video encode"),
        new("PeterPawlowski.foobar2000", "foobar2000", "Ultra-lightweight audiophile music player.", SoftwareCategory.Media, "audio music"),
        new("CodecGuide.K-LiteCodecPack.Standard", "K-Lite Codec Pack", "DirectShow filters and Media Player Classic bundle.", SoftwareCategory.Media, "codec"),

        // Utilities
        new("7zip.7zip", "7-Zip", "Fast open-source archive manager with high compression.", SoftwareCategory.Utilities, "archive zip"),
        new("M2Team.NanaZip", "NanaZip", "Modern Windows 11-ready 7-Zip fork with Explorer context menu.", SoftwareCategory.Utilities, "archive zip"),
        new("Notepad++.Notepad++", "Notepad++", "Lightweight, instant-launch code and text editor.", SoftwareCategory.Utilities, "editor"),
        new("voidtools.Everything", "Everything Search", "Instantaneous NTFS filename search across all drives.", SoftwareCategory.Utilities, "search"),
        new("Microsoft.PowerToys", "Microsoft PowerToys", "Official Windows power-user toolkit (FancyZones, Run, ColorPicker).", SoftwareCategory.Utilities, "microsoft"),
        new("AntibodySoftware.WizTree", "WizTree", "Ultra-fast disk space analyzer reading the NTFS MFT.", SoftwareCategory.Utilities, "disk storage"),
        new("CrystalDewWorld.CrystalDiskInfo", "CrystalDiskInfo", "SSD/HDD S.M.A.R.T. health and temperature monitor.", SoftwareCategory.Utilities, "ssd disk smart"),
        new("REALiX.HWiNFO", "HWiNFO64", "Comprehensive hardware sensor, temp, and clock diagnostics.", SoftwareCategory.Utilities, "sensors temp"),
        new("CPUID.CPU-Z", "CPU-Z", "Compact CPU, motherboard, and memory clock profiler.", SoftwareCategory.Utilities, "cpu hardware"),
        new("TechPowerUp.GPU-Z", "GPU-Z", "Lightweight graphics card telemetry and BIOS viewer.", SoftwareCategory.Utilities, "gpu hardware"),
        new("Rufus.Rufus", "Rufus", "Fast bootable USB drive creator for Windows and Linux ISOs.", SoftwareCategory.Utilities, "usb iso"),
        new("Bitwarden.Bitwarden", "Bitwarden", "Open-source cross-platform password manager.", SoftwareCategory.Utilities, "security password"),
        new("qBittorrent.qBittorrent", "qBittorrent", "Clean, ad-free open-source BitTorrent client.", SoftwareCategory.Utilities, "torrent"),
        new("AutoHotkey.AutoHotkey", "AutoHotkey", "Lightweight Windows scripting and hotkey automation.", SoftwareCategory.Utilities, "automation"),

        // Dev & Runtimes
        new("Microsoft.VCRedist.2015+.x64", "VC++ 2015–2022 Redist (x64)", "Essential C++ runtime required by most PC games and native apps.", SoftwareCategory.DevRuntimes, "runtime gaming"),
        new("Microsoft.VCRedist.2015+.x86", "VC++ 2015–2022 Redist (x86)", "32-bit C++ runtime required by older games and launchers.", SoftwareCategory.DevRuntimes, "runtime gaming"),
        new("Microsoft.DotNet.DesktopRuntime.8", ".NET 8 Desktop Runtime", "Shared runtime for modern WPF & WinForms desktop apps.", SoftwareCategory.DevRuntimes, "dotnet runtime"),
        new("Microsoft.DirectX", "DirectX End-User Runtime", "Legacy DirectX 9/10/11 components needed by classic PC games.", SoftwareCategory.DevRuntimes, "directx gaming"),
        new("Git.Git", "Git for Windows", "Distributed version control CLI and Git Bash.", SoftwareCategory.DevRuntimes, "dev git"),
        new("Microsoft.VisualStudioCode", "Visual Studio Code", "Extensible lightweight code editor.", SoftwareCategory.DevRuntimes, "dev ide"),
        new("Microsoft.WindowsTerminal", "Windows Terminal", "Modern GPU-accelerated tabbed terminal for PowerShell & CMD.", SoftwareCategory.DevRuntimes, "terminal"),
        new("Python.Python.3.12", "Python 3.12", "Python 3.12 interpreter and pip package manager.", SoftwareCategory.DevRuntimes, "dev python"),
        new("OpenJS.NodeJS.LTS", "Node.js LTS", "Long-term support JavaScript runtime and npm.", SoftwareCategory.DevRuntimes, "dev node")
    ];
}
