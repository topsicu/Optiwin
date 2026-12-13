using System.Management;
using Microsoft.Win32;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class RestorePointService
{
    private readonly AppLogger _logger;

    public RestorePointService(AppLogger logger)
    {
        _logger = logger;
    }

    public Task<bool> CreateRestorePointAsync(string description, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            const string srRegPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
            const string freqName = "SystemRestorePointCreationFrequency";

            object? prevFreq = null;
            bool hadFreq = false;

            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using (var srKey = baseKey.OpenSubKey(srRegPath, writable: true))
                {
                    if (srKey is not null)
                    {
                        prevFreq = srKey.GetValue(freqName);
                        hadFreq = prevFreq is not null;
                        // Allow immediate creation even if a restore point was created within the last 24h
                        srKey.SetValue(freqName, 0, RegistryValueKind.DWord);
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                var scope = new ManagementScope(@"\\localhost\root\default");
                scope.Connect();

                using var srClass = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
                using var inParams = srClass.GetMethodParameters("CreateRestorePoint");
                inParams["Description"] = description;
                inParams["RestorePointType"] = 12; // MODIFY_SETTINGS
                inParams["EventType"] = 100;       // BEGIN_SYSTEM_CHANGE

                using var outParams = srClass.InvokeMethod("CreateRestorePoint", inParams, null);
                var returnValue = outParams?["ReturnValue"] is uint rv ? rv : 1u;

                if (returnValue == 0)
                {
                    _logger.Success("RestorePoint", $"Created System Restore Point: \"{description}\"");
                    return true;
                }

                _logger.Warning("RestorePoint", $"System Restore Point skipped (WMI returned {returnValue}; System Protection may be disabled on C:).");
                return false;
            }
            catch (Exception ex)
            {
                _logger.Warning("RestorePoint", $"Could not create System Restore Point (continuing with JSON backup): {ex.Message}");
                return false;
            }
            finally
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                    using var srKey = baseKey.OpenSubKey(srRegPath, writable: true);
                    if (srKey is not null)
                    {
                        if (hadFreq && prevFreq is not null)
                        {
                            srKey.SetValue(freqName, prevFreq, RegistryValueKind.DWord);
                        }
                        else
                        {
                            srKey.DeleteValue(freqName, throwOnMissingValue: false);
                        }
                    }
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }, cancellationToken);
    }
}
