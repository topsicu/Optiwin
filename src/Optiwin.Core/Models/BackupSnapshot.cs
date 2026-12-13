using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace Optiwin.Core.Models;

public sealed class BackupSnapshot
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public WindowsEdition OsEdition { get; set; }
    public int OsBuild { get; set; }
    public string? RestorePointName { get; set; }
    public List<string> AppliedTweakNames { get; set; } = new();
    public List<BackupEntry> Entries { get; set; } = new();
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(RegistryBackupEntry), "registry")]
[JsonDerivedType(typeof(RegistryKeyBackupEntry), "registryKey")]
[JsonDerivedType(typeof(ServiceBackupEntry), "service")]
[JsonDerivedType(typeof(ScheduledTaskBackupEntry), "task")]
[JsonDerivedType(typeof(PowerPlanBackupEntry), "powerPlan")]
[JsonDerivedType(typeof(DnsBackupEntry), "dns")]
public abstract class BackupEntry
{
    public abstract string Summary { get; }
}

public sealed class RegistryBackupEntry : BackupEntry
{
    public RegistryHive Hive { get; set; }
    public string SubKey { get; set; } = string.Empty;
    public string ValueName { get; set; } = string.Empty;
    public bool Existed { get; set; }
    public RegistryValueKind ValueKind { get; set; }
    public string? SerializedData { get; set; }
    public List<string>? MultiStringData { get; set; }

    [JsonIgnore]
    public override string Summary =>
        $"{Hive}\\{SubKey}\\{ValueName} -> {(Existed ? $"{ValueKind}: {SerializedData ?? string.Join(", ", MultiStringData ?? [])}" : "<Did not exist>")}";
}

public sealed class RegistryKeyBackupEntry : BackupEntry
{
    public RegistryHive Hive { get; set; }
    public string SubKey { get; set; } = string.Empty;
    public bool Existed { get; set; }
    public string? OriginalDefaultValue { get; set; }

    [JsonIgnore]
    public override string Summary =>
        $"{Hive}\\{SubKey} (Key existed: {Existed})";
}

public sealed class ServiceBackupEntry : BackupEntry
{
    public string ServiceName { get; set; } = string.Empty;
    public ServiceStartType OriginalStartType { get; set; }
    public bool WasRunning { get; set; }

    [JsonIgnore]
    public override string Summary =>
        $"Service '{ServiceName}': StartType={OriginalStartType}, WasRunning={WasRunning}";
}

public sealed class ScheduledTaskBackupEntry : BackupEntry
{
    public string TaskPath { get; set; } = string.Empty;
    public bool WasEnabled { get; set; }

    [JsonIgnore]
    public override string Summary =>
        $"Task '{TaskPath}': Enabled={WasEnabled}";
}

public sealed class PowerPlanBackupEntry : BackupEntry
{
    public Guid OriginalSchemeGuid { get; set; }

    [JsonIgnore]
    public override string Summary =>
        $"Active Power Plan: {OriginalSchemeGuid}";
}

public sealed class DnsBackupEntry : BackupEntry
{
    public List<AdapterDnsBackup> Adapters { get; set; } = new();

    [JsonIgnore]
    public override string Summary =>
        $"DNS configuration for {Adapters.Count} adapter(s)";
}

public sealed class AdapterDnsBackup
{
    public string InterfaceName { get; set; } = string.Empty;
    public bool WasDhcp { get; set; }
    public List<string> DnsServers { get; set; } = new();
}
