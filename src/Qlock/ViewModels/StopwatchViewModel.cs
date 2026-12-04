using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Threading;
using Qlock.Models;

namespace Qlock.ViewModels;

public class StopwatchViewModel : ObservableObject, IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();

    public ObservableCollection<LapModel> Laps { get; } = new();

    private string _elapsedText = "00:00:00.00";
    public string ElapsedText { get => _elapsedText; private set => Set(ref _elapsedText, value); }

    private bool _isRunning;
    public bool IsRunning { get => _isRunning; private set => Set(ref _isRunning, value); }

    public TimeSpan Elapsed => _stopwatch.Elapsed;
    public string StartStopText => IsRunning ? "Stop" : Elapsed > TimeSpan.Zero ? "Resume" : "Start";

    public RelayCommand StartStopCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand LapCommand { get; }

    public StopwatchViewModel()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _timer.Tick += (_, _) => Update();

        StartStopCommand = new RelayCommand(Toggle);
        ResetCommand = new RelayCommand(Reset);
        LapCommand = new RelayCommand(Lap);

        _timer.Start();
    }

    private void Toggle()
    {
        if (_stopwatch.IsRunning)
        {
            _stopwatch.Stop();
        }
        else
        {
            _stopwatch.Start();
        }

        IsRunning = _stopwatch.IsRunning;
        Update();
    }

    private void Reset()
    {
        _stopwatch.Reset();
        Laps.Clear();
        IsRunning = false;
        ElapsedText = Format(_stopwatch.Elapsed);
        OnPropertyChanged(nameof(StartStopText));
    }

    private void Lap()
    {
        var total = _stopwatch.Elapsed;
        var last = Laps.Count == 0 ? TimeSpan.Zero : Laps[^1].TotalAtLap;
        var delta = total - last;

        Laps.Add(new LapModel
        {
            Number = Laps.Count + 1,
            LapDelta = delta,
            TotalAtLap = total,
            LapTime = Format(delta),
            TotalTime = Format(total)
        });
    }

    private void Update()
    {
        ElapsedText = Format(_stopwatch.Elapsed);
        OnPropertyChanged(nameof(StartStopText));
    }

    private static string Format(TimeSpan t)
        => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";

    public void Dispose() => _timer.Stop();
}
