using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Qlock.Services;

namespace Qlock.Controls;

public partial class AnalogClock : UserControl
{
    private readonly RotateTransform _hourRot;
    private readonly RotateTransform _minuteRot;
    private readonly RotateTransform _secondRot;
    private bool _rendering;

    public AnalogClock()
    {
        InitializeComponent();

        _hourRot = (RotateTransform)HourHand.RenderTransform;
        _minuteRot = (RotateTransform)MinuteHand.RenderTransform;
        _secondRot = (RotateTransform)SecondHand.RenderTransform;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ThemeManager.ThemeChanged += (_, _) => BuildTicks();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        BuildTicks();

        if (_rendering)
        {
            return;
        }

        // Per-frame updates (~60 fps) give a smooth, realistic sweeping motion
        // instead of a stepped 20 fps tick.
        CompositionTarget.Rendering += OnRendering;
        _rendering = true;

        UpdateHands();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!_rendering)
        {
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _rendering = false;
    }

    private void OnRendering(object? sender, EventArgs e) => UpdateHands();

    private void UpdateHands()
    {
        var now = DateTime.Now;
        double seconds = now.Second + now.Millisecond / 1000.0;
        double minutes = now.Minute + seconds / 60.0;
        double hours = now.Hour % 12 + minutes / 60.0;

        _secondRot.Angle = seconds * 6.0;
        _minuteRot.Angle = minutes * 6.0;
        _hourRot.Angle = hours * 30.0;
    }

    private void BuildTicks()
    {
        TickCanvas.Children.Clear();

        Brush majorBrush = Application.Current.TryFindResource("ClockTickBrush") as Brush ?? Brushes.Gray;
        var minorBrush = new SolidColorBrush(((SolidColorBrush)majorBrush).Color) { Opacity = 0.55 };
        minorBrush.Freeze();

        const double center = 150;
        for (int i = 0; i < 60; i++)
        {
            bool major = i % 5 == 0;
            double angle = i * 6.0 * Math.PI / 180.0;
            double outer = 128;
            double inner = major ? 110 : 118;

            double x1 = center + Math.Sin(angle) * inner;
            double y1 = center - Math.Cos(angle) * inner;
            double x2 = center + Math.Sin(angle) * outer;
            double y2 = center - Math.Cos(angle) * outer;

            TickCanvas.Children.Add(new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = major ? majorBrush : minorBrush,
                StrokeThickness = major ? 3.5 : 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }
    }
}
