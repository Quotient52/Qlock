using System.Windows;
using Qlock.Services;
using Qlock.ViewModels;

namespace Qlock;

public partial class App : Application
{
    public static SettingsService Settings { get; private set; } = null!;
    public static AudioService Audio { get; private set; } = null!;
    public static FontManager FontManager { get; private set; } = null!;
    public static UpdateService Updater { get; private set; } = null!;
    public static TrayIconService? TrayIcon { get; private set; }
    private static MainViewModel? ViewModel { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(System.IO.Path.GetTempPath(), "qlock_crash.txt"),
                    args.Exception.ToString());
            }
            catch
            {
                // ignore
            }

            args.Handled = true;
        };

        Settings = new SettingsService();
        Settings.Load();

        FontManager = new FontManager();
        Audio = new AudioService(Settings.Current);
        Updater = new UpdateService();

        ThemeManager.ApplyTheme(Settings.Current.Theme);
        StartupService.Apply(Settings.Current.LaunchOnStartup);

        var viewModel = new MainViewModel(Settings, Audio, FontManager, Updater);
        ViewModel = viewModel;
        var window = new MainWindow { DataContext = viewModel };
        this.MainWindow = window;

        TrayIcon = new TrayIconService(window, viewModel);

        window.Show();

        var startTab = Environment.GetEnvironmentVariable("QLOCK_STARTTAB");
        if (!string.IsNullOrEmpty(startTab))
        {
            viewModel.NavigateTo(startTab);
        }

        if (Settings.Current.AutoUpdateCheck)
        {
            _ = viewModel.Settings.CheckForUpdatesAsync(silent: true);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Stops timers and flushes alarm/timer edits to disk.
        ViewModel?.Dispose();
        ViewModel = null;

        TrayIcon?.Dispose();
        TrayIcon = null;

        Settings.Save();
        Audio.Dispose();

        base.OnExit(e);
    }
}
