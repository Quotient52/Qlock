using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Qlock.ViewModels;

namespace Qlock.Views;

public partial class ClockView : UserControl
{
    private bool _ready;

    public ClockView()
    {
        InitializeComponent();
        Loaded += OnLoaded;

        var blink = new DoubleAnimation(1, 0.15, TimeSpan.FromSeconds(1))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };

        Colon1.BeginAnimation(OpacityProperty, blink);
        Colon2.BeginAnimation(OpacityProperty, blink);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ClockViewModel vm)
        {
            bool analog = vm.IsAnalog;

            if (analog) AnalogToggle.IsChecked = true;
            else DigitalToggle.IsChecked = true;

            AnalogPanel.Visibility = analog ? Visibility.Visible : Visibility.Collapsed;
            AnalogPanel.Opacity = 1;
            DigitalPanel.Visibility = analog ? Visibility.Collapsed : Visibility.Visible;
            DigitalPanel.Opacity = 1;
        }

        _ready = true;
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;

        bool analog = AnalogToggle.IsChecked == true;
        if (DataContext is ClockViewModel vm) vm.IsAnalog = analog;

        AnimatePanel(AnalogPanel, analog);
        AnimatePanel(DigitalPanel, !analog);
    }

    private static void AnimatePanel(FrameworkElement panel, bool show)
    {
        if (show)
        {
            panel.Visibility = Visibility.Visible;
            panel.Opacity = 0;

            var translate = new TranslateTransform(0, 16);
            panel.RenderTransform = translate;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var slide = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            panel.BeginAnimation(OpacityProperty, fade);
            translate.BeginAnimation(TranslateTransform.YProperty, slide);
        }
        else
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            fade.Completed += (_, _) => panel.Visibility = Visibility.Collapsed;
            panel.BeginAnimation(OpacityProperty, fade);
        }
    }
}
