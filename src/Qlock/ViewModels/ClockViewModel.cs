using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using Qlock.Services;

namespace Qlock.ViewModels;

public class ClockViewModel : ObservableObject, IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly SettingsViewModel _settings;
    private readonly SettingsService _settingsService;

    private string _hours = "00";
    private string _minutes = "00";
    private string _seconds = "00";
    private string _amPm = "";
    private string _dateText = "";

    public string Hours { get => _hours; private set => Set(ref _hours, value); }
    public string Minutes { get => _minutes; private set => Set(ref _minutes, value); }
    public string Seconds { get => _seconds; private set => Set(ref _seconds, value); }
    public string AmPm { get => _amPm; private set => Set(ref _amPm, value); }
    public string DateText { get => _dateText; private set => Set(ref _dateText, value); }

    private FontFamily _clockFontFamily = null!;
    public FontFamily ClockFontFamily
    {
        get => _clockFontFamily;
        private set => Set(ref _clockFontFamily, value);
    }

    private bool _isFullScreen;
    public bool IsFullScreen
    {
        get => _isFullScreen;
        set => Set(ref _isFullScreen, value);
    }

    private bool _isAnalog;
    public bool IsAnalog
    {
        get => _isAnalog;
        set
        {
            if (Set(ref _isAnalog, value))
            {
                _settingsService.Current.ClockMode = value ? "analog" : "digital";
                _settingsService.Save();
            }
        }
    }

    public ClockViewModel(SettingsViewModel settings, SettingsService settingsService)
    {
        _settings = settings;
        _settingsService = settingsService;
        _isAnalog = settingsService.Current.ClockMode != "digital";
        ClockFontFamily = settings.ClockFontFamily;

        settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.ClockFontFamily))
            {
                ClockFontFamily = settings.ClockFontFamily;
            }
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => Update();
        Update();
        _timer.Start();
    }

    private void Update()
    {
        var now = DateTime.Now;
        Hours = now.ToString("hh", CultureInfo.InvariantCulture);
        Minutes = now.ToString("mm", CultureInfo.InvariantCulture);
        Seconds = now.ToString("ss", CultureInfo.InvariantCulture);
        AmPm = now.ToString("tt", CultureInfo.InvariantCulture);
        DateText = now.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
    }

    public void Dispose() => _timer.Stop();
}
