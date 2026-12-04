using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Qlock.Views;

public partial class FocusView : UserControl
{
    private enum PomodoroMode { Focus, Short, Long }

    private static readonly TimeSpan FocusLength = TimeSpan.FromMinutes(25);
    private static readonly TimeSpan ShortLength = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LongLength = TimeSpan.FromMinutes(15);

    private readonly DispatcherTimer _timer;
    private PomodoroMode _mode = PomodoroMode.Focus;
    private TimeSpan _total = FocusLength;
    private TimeSpan _remaining = FocusLength;
    private DateTime? _target;
    private bool _running;
    private bool _ready;

    public FocusView()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();

        SetMode(PomodoroMode.Focus);
        _ready = true;
    }

    private static TimeSpan LengthOf(PomodoroMode mode) => mode switch
    {
        PomodoroMode.Short => ShortLength,
        PomodoroMode.Long => LongLength,
        _ => FocusLength
    };

    private void SetMode(PomodoroMode mode)
    {
        _mode = mode;
        _total = LengthOf(mode);
        _remaining = _total;
        _running = false;
        _target = null;
        StartButton.Content = "Start";
        ModeLabel.Text = mode switch
        {
            PomodoroMode.Short => "SHORT BREAK",
            PomodoroMode.Long => "LONG BREAK",
            _ => "FOCUS"
        };
        UpdateDisplay(_remaining);
    }

    private void Tick()
    {
        if (!_running || !_target.HasValue)
        {
            return;
        }

        var rem = _target.Value - DateTime.Now;
        if (rem <= TimeSpan.Zero)
        {
            _running = false;
            _target = null;
            _remaining = TimeSpan.Zero;
            UpdateDisplay(TimeSpan.Zero);
            App.Audio.PlayChime();

            var next = _mode == PomodoroMode.Focus ? PomodoroMode.Short : PomodoroMode.Focus;
            SetMode(next);
            SyncModeButtons();
            return;
        }

        _remaining = rem;
        UpdateDisplay(rem);
    }

    private void UpdateDisplay(TimeSpan remaining)
    {
        TimeText.Text = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";

        double fraction = _total.TotalSeconds <= 0
            ? 0
            : Math.Clamp(remaining.TotalSeconds / _total.TotalSeconds, 0, 1);
        UpdateRing(fraction);
    }

    private void UpdateRing(double fraction)
    {
        const double radius = 140;
        const double cx = 150;
        const double cy = 150;
        double sweep = fraction * 360.0;

        var figure = new PathFigure { StartPoint = PointOnCircle(cx, cy, radius, 0), IsClosed = false };

        if (fraction >= 0.999)
        {
            figure.Segments.Add(new ArcSegment(PointOnCircle(cx, cy, radius, 180), new Size(radius, radius), 0, true, SweepDirection.Clockwise, true));
            figure.Segments.Add(new ArcSegment(PointOnCircle(cx, cy, radius, 360), new Size(radius, radius), 0, true, SweepDirection.Clockwise, true));
        }
        else if (fraction > 0.001)
        {
            figure.Segments.Add(new ArcSegment(PointOnCircle(cx, cy, radius, sweep), new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true));
        }

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        RingPath.Data = geometry;
    }

    private static Point PointOnCircle(double cx, double cy, double r, double angleDegrees)
    {
        double rad = angleDegrees * Math.PI / 180.0;
        return new Point(cx + r * Math.Sin(rad), cy - r * Math.Cos(rad));
    }

    private void StartPause_Click(object sender, RoutedEventArgs e)
    {
        if (_running)
        {
            _remaining = _target.HasValue ? Max(TimeSpan.Zero, _target.Value - DateTime.Now) : _remaining;
            _target = null;
            _running = false;
            StartButton.Content = "Resume";
            UpdateDisplay(_remaining);
        }
        else
        {
            if (_remaining <= TimeSpan.Zero)
            {
                _remaining = _total;
            }

            _target = DateTime.Now + _remaining;
            _running = true;
            StartButton.Content = "Pause";
            _timer.Start();
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => SetMode(_mode);

    private void Skip_Click(object sender, RoutedEventArgs e)
    {
        SetMode(_mode == PomodoroMode.Focus ? PomodoroMode.Short : PomodoroMode.Focus);
        SyncModeButtons();
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready)
        {
            return;
        }

        if (FocusMode.IsChecked == true) SetMode(PomodoroMode.Focus);
        else if (ShortMode.IsChecked == true) SetMode(PomodoroMode.Short);
        else if (LongMode.IsChecked == true) SetMode(PomodoroMode.Long);
    }

    private void SyncModeButtons()
    {
        FocusMode.IsChecked = _mode == PomodoroMode.Focus;
        ShortMode.IsChecked = _mode == PomodoroMode.Short;
        LongMode.IsChecked = _mode == PomodoroMode.Long;
    }

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
