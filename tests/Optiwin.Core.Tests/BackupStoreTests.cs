using Microsoft.Win32;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;
using Xunit;

namespace Optiwin.Core.Tests;

public class BackupStoreTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"optiwin-bak-test-{Guid.NewGuid():N}");

    [Fact]
    public void SaveAndLoad_RoundTripsAllBackupEntryTypes()
    {
        var paths = new AppDataPaths(_tempRoot);
        var store = new BackupStore(paths);

        var snapshot = new BackupSnapshot
        {
            Id = "snap001",
            OsEdition = WindowsEdition.Windows10,
            OsBuild = 19045,
            AppliedTweakNames = ["Minimize Diagnostic Telemetry Data", "Disable SysMain"],
            Entries =
            [
                new RegistryBackupEntry
                {
                    Hive = RegistryHive.LocalMachine,
                    SubKey = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection",
                    ValueName = "AllowTelemetry",
                    Existed = true,
                    ValueKind = RegistryValueKind.DWord,
                    SerializedData = "1"
                },
                new RegistryBackupEntry
                {
                    Hive = RegistryHive.CurrentUser,
                    SubKey = @"SOFTWARE\Test",
                    ValueName = "MissingBefore",
                    Existed = false,
                    ValueKind = RegistryValueKind.Unknown
                },
                new RegistryKeyBackupEntry
                {
                    Hive = RegistryHive.CurrentUser,
                    SubKey = @"SOFTWARE\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32",
                    Existed = false
                },
                new ServiceBackupEntry
                {
                    ServiceName = "SysMain",
                    OriginalStartType = ServiceStartType.Automatic,
                    WasRunning = true
                },
                new ScheduledTaskBackupEntry
                {
                    TaskPath = @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
                    WasEnabled = true
                },
                new PowerPlanBackupEntry
                {
                    OriginalSchemeGuid = Guid.Parse("381b4222-f694-41f0-9685-ff5bb260df2e")
                },
                new DnsBackupEntry
                {
                    Adapters =
                    [
                        new AdapterDnsBackup
                        {
                            InterfaceName = "Ethernet",
                            WasDhcp = true,
                            DnsServers = ["192.168.1.1"]
                        }
                    ]
                }
            ]
        };

        store.Save(snapshot);
        var loaded = store.LoadById("snap001");

        Assert.NotNull(loaded);
        Assert.Equal(WindowsEdition.Windows10, loaded!.OsEdition);
        Assert.Equal(19045, loaded.OsBuild);
        Assert.Equal(7, loaded.Entries.Count);

        var reg = Assert.IsType<RegistryBackupEntry>(loaded.Entries[0]);
        Assert.Equal(RegistryValueKind.DWord, reg.ValueKind);
        Assert.Equal("1", reg.SerializedData);

        var svc = Assert.IsType<ServiceBackupEntry>(loaded.Entries[3]);
        Assert.Equal(ServiceStartType.Automatic, svc.OriginalStartType);
        Assert.True(svc.WasRunning);

        var dns = Assert.IsType<DnsBackupEntry>(loaded.Entries[6]);
        Assert.Single(dns.Adapters);
        Assert.Equal("Ethernet", dns.Adapters[0].InterfaceName);

        Assert.True(store.DeleteById("snap001"));
        Assert.Empty(store.ListSnapshots());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}
