using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Qlock.Views;

public partial class DashboardView : UserControl
{
    private readonly DispatcherTimer _timer;
    private bool _weatherRequested;

    public DashboardView()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => UpdateTime();

        Loaded += (_, _) =>
        {
            BuildCalendar();
            UpdateTime();
            _timer.Start();

            if (!_weatherRequested)
            {
                _weatherRequested = true;
                _ = LoadWeatherAsync();
            }
        };
        Unloaded += (_, _) => _timer.Stop();

        BuildCalendar();
        UpdateTime();
    }

    private void UpdateTime()
    {
        var now = DateTime.Now;
        TimeText.Text = now.ToString("HH:mm");
        AmPm.Text = now.ToString("tt");
        SecondsText.Text = ":" + now.ToString("ss");
        DateText.Text = now.ToString("dddd, d MMMM yyyy");

        var offset = DateTimeOffset.Now.Offset;
        TzText.Text = TimeZoneInfo.Local.StandardName;
        TzOffset.Text = "UTC" + (offset < TimeSpan.Zero ? "-" : "+") + offset.Duration().ToString(@"hh\:mm");
        DayNightText.Text = now.Hour >= 6 && now.Hour < 18 ? "☀  Daytime" : "☾  Night";
    }

    private void BuildCalendar()
    {
        CalendarGrid.Children.Clear();
        var now = DateTime.Now;
        MonthText.Text = now.ToString("MMMM yyyy");

        string[] headers = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
        foreach (var header in headers)
        {
            CalendarGrid.Children.Add(new TextBlock
            {
                Text = header,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = Res("TextMutedBrush")
            });
        }

        int lead = ((int)new DateTime(now.Year, now.Month, 1).DayOfWeek + 6) % 7;
        for (int i = 0; i < lead; i++)
        {
            CalendarGrid.Children.Add(new TextBlock());
        }

        int days = DateTime.DaysInMonth(now.Year, now.Month);
        for (int day = 1; day <= days; day++)
        {
            bool today = day == now.Day;
            CalendarGrid.Children.Add(new TextBlock
            {
                Text = day.ToString(),
                FontSize = 11,
                FontWeight = today ? FontWeights.Bold : FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = today ? Res("AccentBrush") : Res("TextBrush")
            });
        }
    }

    private async Task LoadWeatherAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            const string url = "https://api.open-meteo.com/v1/forecast?latitude=41.01&longitude=28.97&current_weather=true";
            string json = await http.GetStringAsync(url);

            using var doc = JsonDocument.Parse(json);
            var current = doc.RootElement.GetProperty("current_weather");
            double temperature = current.GetProperty("temperature").GetDouble();
            int code = current.GetProperty("weathercode").GetInt32();

            WeatherTemp.Text = $"{Math.Round(temperature)}°";
            WeatherDesc.Text = "Istanbul · " + DescribeWeather(code);
        }
        catch
        {
            WeatherTemp.Text = "—";
            WeatherDesc.Text = "Istanbul (offline)";
        }
    }

    private static string DescribeWeather(int code) => code switch
    {
        0 => "Clear sky",
        1 or 2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Fog",
        >= 51 and <= 67 => "Rain",
        >= 71 and <= 77 => "Snow",
        >= 80 and <= 82 => "Showers",
        >= 95 => "Thunderstorm",
        _ => "—"
    };

    private static Brush Res(string key)
        => Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
}
