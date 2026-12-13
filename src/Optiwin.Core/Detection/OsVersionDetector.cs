using Microsoft.Win32;
using Optiwin.Core.Models;

namespace Optiwin.Core.Detection;

public static class OsVersionDetector
{
    public static WindowsEdition DetectFromBuild(int buildNumber, string? forceEditionArg = null)
    {
        if (!string.IsNullOrWhiteSpace(forceEditionArg))
        {
            var normalized = forceEditionArg.Trim().ToLowerInvariant();
            if (normalized is "win10" or "windows10" or "10")
            {
                return WindowsEdition.Windows10;
            }

            if (normalized is "win11" or "windows11" or "11")
            {
                return WindowsEdition.Windows11;
            }
        }

        return buildNumber >= 22000
            ? WindowsEdition.Windows11
            : WindowsEdition.Windows10;
    }

    public static string? ParseForceEditionArg(IEnumerable<string> args)
    {
        foreach (var arg in args)
        {
            if (arg.StartsWith("--force-edition=", StringComparison.OrdinalIgnoreCase))
            {
                return arg["--force-edition=".Length..];
            }
        }

        return null;
    }

    public static (WindowsEdition Edition, int BuildNumber, string DisplayVersion, string ProductName) DetectHost(string[]? args = null)
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");

        var buildStr = key?.GetValue("CurrentBuildNumber")?.ToString()
                       ?? Environment.OSVersion.Version.Build.ToString();
        _ = int.TryParse(buildStr, out var buildNumber);
        if (buildNumber == 0)
        {
            buildNumber = Environment.OSVersion.Version.Build;
        }

        var displayVersion = key?.GetValue("DisplayVersion")?.ToString()
                             ?? key?.GetValue("ReleaseId")?.ToString()
                             ?? string.Empty;

        var productName = key?.GetValue("ProductName")?.ToString() ?? "Microsoft Windows";
        if (buildNumber >= 22000 && productName.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
        {
            // Microsoft leaves ProductName as "Windows 10" in the registry even on Windows 11
            productName = productName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
        }

        var forceArg = args is not null ? ParseForceEditionArg(args) : null;
        var edition = DetectFromBuild(buildNumber, forceArg);

        return (edition, buildNumber, displayVersion, productName);
    }
}
