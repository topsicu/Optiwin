using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class NetworkHelper
{
    public const string OptionKeep = "keep";
    public const string OptionDhcp = "dhcp";
    public const string OptionCloudflare = "cloudflare";
    public const string OptionGoogle = "google";
    public const string OptionQuad9 = "quad9";
    public const string OptionAdGuard = "adguard";

    private static readonly Dictionary<string, (string PrimaryV4, string SecondaryV4, string Label)> DnsPresets = new(StringComparer.OrdinalIgnoreCase)
    {
        [OptionCloudflare] = ("1.1.1.1", "1.0.0.1", "Cloudflare (1.1.1.1)"),
        [OptionGoogle] = ("8.8.8.8", "8.8.4.4", "Google (8.8.8.8)"),
        [OptionQuad9] = ("9.9.9.9", "149.112.112.112", "Quad9 (9.9.9.9)"),
        [OptionAdGuard] = ("94.140.14.14", "94.140.15.15", "AdGuard (94.140.14.14)")
    };

    private readonly AppLogger _logger;

    public NetworkHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public static IReadOnlyList<TweakOptionChoice> GetDnsChoices() => new List<TweakOptionChoice>
    {
        new(OptionCloudflare, "Cloudflare (1.1.1.1 / 1.0.0.1)"),
        new(OptionGoogle, "Google (8.8.8.8 / 8.8.4.4)"),
        new(OptionQuad9, "Quad9 (9.9.9.9 / 149.112.112.112)"),
        new(OptionAdGuard, "AdGuard (94.140.14.14 / 94.140.15.15)"),
        new(OptionDhcp, "Automatic (DHCP / ISP Default)")
    };

    public (bool IsCustomApplied, string DetectedPresetKey) DetectCurrentDnsState()
    {
        try
        {
            var activeDns = GetActiveAdapters()
                .SelectMany(n => n.GetIPProperties().DnsAddresses)
                .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
                .Select(ip => ip.ToString())
                .ToList();

            foreach (var (key, (primary, _, _)) in DnsPresets)
            {
                if (activeDns.Contains(primary, StringComparer.OrdinalIgnoreCase))
                {
                    return (true, key);
                }
            }
        }
        catch
        {
            // Ignore interface read errors
        }

        return (false, OptionCloudflare);
    }

    public async Task ApplyDnsPresetAsync(
        bool enable,
        string? optionKey,
        BackupSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        var adapters = GetActiveAdapters().ToList();
        if (adapters.Count == 0)
        {
            _logger.Warning("Network", "No active physical network adapters found to configure DNS.");
            return;
        }

        if (!snapshot.Entries.OfType<DnsBackupEntry>().Any())
        {
            var backup = new DnsBackupEntry();
            foreach (var adapter in adapters)
            {
                var props = adapter.GetIPProperties().GetIPv4Properties();
                var dnsList = adapter.GetIPProperties().DnsAddresses
                    .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
                    .Select(ip => ip.ToString())
                    .ToList();

                backup.Adapters.Add(new AdapterDnsBackup
                {
                    InterfaceName = adapter.Name,
                    WasDhcp = props?.IsDhcpEnabled ?? true,
                    DnsServers = dnsList
                });
            }
            snapshot.Entries.Add(backup);
        }

        var targetKey = enable ? (optionKey ?? OptionCloudflare) : OptionDhcp;
        if (string.Equals(targetKey, OptionDhcp, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var adapter in adapters)
            {
                await ProcessRunner.RunAsync(
                    "netsh.exe",
                    $"interface ip set dns name=\"{adapter.Name}\" dhcp",
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                _logger.Success("Network", $"Reset DNS on '{adapter.Name}' to DHCP");
            }
            return;
        }

        if (!DnsPresets.TryGetValue(targetKey, out var preset))
        {
            preset = DnsPresets[OptionCloudflare];
        }

        foreach (var adapter in adapters)
        {
            await ProcessRunner.RunAsync(
                "netsh.exe",
                $"interface ip set dns name=\"{adapter.Name}\" static {preset.PrimaryV4}",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            await ProcessRunner.RunAsync(
                "netsh.exe",
                $"interface ip add dns name=\"{adapter.Name}\" {preset.SecondaryV4} index=2",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            _logger.Success("Network", $"Set DNS on '{adapter.Name}' -> {preset.Label}");
        }
    }

    public async Task RestoreDnsAsync(DnsBackupEntry backup, CancellationToken cancellationToken = default)
    {
        foreach (var adapter in backup.Adapters)
        {
            if (adapter.WasDhcp && adapter.DnsServers.Count == 0)
            {
                await ProcessRunner.RunAsync(
                    "netsh.exe",
                    $"interface ip set dns name=\"{adapter.InterfaceName}\" dhcp",
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                _logger.Success("Restore", $"Restored DNS on '{adapter.InterfaceName}' -> DHCP");
            }
            else if (adapter.DnsServers.Count > 0)
            {
                await ProcessRunner.RunAsync(
                    "netsh.exe",
                    $"interface ip set dns name=\"{adapter.InterfaceName}\" static {adapter.DnsServers[0]}",
                    cancellationToken: cancellationToken).ConfigureAwait(false);

                for (var i = 1; i < adapter.DnsServers.Count; i++)
                {
                    await ProcessRunner.RunAsync(
                        "netsh.exe",
                        $"interface ip add dns name=\"{adapter.InterfaceName}\" {adapter.DnsServers[i]} index={i + 1}",
                        cancellationToken: cancellationToken).ConfigureAwait(false);
                }

                _logger.Success("Restore", $"Restored DNS on '{adapter.InterfaceName}'");
            }
        }
    }

    public bool IsNagleDisabled()
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            var ids = GetActiveAdapterIds();
            if (ids.Count == 0)
            {
                return false;
            }

            foreach (var id in ids)
            {
                using var nicKey = baseKey.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{id}", writable: false);
                var ack = nicKey?.GetValue("TcpAckFrequency");
                var noDelay = nicKey?.GetValue("TCPNoDelay");
                if (ack is int a && a == 1 && noDelay is int n && n == 1)
                {
                    return true;
                }
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    public void ApplyNagle(bool disableNagle, BackupSnapshot snapshot, RegistryHelper registry)
    {
        var ids = GetActiveAdapterIds();
        if (ids.Count == 0)
        {
            _logger.Warning("Network", "No active adapter GUIDs found for Nagle configuration.");
            return;
        }

        foreach (var id in ids)
        {
            var subKey = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{id}";
            var ackAction = new RegistryAction(
                RegistryHive.LocalMachine,
                subKey,
                "TcpAckFrequency",
                1,
                RegistryValueKind.DWord,
                DeleteOnDisable: true);
            var noDelayAction = new RegistryAction(
                RegistryHive.LocalMachine,
                subKey,
                "TCPNoDelay",
                1,
                RegistryValueKind.DWord,
                DeleteOnDisable: true);

            registry.Apply(ackAction, disableNagle, snapshot);
            registry.Apply(noDelayAction, disableNagle, snapshot);
        }
    }

    private static IEnumerable<NetworkInterface> GetActiveAdapters()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic =>
                nic.OperationalStatus == OperationalStatus.Up &&
                nic.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.GigabitEthernet);
    }

    private static List<string> GetActiveAdapterIds()
    {
        return GetActiveAdapters()
            .Select(n => n.Id)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
