using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Optiwin.App.Navigation;
using Optiwin.App.Resources;
using Optiwin.App.ViewModels;
using Optiwin.App.Views;
using Optiwin.Core.Detection;
using Optiwin.Core.Editions;
using Optiwin.Core.Editions.Win10;
using Optiwin.Core.Editions.Win11;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Software;
using Optiwin.Core.Startup;
using Optiwin.Core.Storage;
using Wpf.Ui.Appearance;

namespace Optiwin.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public IServiceProvider Services =>
        _serviceProvider ?? throw new InvalidOperationException("DI container is not initialized.");

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        try
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services, e.Args);
            _serviceProvider = services.BuildServiceProvider();

            // Apply saved theme, accent, and Liquid Glass settings before creating the main window
            var settingsStore = _serviceProvider.GetRequiredService<SettingsStore>();
            var settings = settingsStore.Load();
            ThemeManager.ApplyAll(settings);

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();

            _ = mainWindow.ViewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            RecordCrash("Startup", ex);
            MessageBox.Show(
                $"Optiwin failed to start:\n\n{ex.Message}\n\nDetails saved to %LocalAppData%\\Optiwin\\logs\\crash.log",
                "Optiwin Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        RecordCrash("Dispatcher", e.Exception);
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nDetails saved to %LocalAppData%\\Optiwin\\logs\\crash.log",
            "Optiwin Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            RecordCrash("AppDomain", ex);
        }
    }

    private static void RecordCrash(string source, Exception ex)
    {
        try
        {
            var paths = new AppDataPaths();
            var crashFile = Path.Combine(paths.LogsDirectory, "crash.log");
            var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
            File.AppendAllText(crashFile, entry);
        }
        catch
        {
            // Ignore crash logger failure
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services, string[] args)
    {
        // Storage & Logging
        services.AddSingleton<AppDataPaths>(_ => new AppDataPaths());
        services.AddSingleton<AppLogger>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton<BackupStore>();
        services.AddSingleton<ProfileStore>();

        // Detection & Dual-Edition Routing ("2 mini-versions")
        var sysInfoService = new SystemInfoService();
        var sysSnapshot = sysInfoService.GetSnapshot(args);
        services.AddSingleton(sysInfoService);
        services.AddSingleton(sysSnapshot);
        services.AddSingleton<IWindowsEditionModule>(_ =>
            sysSnapshot.Edition == WindowsEdition.Windows11
                ? new Win11EditionModule()
                : new Win10EditionModule());

        // Native Executors & Engine
        services.AddSingleton<RegistryHelper>();
        services.AddSingleton<ServiceHelper>();
        services.AddSingleton<ScheduledTaskHelper>();
        services.AddSingleton<AppxHelper>();
        services.AddSingleton<NetworkHelper>();
        services.AddSingleton<PowerPlanHelper>();
        services.AddSingleton<CleanupEngine>();
        services.AddSingleton<RestorePointService>();
        services.AddSingleton<ExplorerHelper>();
        services.AddSingleton<OptimizationEngine>();
        services.AddSingleton<WingetService>();
        services.AddSingleton<StartupManagerService>();

        // Extensible Sidebar / Floating Tabs
        services.AddSingleton<IAppTab, OptimizeTab>();
        services.AddSingleton<IAppTab, AppsTab>();
        services.AddSingleton<IAppTab, StartupTab>();
        services.AddSingleton<IAppTab, BackupsTab>();
        services.AddSingleton<IAppTab, SettingsTab>();

        // ViewModels & Views
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<OptimizeViewModel>(sp =>
        {
            var mainVm = sp.GetRequiredService<MainWindowViewModel>();
            return new OptimizeViewModel(
                sp.GetRequiredService<IWindowsEditionModule>(),
                sp.GetRequiredService<OptimizationEngine>(),
                sp.GetRequiredService<CleanupEngine>(),
                sp.GetRequiredService<ProfileStore>(),
                sp.GetRequiredService<SettingsStore>(),
                sp.GetRequiredService<AppLogger>(),
                mainVm.NotifyRestartRequired,
                mainVm.UpdatePendingCount);
        });
        services.AddSingleton<AppsViewModel>();
        services.AddSingleton<StartupViewModel>();
        services.AddSingleton<BackupsViewModel>(sp =>
        {
            var optVm = sp.GetRequiredService<OptimizeViewModel>();
            return new BackupsViewModel(
                sp.GetRequiredService<BackupStore>(),
                sp.GetRequiredService<OptimizationEngine>(),
                sp.GetRequiredService<AppLogger>(),
                () => optVm.RescanCommand.ExecuteAsync(null));
        });
        services.AddSingleton<SettingsViewModel>();

        services.AddSingleton<MainWindow>();
        services.AddSingleton<OptimizeView>();
        services.AddSingleton<AppsView>();
        services.AddSingleton<StartupView>();
        services.AddSingleton<BackupsView>();
        services.AddSingleton<SettingsView>();
    }
}
