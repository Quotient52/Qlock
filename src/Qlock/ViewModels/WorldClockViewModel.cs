using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace Qlock.ViewModels;

public class CityClock : ObservableObject
{
    public string City { get; }
    public string Country { get; }
    public string TimeZoneId { get; }

    private string _time = "--:--";
    public string Time { get => _time; private set => Set(ref _time, value); }

    private string _date = "";
    public string Date { get => _date; private set => Set(ref _date, value); }

    private string _offset = "";
    public string Offset { get => _offset; private set => Set(ref _offset, value); }

    private string _dayNight = "☀";
    public string DayNight { get => _dayNight; private set => Set(ref _dayNight, value); }

    public CityClock(string city, string country, string timeZoneId)
    {
        City = city;
        Country = country;
        TimeZoneId = timeZoneId;
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
            var now = TimeZoneInfo.ConvertTime(DateTimeOffset.Now, tz);

            Time = now.ToString("HH:mm:ss");
            Date = now.ToString("ddd, MMM d");

            double off = tz.GetUtcOffset(DateTime.UtcNow).TotalHours;
            Offset = "UTC" + (off >= 0 ? "+" : string.Empty) + off.ToString("0.#");

            DayNight = now.Hour >= 6 && now.Hour < 18 ? "☀" : "☾";
        }
        catch
        {
            Time = "--:--";
            Date = string.Empty;
            Offset = string.Empty;
        }
    }
}

public class WorldClockViewModel : ObservableObject, IDisposable
{
    public ObservableCollection<CityClock> Cities { get; } = new();

    private readonly DispatcherTimer _timer;

    public WorldClockViewModel()
    {
        Cities.Add(new CityClock("London", "United Kingdom", "GMT Standard Time"));
        Cities.Add(new CityClock("New York", "United States", "Eastern Standard Time"));
        Cities.Add(new CityClock("Los Angeles", "United States", "Pacific Standard Time"));
        Cities.Add(new CityClock("Paris", "France", "Romance Standard Time"));
        Cities.Add(new CityClock("Istanbul", "Türkiye", "Turkey Standard Time"));
        Cities.Add(new CityClock("Dubai", "UAE", "Arabian Standard Time"));
        Cities.Add(new CityClock("Tokyo", "Japan", "Tokyo Standard Time"));
        Cities.Add(new CityClock("Sydney", "Australia", "AUS Eastern Standard Time"));

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            foreach (var city in Cities)
            {
                city.Refresh();
            }
        };
        _timer.Start();
    }

    public void Dispose() => _timer.Stop();
}
