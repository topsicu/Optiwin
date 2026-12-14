using Microsoft.Win32;

namespace Optiwin.Core.Startup;

public static class StartupApprovedHelper
{
    public const string ApprovedRunSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string ApprovedRun32SubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
    public const string ApprovedStartupFolderSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    public static bool IsApprovedEnabled(byte[]? rawData)
    {
        if (rawData is null || rawData.Length < 4)
        {
            return true;
        }

        // Bit 0 == 0 means Enabled (0x02 or 0x06); Bit 0 == 1 means Disabled (0x03 or 0x07)
        return (rawData[0] & 0x01) == 0;
    }

    public static byte[] CreateApprovedBytes(bool enable, DateTime? disabledTimestampUtc = null)
    {
        var bytes = new byte[12];
        if (enable)
        {
            bytes[0] = 0x02;
            return bytes;
        }

        bytes[0] = 0x03;
        var fileTime = (disabledTimestampUtc ?? DateTime.UtcNow).ToFileTimeUtc();
        BitConverter.TryWriteBytes(bytes.AsSpan(4, 8), fileTime);
        return bytes;
    }

    public static bool ReadApprovalState(RegistryHive hive, string approvedSubKey, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(approvedSubKey, writable: false);
            var raw = key?.GetValue(valueName) as byte[];
            return IsApprovedEnabled(raw);
        }
        catch
        {
            return true;
        }
    }
}
