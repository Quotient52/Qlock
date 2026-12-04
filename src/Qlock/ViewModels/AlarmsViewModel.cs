using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using Qlock.Services;
using Qlock.Views;

namespace Qlock.ViewModels;

public class AlarmsViewModel : ObservableObject, IDisposable
{
    public ObservableCollection<AlarmViewModel> Alarms { get; } = new();

    private readonly DispatcherTimer _timer;
    private readonly AudioService _audio;
    private readonly SettingsService _settings;

    public string NewHourText { get; set; } = "07";
    public string NewMinuteText { get; set; } = "00";
    public string NewLabelText { get; set; } = "Alarm";

    public RelayCommand AddNewCommand { get; }

    public AlarmsViewModel(AudioService audio, SettingsService settings)
    {
        _audio = audio;
        _settings = settings;

        AddNewCommand = new RelayCommand(AddNew);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => Check();
        _timer.Start();

        Load();
    }

    public void AddNew()
    {
        int hour = Math.Clamp(ParseInt(NewHourText, 7), 0, 23);
        int minute = Math.Clamp(ParseInt(NewMinuteText, 0), 0, 59);
        string label = string.IsNullOrWhiteSpace(NewLabelText) ? "Alarm" : NewLabelText.Trim();

        var alarm = new AlarmViewModel(Guid.NewGuid(), hour, minute, label, true, Remove);
        Attach(alarm);
        Alarms.Add(alarm);
        Save();
    }

    public void Remove(AlarmViewModel alarm)
    {
        Alarms.Remove(alarm);
        Save();
    }

    private void Check()
    {
        var now = DateTime.Now;

        foreach (var alarm in Alarms.Where(a => a.IsEnabled).ToList())
        {
            if (alarm.SnoozeUntil.HasValue && now >= alarm.SnoozeUntil.Value)
            {
                alarm.SnoozeUntil = null;
                alarm.LastFired = now;
                Trigger(alarm);
                continue;
            }

            if (!alarm.SnoozeUntil.HasValue &&
                alarm.Hour == now.Hour &&
                alarm.Minute == now.Minute)
            {
                var minuteKey = now.Date.AddHours(alarm.Hour).AddMinutes(alarm.Minute);
                if (alarm.LastFired != minuteKey)
                {
                    alarm.LastFired = minuteKey;
                    Trigger(alarm);
                }
            }
        }
    }

    private AlarmAlertWindow? _activeAlert;
    private readonly Queue<AlarmViewModel> _pending = new();

    private void Trigger(AlarmViewModel alarm)
    {
        // Only one alert window at a time; queue any collisions.
        if (_activeAlert is { IsVisible: true })
        {
            if (!_pending.Contains(alarm))
            {
                _pending.Enqueue(alarm);
            }

            return;
        }

        ShowAlert(alarm);
    }

    private void ShowAlert(AlarmViewModel alarm)
    {
        _audio.PlayAlarmLoop();

        var alert = new AlarmAlertWindow(alarm, _audio) { Topmost = true };

        var main = Application.Current.MainWindow;
        if (main is { IsVisible: true })
        {
            alert.Owner = main;
            alert.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            alert.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        _activeAlert = alert;
        alert.Closed += (_, _) =>
        {
            _activeAlert = null;
            _audio.Stop();

            if (_pending.Count > 0)
            {
                ShowAlert(_pending.Dequeue());
            }
        };

        alert.Show();
    }

    private void Load()
    {
        foreach (var data in _settings.Current.Alarms)
        {
            var alarm = new AlarmViewModel(
                data.Id,
                Math.Clamp(data.Hour, 0, 23),
                Math.Clamp(data.Minute, 0, 59),
                data.Label,
                data.IsEnabled,
                Remove)
            {
                SnoozeMinutes = Math.Max(1, data.SnoozeMinutes)
            };

            Attach(alarm);
            Alarms.Add(alarm);
        }
    }

    public void Save()
    {
        _settings.Current.Alarms = Alarms.Select(a => a.ToData()).ToList();
        _settings.Save();
    }

    private static int ParseInt(string? text, int fallback)
        => int.TryParse(text, out var value) ? value : fallback;

    private void Attach(AlarmViewModel alarm)
    {
        alarm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AlarmViewModel.IsEnabled)
                or nameof(AlarmViewModel.Label)
                or nameof(AlarmViewModel.Hour)
                or nameof(AlarmViewModel.Minute))
            {
                Save();
            }
        };
    }

    public void Dispose()
    {
        _timer.Stop();

        // Flush any alarm edits (enable state, labels, time) to disk.
        Save();
    }
}
