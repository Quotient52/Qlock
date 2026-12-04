using Qlock.Models;

namespace Qlock.ViewModels;

public class AlarmViewModel : ObservableObject
{
    private readonly Action<AlarmViewModel>? _onRemove;

    public Guid Id { get; }

    private int _hour;
    public int Hour
    {
        get => _hour;
        set
        {
            if (Set(ref _hour, value))
            {
                OnPropertyChanged(nameof(TimeText));
                OnPropertyChanged(nameof(Period));
            }
        }
    }

    private int _minute;
    public int Minute
    {
        get => _minute;
        set
        {
            if (Set(ref _minute, value))
            {
                OnPropertyChanged(nameof(TimeText));
                OnPropertyChanged(nameof(Period));
            }
        }
    }

    private string _label;
    public string Label
    {
        get => _label;
        set => Set(ref _label, value);
    }

    private bool _isEnabled;
    public bool IsEnabled
    {
        get => _isEnabled;
        set => Set(ref _isEnabled, value);
    }

    public int SnoozeMinutes { get; set; } = 5;

    /// <summary>Internal state used by AlarmsViewModel to support snooze.</summary>
    public DateTime? SnoozeUntil { get; set; }

    /// <summary>Internal state used to avoid firing the same minute twice.</summary>
    public DateTime LastFired { get; set; } = DateTime.MinValue;

    public string TimeText => $"{Hour:00}:{Minute:00}";
    public string Period => Hour < 12 ? "AM" : "PM";

    public RelayCommand DeleteCommand { get; }

    public AlarmViewModel(
        Guid id,
        int hour,
        int minute,
        string label,
        bool isEnabled,
        Action<AlarmViewModel>? onRemove = null)
    {
        Id = id;
        _hour = hour;
        _minute = minute;
        _label = label;
        _isEnabled = isEnabled;
        _onRemove = onRemove;

        DeleteCommand = new RelayCommand(() => _onRemove?.Invoke(this), () => _onRemove != null);
    }

    public AlarmData ToData() => new()
    {
        Id = Id,
        Hour = Hour,
        Minute = Minute,
        Label = Label,
        IsEnabled = IsEnabled,
        SnoozeMinutes = SnoozeMinutes
    };
}
