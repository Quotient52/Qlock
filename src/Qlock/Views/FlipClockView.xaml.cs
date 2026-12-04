using System.Windows.Controls;
using System.Windows.Threading;

namespace Qlock.Views;

public partial class FlipClockView : UserControl
{
    private readonly DispatcherTimer _timer;

    public FlipClockView()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => UpdateTime();

        Loaded += (_, _) =>
        {
            UpdateTime();
            _timer.Start();
        };
        Unloaded += (_, _) => _timer.Stop();

        UpdateTime();
    }

    private void UpdateTime()
    {
        var now = DateTime.Now;

        string hh = now.ToString("HH");
        string mm = now.ToString("mm");
        string ss = now.ToString("ss");

        H1.Value = hh[0].ToString();
        H2.Value = hh[1].ToString();
        M1.Value = mm[0].ToString();
        M2.Value = mm[1].ToString();
        S1.Value = ss[0].ToString();
        S2.Value = ss[1].ToString();

        DateText.Text = now.ToString("dddd, MMMM d, yyyy");
    }
}
