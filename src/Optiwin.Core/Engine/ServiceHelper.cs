using System.ComponentModel;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class ServiceHelper
{
    private const uint ScManagerConnect = 0x0001;
    private const uint ServiceQueryConfig = 0x0001;
    private const uint ServiceChangeConfig = 0x0002;
    private const uint ServiceNoChange = 0xFFFFFFFF;

    private readonly AppLogger _logger;

    public ServiceHelper(AppLogger logger)
    {
        _logger = logger;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManagerW(string? machineName, string? databaseName, uint dwAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenServiceW(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChangeServiceConfigW(
        IntPtr hService,
        uint nServiceType,
        uint nStartType,
        uint nErrorControl,
        string? lpBinaryPathName,
        string? lpLoadOrderGroup,
        IntPtr lpdwTagId,
        string? lpDependencies,
        string? lpServiceStartName,
        string? lpPassword,
        string? lpDisplayName);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr hSCObject);

    public ServiceStartType? GetStartType(string serviceName)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            return sc.StartType switch
            {
                ServiceStartMode.Automatic => ServiceStartType.Automatic,
                ServiceStartMode.Manual => ServiceStartType.Manual,
                ServiceStartMode.Disabled => ServiceStartType.Disabled,
                _ => null
            };
        }
        catch
        {
            return null;
        }
    }

    public bool IsActionApplied(ServiceAction action)
    {
        var current = GetStartType(action.ServiceName);
        return current is not null && current.Value == action.EnabledStartType;
    }

    public void Apply(ServiceAction action, bool enable, BackupSnapshot snapshot)
    {
        var current = GetStartType(action.ServiceName);
        if (current is null)
        {
            _logger.Warning("Service", $"Service '{action.ServiceName}' is not present on this Windows installation; skipping.");
            return;
        }

        bool wasRunning = false;
        try
        {
            using var sc = new ServiceController(action.ServiceName);
            wasRunning = sc.Status is ServiceControllerStatus.Running or ServiceControllerStatus.StartPending;
        }
        catch
        {
            // Ignore status query failures
        }

        if (!snapshot.Entries.OfType<ServiceBackupEntry>().Any(e =>
                string.Equals(e.ServiceName, action.ServiceName, StringComparison.OrdinalIgnoreCase)))
        {
            snapshot.Entries.Add(new ServiceBackupEntry
            {
                ServiceName = action.ServiceName,
                OriginalStartType = current.Value,
                WasRunning = wasRunning
            });
        }

        var targetMode = enable ? action.EnabledStartType : action.DefaultStartType;
        SetStartTypeNative(action.ServiceName, targetMode);
        _logger.Success("Service", $"Configured '{action.ServiceName}' startup -> {targetMode}");

        if (enable && action.StopWhenDisabled && targetMode == ServiceStartType.Disabled && wasRunning)
        {
            TryStopService(action.ServiceName);
        }
        else if (!enable && targetMode == ServiceStartType.Automatic)
        {
            TryStartService(action.ServiceName);
        }
    }

    public void Restore(ServiceBackupEntry entry)
    {
        if (GetStartType(entry.ServiceName) is null)
        {
            _logger.Warning("Restore", $"Service '{entry.ServiceName}' not found; skipping restore.");
            return;
        }

        SetStartTypeNative(entry.ServiceName, entry.OriginalStartType);
        if (entry.WasRunning && entry.OriginalStartType != ServiceStartType.Disabled)
        {
            TryStartService(entry.ServiceName);
        }
        _logger.Success("Restore", $"Restored service '{entry.ServiceName}' -> {entry.OriginalStartType}");
    }

    private static void SetStartTypeNative(string serviceName, ServiceStartType startType)
    {
        var scManager = OpenSCManagerW(null, null, ScManagerConnect);
        if (scManager == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager.");
        }

        try
        {
            var serviceHandle = OpenServiceW(scManager, serviceName, ServiceChangeConfig | ServiceQueryConfig);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to open service '{serviceName}'.");
            }

            try
            {
                if (!ChangeServiceConfigW(
                        serviceHandle,
                        ServiceNoChange,
                        (uint)startType,
                        ServiceNoChange,
                        null,
                        null,
                        IntPtr.Zero,
                        null,
                        null,
                        null,
                        null))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to change startup type for '{serviceName}'.");
                }
            }
            finally
            {
                CloseServiceHandle(serviceHandle);
            }
        }
        finally
        {
            CloseServiceHandle(scManager);
        }
    }

    private void TryStopService(string serviceName)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            if (sc.Status != ServiceControllerStatus.Stopped && sc.CanStop)
            {
                sc.Stop();
                sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5));
                _logger.Info("Service", $"Stopped running service '{serviceName}'.");
            }
        }
        catch (Exception ex)
        {
            _logger.Warning("Service", $"Could not stop '{serviceName}' immediately (takes effect after reboot): {ex.Message}");
        }
    }

    private void TryStartService(string serviceName)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            if (sc.Status == ServiceControllerStatus.Stopped)
            {
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(5));
            }
        }
        catch (Exception ex)
        {
            _logger.Warning("Service", $"Could not start '{serviceName}': {ex.Message}");
        }
    }
}
