using Qlock.Services;
using Qlock.Views;

namespace Qlock.ViewModels;

public class NavItem
{
    public string Key { get; }
    public string Title { get; }
    public object View { get; }

    public NavItem(string key, string title, object view)
    {
        Key = key;
        Title = title;
        View = view;
    }
}

public class MainViewModel : ObservableObject, IDisposable
{
    public ClockViewModel Clock { get; }
    public WorldClockViewModel World { get; }
    public TimersViewModel Timers { get; }
    public StopwatchViewModel Stopwatch { get; }
    public AlarmsViewModel Alarms { get; }
    public SettingsViewModel Settings { get; }

    public IReadOnlyList<NavItem> NavItems { get; }

    private NavItem _selected = null!;
    public NavItem SelectedNavItem
    {
        get => _selected;
        set => Set(ref _selected, value);
    }

    private bool _isFullScreen;
    public bool IsFullScreen
    {
        get => _isFullScreen;
        set
        {
            if (Set(ref _isFullScreen, value))
            {
                Clock.IsFullScreen = value;
                Timers.IsFullScreen = value;
            }
        }
    }

    public RelayCommand ToggleFullScreenCommand { get; }

    public MainViewModel(SettingsService settings, AudioService audio, FontManager fontManager, UpdateService updater)
    {
        Settings = new SettingsViewModel(settings, audio, fontManager, updater);
        Clock = new ClockViewModel(Settings, settings);
        Timers = new TimersViewModel(audio, settings);
        Stopwatch = new StopwatchViewModel();
        Alarms = new AlarmsViewModel(audio, settings);
        World = new WorldClockViewModel();

        NavItems = new List<NavItem>
        {
            new("clock", "Clock", new ClockView { DataContext = Clock }),
            new("flip", "Flip Clock", new FlipClockView()),
            new("world", "World Clock", new WorldClockView { DataContext = World }),
            new("dashboard", "Dashboard", new DashboardView()),
            new("focus", "Focus", new FocusView()),
            new("timers", "Timers", new TimersView { DataContext = Timers }),
            new("stopwatch", "Stopwatch", new StopwatchView { DataContext = Stopwatch }),
            new("alarms", "Alarms", new AlarmsView { DataContext = Alarms }),
            new("settings", "Settings", new SettingsView { DataContext = Settings }),
        };

        _selected = NavItems[0];

        _isFullScreen = settings.Current.FullScreenOnStart;
        Clock.IsFullScreen = _isFullScreen;
        Timers.IsFullScreen = _isFullScreen;
        ToggleFullScreenCommand = new RelayCommand(() => IsFullScreen = !IsFullScreen);
    }

    public void NavigateTo(string key)
    {
        var item = NavItems.FirstOrDefault(i => i.Key == key);
        if (item != null)
        {
            SelectedNavItem = item;
        }
    }

    public void Dispose()
    {
        Clock.Dispose();
        World.Dispose();
        Timers.Dispose();
        Stopwatch.Dispose();
        Alarms.Dispose();
    }
}
