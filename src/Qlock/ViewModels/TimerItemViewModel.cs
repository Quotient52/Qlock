using System.Windows.Input;
using Qlock.Models;

namespace Qlock.ViewModels;

public class TimerItemViewModel : ObservableObject
{
    private readonly Action<TimerItemViewModel> _onComplete;
    private readonly Action<TimerItemViewModel> _onRemove;

    public Guid Id { get; }
    public TimeSpan TotalDuration { get; private set; }
    public TimeSpan Remaining { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsCompleted { get; private set; }
    public double Progress { get; private set; } = 1;

    private string _name;
    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    private bool _isFullScreen;
    public bool IsFullScreen
    {
        get => _isFullScreen;
        set => Set(ref _isFullScreen, value);
    }

    public string RemainingText => FormatTimeSpan(Remaining);
    public string ToggleText => IsRunning ? "Pause" : IsPaused ? "Resume" : "Start";

    private DateTime? _target;

    public ICommand ToggleCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }

    public TimerItemViewModel(
        Guid id,
        string name,
        TimeSpan duration,
        Action<TimerItemViewModel> onComplete,
        Action<TimerItemViewModel> onRemove)
    {
        Id = id;
        _name = name;
        TotalDuration = duration;
        Remaining = duration;
        _onComplete = onComplete;
        _onRemove = onRemove;

        ToggleCommand = new RelayCommand(Toggle);
        ResetCommand = new RelayCommand(Reset);
        RemoveCommand = new RelayCommand(() => _onRemove(this));
        IncreaseCommand = new RelayCommand(() => AddDuration(TimeSpan.FromMinutes(1)));
        DecreaseCommand = new RelayCommand(() => AddDuration(TimeSpan.FromMinutes(-1)));
    }

    public void Start()
    {
        if (IsRunning) return;
        _target = DateTime.Now + Remaining;
        IsRunning = true;
        IsPaused = false;
        IsCompleted = false;
        Notify();
    }

    public void Pause()
    {
        if (!IsRunning) return;
        var remaining = _target!.Value - DateTime.Now;
        Remaining = remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        IsRunning = false;
        IsPaused = true;
        _target = null;
        Notify();
    }

    private void Toggle()
    {
        if (IsRunning) Pause();
        else Start();
    }

    public void Reset()
    {
        Remaining = TotalDuration;
        IsRunning = false;
        IsPaused = false;
        IsCompleted = false;
        _target = null;
        Progress = 1;
        Notify();
    }

    /// <summary>Adds (or subtracts) time from the timer, shrinking to a 10 s minimum.</summary>
    public void AddDuration(TimeSpan delta)
    {
        var newTotal = TotalDuration + delta;
        if (newTotal < TimeSpan.FromSeconds(10))
        {
            newTotal = TimeSpan.FromSeconds(10);
        }

        var actual = newTotal - TotalDuration;
        if (actual == TimeSpan.Zero)
        {
            return;
        }

        TotalDuration = newTotal;
        Remaining += actual;
        if (Remaining < TimeSpan.Zero)
        {
            Remaining = TimeSpan.Zero;
        }

        if (IsRunning && _target.HasValue)
        {
            _target = _target.Value + actual;
        }

        Progress = TotalDuration <= TimeSpan.Zero ? 0 : Remaining.TotalSeconds / TotalDuration.TotalSeconds;
        Notify();
    }

    public void Tick()
    {
        if (!IsRunning) return;

        var remaining = _target!.Value - DateTime.Now;
        if (remaining <= TimeSpan.Zero)
        {
            Remaining = TimeSpan.Zero;
            IsRunning = false;
            IsPaused = false;
            IsCompleted = true;
            _target = null;
            Progress = 0;
            Notify();
            _onComplete(this);
        }
        else
        {
            Remaining = remaining;
            Progress = TotalDuration <= TimeSpan.Zero
                ? 0
                : Remaining.TotalSeconds / TotalDuration.TotalSeconds;
            OnPropertyChanged(nameof(RemainingText));
            OnPropertyChanged(nameof(Progress));
        }
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(Remaining));
        OnPropertyChanged(nameof(RemainingText));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(ToggleText));
    }

    public static string FormatTimeSpan(TimeSpan t)
    {
        if (t.Ticks < 0) t = TimeSpan.Zero;
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes:00}:{t.Seconds:00}";
    }

    public TimerData ToData() => new()
    {
        Id = Id,
        Name = Name,
        Hours = TotalDuration.Hours,
        Minutes = TotalDuration.Minutes,
        Seconds = TotalDuration.Seconds
    };
}
