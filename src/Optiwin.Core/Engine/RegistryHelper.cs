using System.Globalization;
using Microsoft.Win32;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class RegistryHelper
{
    private readonly AppLogger _logger;

    public RegistryHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public bool IsActionApplied(RegistryAction action)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
            using var subKey = baseKey.OpenSubKey(action.SubKey, writable: false);
            var raw = subKey?.GetValue(action.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

            if (action.DeleteOnEnable)
            {
                return raw is null;
            }

            if (raw is null || action.EnabledValue is null)
            {
                return false;
            }

            return ValuesEqual(raw, action.EnabledValue, action.ValueKind);
        }
        catch
        {
            return false;
        }
    }

    public bool IsKeyPresent(RegistryKeyPresenceAction action)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
            using var subKey = baseKey.OpenSubKey(action.SubKey, writable: false);
            return subKey is not null;
        }
        catch
        {
            return false;
        }
    }

    public void Apply(RegistryAction action, bool enable, BackupSnapshot snapshot)
    {
        CaptureBackup(action.Hive, action.SubKey, action.ValueName, snapshot);

        using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
        if ((enable && action.DeleteOnEnable) || (!enable && action.DeleteOnDisable))
        {
            using var subKey = baseKey.OpenSubKey(action.SubKey, writable: true);
            subKey?.DeleteValue(action.ValueName, throwOnMissingValue: false);
            _logger.Success("Registry", $"Deleted {FormatPath(action.Hive, action.SubKey, action.ValueName)}");
            return;
        }

        var targetValue = enable ? action.EnabledValue : action.DisabledValue;
        if (targetValue is null)
        {
            using var subKey = baseKey.OpenSubKey(action.SubKey, writable: true);
            subKey?.DeleteValue(action.ValueName, throwOnMissingValue: false);
            _logger.Success("Registry", $"Cleared {FormatPath(action.Hive, action.SubKey, action.ValueName)}");
            return;
        }

        using var writableKey = baseKey.CreateSubKey(action.SubKey, writable: true);
        writableKey.SetValue(action.ValueName, ConvertToKindValue(targetValue, action.ValueKind), action.ValueKind);
        _logger.Success("Registry", $"Set {FormatPath(action.Hive, action.SubKey, action.ValueName)} = {FormatDisplay(targetValue)}");
    }

    public void ApplyKeyPresence(RegistryKeyPresenceAction action, bool enable, BackupSnapshot snapshot)
    {
        using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
        using var existing = baseKey.OpenSubKey(action.SubKey, writable: false);

        if (!snapshot.Entries.OfType<RegistryKeyBackupEntry>().Any(e =>
                e.Hive == action.Hive && string.Equals(e.SubKey, action.SubKey, StringComparison.OrdinalIgnoreCase)))
        {
            snapshot.Entries.Add(new RegistryKeyBackupEntry
            {
                Hive = action.Hive,
                SubKey = action.SubKey,
                Existed = existing is not null,
                OriginalDefaultValue = existing?.GetValue(string.Empty)?.ToString()
            });
        }

        if (enable)
        {
            using var created = baseKey.CreateSubKey(action.SubKey, writable: true);
            if (action.DefaultValue is not null)
            {
                created.SetValue(string.Empty, action.DefaultValue, RegistryValueKind.String);
            }
            _logger.Success("Registry", $"Created key {action.Hive}\\{action.SubKey}");
        }
        else
        {
            baseKey.DeleteSubKeyTree(action.SubKey, throwOnMissingSubKey: false);
            _logger.Success("Registry", $"Removed key {action.Hive}\\{action.SubKey}");
        }
    }

    public void RestoreValue(RegistryBackupEntry entry)
    {
        using var baseKey = RegistryKey.OpenBaseKey(entry.Hive, RegistryView.Registry64);
        if (!entry.Existed)
        {
            using var subKey = baseKey.OpenSubKey(entry.SubKey, writable: true);
            subKey?.DeleteValue(entry.ValueName, throwOnMissingValue: false);
            _logger.Success("Restore", $"Deleted added value {FormatPath(entry.Hive, entry.SubKey, entry.ValueName)}");
            return;
        }

        using var writableKey = baseKey.CreateSubKey(entry.SubKey, writable: true);
        object valueToRestore = entry.ValueKind switch
        {
            RegistryValueKind.DWord => int.Parse(entry.SerializedData ?? "0", CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => long.Parse(entry.SerializedData ?? "0", CultureInfo.InvariantCulture),
            RegistryValueKind.Binary => Convert.FromBase64String(entry.SerializedData ?? string.Empty),
            RegistryValueKind.MultiString => (entry.MultiStringData ?? new List<string>()).ToArray(),
            _ => entry.SerializedData ?? string.Empty
        };
        writableKey.SetValue(entry.ValueName, valueToRestore, entry.ValueKind);
        _logger.Success("Restore", $"Restored {FormatPath(entry.Hive, entry.SubKey, entry.ValueName)}");
    }

    public void RestoreKey(RegistryKeyBackupEntry entry)
    {
        using var baseKey = RegistryKey.OpenBaseKey(entry.Hive, RegistryView.Registry64);
        if (!entry.Existed)
        {
            baseKey.DeleteSubKeyTree(entry.SubKey, throwOnMissingSubKey: false);
            _logger.Success("Restore", $"Removed key {entry.Hive}\\{entry.SubKey}");
        }
        else
        {
            using var created = baseKey.CreateSubKey(entry.SubKey, writable: true);
            if (entry.OriginalDefaultValue is not null)
            {
                created.SetValue(string.Empty, entry.OriginalDefaultValue, RegistryValueKind.String);
            }
            _logger.Success("Restore", $"Restored key {entry.Hive}\\{entry.SubKey}");
        }
    }

    private static void CaptureBackup(RegistryHive hive, string subKeyPath, string valueName, BackupSnapshot snapshot)
    {
        if (snapshot.Entries.OfType<RegistryBackupEntry>().Any(e =>
                e.Hive == hive &&
                string.Equals(e.SubKey, subKeyPath, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(e.ValueName, valueName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var subKey = baseKey.OpenSubKey(subKeyPath, writable: false);
        var raw = subKey?.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

        if (raw is null || subKey is null)
        {
            snapshot.Entries.Add(new RegistryBackupEntry
            {
                Hive = hive,
                SubKey = subKeyPath,
                ValueName = valueName,
                Existed = false,
                ValueKind = RegistryValueKind.Unknown
            });
            return;
        }

        var kind = subKey.GetValueKind(valueName);
        var entry = new RegistryBackupEntry
        {
            Hive = hive,
            SubKey = subKeyPath,
            ValueName = valueName,
            Existed = true,
            ValueKind = kind
        };

        switch (kind)
        {
            case RegistryValueKind.Binary when raw is byte[] bytes:
                entry.SerializedData = Convert.ToBase64String(bytes);
                break;
            case RegistryValueKind.MultiString when raw is string[] lines:
                entry.MultiStringData = lines.ToList();
                break;
            case RegistryValueKind.DWord:
                entry.SerializedData = Convert.ToInt32(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                break;
            case RegistryValueKind.QWord:
                entry.SerializedData = Convert.ToInt64(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                break;
            default:
                entry.SerializedData = raw.ToString();
                break;
        }

        snapshot.Entries.Add(entry);
    }

    private static bool ValuesEqual(object current, object target, RegistryValueKind kind)
    {
        return kind switch
        {
            RegistryValueKind.DWord => Convert.ToInt32(current, CultureInfo.InvariantCulture) == Convert.ToInt32(target, CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => Convert.ToInt64(current, CultureInfo.InvariantCulture) == Convert.ToInt64(target, CultureInfo.InvariantCulture),
            RegistryValueKind.Binary when current is byte[] a && target is byte[] b => a.SequenceEqual(b),
            RegistryValueKind.MultiString when current is string[] sa && target is string[] sb => sa.SequenceEqual(sb, StringComparer.Ordinal),
            _ => string.Equals(current.ToString(), target.ToString(), StringComparison.OrdinalIgnoreCase)
        };
    }

    private static object ConvertToKindValue(object value, RegistryValueKind kind)
    {
        return kind switch
        {
            RegistryValueKind.DWord => Convert.ToInt32(value, CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture),
            RegistryValueKind.Binary => value as byte[] ?? Array.Empty<byte>(),
            RegistryValueKind.MultiString => value as string[] ?? Array.Empty<string>(),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static string FormatPath(RegistryHive hive, string subKey, string valueName)
    {
        var hiveShort = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
        var name = string.IsNullOrEmpty(valueName) ? "(Default)" : valueName;
        return $"{hiveShort}\\{subKey}\\{name}";
    }

    private static string FormatDisplay(object value) =>
        value is byte[] bytes ? $"byte[{bytes.Length}]" : value.ToString() ?? string.Empty;
}
