using System.Collections.ObjectModel;
using System.Windows.Threading;
using Qlock.Services;

namespace Qlock.ViewModels;

public class TimersViewModel : ObservableObject, IDisposable
{
    public ObservableCollection<TimerItemViewModel> Timers { get; } = new();

    private bool _isFullScreen;
    public bool IsFullScreen
    {
        get => _isFullScreen;
        set
        {
            if (Set(ref _isFullScreen, value))
            {
                foreach (var timer in Timers)
                {
                    timer.IsFullScreen = value;
                }
            }
        }
    }

    private readonly DispatcherTimer _timer;
    private readonly AudioService _audio;
    private readonly SettingsService _settings;

    public string NewHoursText { get; set; } = "0";
    public string NewMinutesText { get; set; } = "5";
    public string NewSecondsText { get; set; } = "0";

    public RelayCommand AddNewCommand { get; }

    public TimersViewModel(AudioService audio, SettingsService settings)
    {
        _audio = audio;
        _settings = settings;

        AddNewCommand = new RelayCommand(AddNew);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _timer.Tick += (_, _) =>
        {
            foreach (var timer in Timers)
            {
                timer.Tick();
            }
        };
        _timer.Start();

        Load();
    }

    public void AddNew()
    {
        var duration = new TimeSpan(ParseInt(NewHoursText), ParseInt(NewMinutesText), ParseInt(NewSecondsText));
        if (duration <= TimeSpan.Zero)
        {
            duration = TimeSpan.FromMinutes(5);
        }

        var timer = new TimerItemViewModel(
            Guid.NewGuid(),
            $"Timer {Timers.Count + 1}",
            duration,
            OnComplete,
            OnRemove);

        timer.IsFullScreen = _isFullScreen;
        Attach(timer);
        Timers.Add(timer);
        Save();
    }

    private void OnComplete(TimerItemViewModel timer) => _audio.PlayChime();

    private void OnRemove(TimerItemViewModel timer)
    {
        Timers.Remove(timer);
        Save();
    }

    private static int ParseInt(string? text) => int.TryParse(text, out var value) ? value : 0;

    private void Load()
    {
        foreach (var data in _settings.Current.Timers)
        {
            var duration = new TimeSpan(
                Math.Max(0, data.Hours),
                Math.Max(0, data.Minutes),
                Math.Max(0, data.Seconds));

            if (duration <= TimeSpan.Zero)
            {
                duration = TimeSpan.FromMinutes(5);
            }

            var timer = new TimerItemViewModel(data.Id, data.Name, duration, OnComplete, OnRemove);
            timer.IsFullScreen = _isFullScreen;
            Attach(timer);
            Timers.Add(timer);
        }
    }

    public void Save()
    {
        _settings.Current.Timers = Timers.Select(t => t.ToData()).ToList();
        _settings.Save();
    }

    private void Attach(TimerItemViewModel timer)
    {
        timer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimerItemViewModel.Name))
            {
                Save();
            }
        };
    }

    public void Dispose()
    {
        _timer.Stop();

        // Flush any renamed timers to disk.
        Save();
    }
}
