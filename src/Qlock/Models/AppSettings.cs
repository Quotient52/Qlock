namespace Qlock.Models;

/// <summary>Root object persisted to %APPDATA%\Qlock\settings.json.</summary>
public class AppSettingsData
{
    public string Theme { get; set; } = "dark";
    public string Font { get; set; } = "luxury";
    public string ClockMode { get; set; } = "analog";

    public bool SoundEnabled { get; set; } = true;
    public string SoundTheme { get; set; } = "chime";
    public int Volume { get; set; } = 80;

    public bool LaunchOnStartup { get; set; } = false;
    public bool FullScreenOnStart { get; set; } = false;
    public bool AutoUpdateCheck { get; set; } = true;

    // Persisted window placement (NaN = not set yet).
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = 980;
    public double WindowHeight { get; set; } = 660;
    public bool WindowMaximized { get; set; } = false;

    public List<AlarmData> Alarms { get; set; } = new();
    public List<TimerData> Timers { get; set; } = new();
}

public class AlarmData
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Hour { get; set; } = 7;
    public int Minute { get; set; } = 0;
    public string Label { get; set; } = "Alarm";
    public bool IsEnabled { get; set; } = true;
    public int SnoozeMinutes { get; set; } = 5;
}

public class TimerData
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Timer";
    public int Hours { get; set; } = 0;
    public int Minutes { get; set; } = 5;
    public int Seconds { get; set; } = 0;
}
