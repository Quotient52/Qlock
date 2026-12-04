using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Qlock.Controls;

public partial class FlipDigit : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(FlipDigit),
        new PropertyMetadata("0", OnValueChanged));

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private bool _busy;

    public FlipDigit() => InitializeComponent();

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((FlipDigit)d).AnimateTo((string)e.NewValue);

    private void AnimateTo(string newValue)
    {
        if (DigitText.Text == newValue)
        {
            return;
        }

        if (_busy)
        {
            DigitText.Text = newValue;
            return;
        }

        _busy = true;
        var half = TimeSpan.FromMilliseconds(120);

        var down = new DoubleAnimation(1, 0, half)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        down.Completed += (_, _) =>
        {
            DigitText.Text = newValue;
            var up = new DoubleAnimation(0, 1, half)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            up.Completed += (_, _) => _busy = false;
            FlipScale.BeginAnimation(ScaleTransform.ScaleYProperty, up);
        };

        FlipScale.BeginAnimation(ScaleTransform.ScaleYProperty, down);
    }
}
