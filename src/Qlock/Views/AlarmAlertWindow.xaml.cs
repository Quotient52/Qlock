using System.Windows;
using Qlock.Services;
using Qlock.ViewModels;

namespace Qlock.Views;

public partial class AlarmAlertWindow : Window
{
    private readonly AlarmViewModel _alarm;
    private readonly AudioService _audio;

    public AlarmAlertWindow(AlarmViewModel alarm, AudioService audio)
    {
        InitializeComponent();

        _alarm = alarm;
        _audio = audio;

        TimeText.Text = alarm.TimeText;
        LabelText.Text = alarm.Label;
        SnoozeButton.Content = $"Snooze {alarm.SnoozeMinutes} min";
    }

    private void Snooze_Click(object sender, RoutedEventArgs e)
    {
        _alarm.SnoozeUntil = DateTime.Now.AddMinutes(_alarm.SnoozeMinutes);
        _audio.Stop();
        Close();
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        _audio.Stop();
        Close();
    }
}
