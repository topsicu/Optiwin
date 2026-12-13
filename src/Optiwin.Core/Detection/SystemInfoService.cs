using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;
using Optiwin.Core.Models;

namespace Optiwin.Core.Detection;

public sealed class SystemInfoService
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    public static bool IsCurrentProcessElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public SystemSnapshotInfo GetSnapshot(string[]? args = null)
    {
        var (edition, buildNumber, displayVersion, productName) = OsVersionDetector.DetectHost(args);
        var cpuName = ReadCpuName();
        var (totalRamGb, availRamGb) = ReadMemoryGb();

        return new SystemSnapshotInfo
        {
            Edition = edition,
            EditionDisplayName = edition == WindowsEdition.Windows11
                ? "Windows 11 Edition"
                : "Windows 10 Edition",
            BuildNumber = buildNumber,
            DisplayVersion = displayVersion,
            ProductName = productName,
            CpuName = cpuName,
            TotalRamGb = totalRamGb,
            AvailableRamGb = availRamGb,
            IsElevated = IsCurrentProcessElevated()
        };
    }

    private static string ReadCpuName()
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            var name = key?.GetValue("ProcessorNameString")?.ToString()?.Trim();
            return string.IsNullOrWhiteSpace(name) ? "Unknown CPU" : name;
        }
        catch
        {
            return "Unknown CPU";
        }
    }

    private static (double TotalGb, double AvailGb) ReadMemoryGb()
    {
        var status = new MemoryStatusEx { dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
        {
            return (0, 0);
        }

        const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
        return (
            Math.Round(status.ullTotalPhys / bytesPerGb, 1),
            Math.Round(status.ullAvailPhys / bytesPerGb, 1));
    }
}
