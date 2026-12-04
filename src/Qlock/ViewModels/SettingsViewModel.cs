using System.Windows;
using System.Windows.Media;
using Qlock.Models;
using Qlock.Services;

namespace Qlock.ViewModels;

public class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly AudioService _audio;
    private readonly FontManager _fontManager;
    private readonly UpdateService _updater;

    public IReadOnlyList<ThemeOption> Themes { get; } = new List<ThemeOption>
    {
        new("dark", "Dark", "#161B22"),
        new("light", "Light", "#F4F6F9"),
        new("luxury", "Luxury", "#14110D"),
    };

    public IReadOnlyList<FontOption> Fonts => _fontManager.Options;

    public IReadOnlyList<SoundThemeOption> SoundThemes { get; } = new List<SoundThemeOption>
    {
        new("chime", "Chime"),
        new("digital", "Digital"),
        new("classic", "Classic"),
    };

    private ThemeOption _selectedTheme = null!;
    public ThemeOption SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (Set(ref _selectedTheme, value))
            {
                _settings.Current.Theme = value.Key;
                ThemeManager.ApplyTheme(value.Key);
                Save();
            }
        }
    }

    private FontOption _selectedFont = null!;
    public FontOption SelectedFont
    {
        get => _selectedFont;
        set
        {
            if (Set(ref _selectedFont, value))
            {
                _settings.Current.Font = value.Key;
                OnPropertyChanged(nameof(ClockFontFamily));
                Save();
            }
        }
    }

    public FontFamily ClockFontFamily => _selectedFont.Family;

    private SoundThemeOption _selectedSoundTheme = null!;
    public SoundThemeOption SelectedSoundTheme
    {
        get => _selectedSoundTheme;
        set
        {
            if (Set(ref _selectedSoundTheme, value))
            {
                _settings.Current.SoundTheme = value.Key;
                _audio.UpdateSettings(_settings.Current);
                Save();
            }
        }
    }

    private bool _soundEnabled;
    public bool SoundEnabled
    {
        get => _soundEnabled;
        set
        {
            if (Set(ref _soundEnabled, value))
            {
                _settings.Current.SoundEnabled = value;
                if (!value) _audio.Stop();
                else _audio.UpdateSettings(_settings.Current);
                Save();
            }
        }
    }

    private int _volume;
    public int Volume
    {
        get => _volume;
        set
        {
            if (Set(ref _volume, value))
            {
                _settings.Current.Volume = value;
                _audio.UpdateSettings(_settings.Current);
                Save();
            }
        }
    }

    private bool _launchOnStartup;
    public bool LaunchOnStartup
    {
        get => _launchOnStartup;
        set
        {
            if (Set(ref _launchOnStartup, value))
            {
                _settings.Current.LaunchOnStartup = value;
                StartupService.Apply(value);
                Save();
            }
        }
    }

    private bool _fullScreenOnStart;
    public bool FullScreenOnStart
    {
        get => _fullScreenOnStart;
        set
        {
            if (Set(ref _fullScreenOnStart, value))
            {
                _settings.Current.FullScreenOnStart = value;
                Save();
            }
        }
    }

    private bool _autoUpdateCheck;
    public bool AutoUpdateCheck
    {
        get => _autoUpdateCheck;
        set
        {
            if (Set(ref _autoUpdateCheck, value))
            {
                _settings.Current.AutoUpdateCheck = value;
                Save();
            }
        }
    }

    private string _updateStatus = "";
    public string UpdateStatus
    {
        get => _updateStatus;
        set => Set(ref _updateStatus, value);
    }

    public RelayCommand CheckForUpdatesCommand { get; }

    public async Task CheckForUpdatesAsync(bool silent)
    {
        try
        {
            if (silent)
            {
                await Task.Delay(4000);
            }

            UpdateStatus = "Checking for updates…";
            var info = await _updater.CheckForUpdateAsync();

            if (info == null)
            {
                UpdateStatus = $"You're up to date (v{_updater.CurrentVersionText}).";
                if (!silent)
                {
                    MessageBox.Show(
                        $"You are running the latest version (v{_updater.CurrentVersionText}).",
                        "Qlock — Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                return;
            }

            string version = info.Version.ToString();
            UpdateStatus = $"Update v{version} available.";

            if (!silent)
            {
                var ask = MessageBox.Show(
                    $"A new version (v{version}) is available.\n\nDownload and install it now?",
                    "Qlock — Update Available", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (ask != MessageBoxResult.Yes)
                {
                    UpdateStatus = "Update postponed.";
                    return;
                }
            }

            UpdateStatus = "Downloading update…";
            var progress = new Progress<double>(p => UpdateStatus = $"Downloading update… {p * 100:0}%");
            string file = await _updater.DownloadAsync(info, progress);

            UpdateStatus = "Update downloaded.";
            var restart = MessageBox.Show(
                $"Update v{version} has been downloaded.\n\nThe app will restart to finish installing. Continue?",
                "Qlock — Ready to Install", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (restart == MessageBoxResult.Yes)
            {
                _updater.ApplyUpdateAndRestart(file);
            }
            else
            {
                UpdateStatus = "Update downloaded; reopen and install when ready.";
            }
        }
        catch (Exception ex)
        {
            UpdateStatus = "Update check failed.";
            if (!silent)
            {
                MessageBox.Show(
                    $"Update check failed:\n{ex.Message}",
                    "Qlock — Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public string VersionText =>
        $"Qlock v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"}";

    public SettingsViewModel(SettingsService settings, AudioService audio, FontManager fontManager, UpdateService updater)
    {
        _settings = settings;
        _audio = audio;
        _fontManager = fontManager;
        _updater = updater;

        _selectedTheme = Themes.FirstOrDefault(t => t.Key == _settings.Current.Theme) ?? Themes[0];
        _selectedFont = _fontManager.Resolve(_settings.Current.Font);
        _selectedSoundTheme = SoundThemes.FirstOrDefault(t => t.Key == _settings.Current.SoundTheme) ?? SoundThemes[0];
        _soundEnabled = _settings.Current.SoundEnabled;
        _volume = _settings.Current.Volume;
        _launchOnStartup = _settings.Current.LaunchOnStartup;
        _fullScreenOnStart = _settings.Current.FullScreenOnStart;
        _autoUpdateCheck = _settings.Current.AutoUpdateCheck;

        CheckForUpdatesCommand = new RelayCommand(() => _ = CheckForUpdatesAsync(false));
    }

    private void Save() => _settings.Save();
}
