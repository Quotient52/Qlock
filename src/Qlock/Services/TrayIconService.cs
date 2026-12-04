using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using Qlock.ViewModels;

namespace Qlock.Services;

/// <summary>
/// Owns the system-tray icon and its context menu. Uses the WinForms
/// NotifyIcon for maximum reliability when the window is hidden.
/// </summary>
public class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Window _window;
    private readonly MainViewModel _viewModel;

    public TrayIconService(Window window, MainViewModel viewModel)
    {
        _window = window;
        _viewModel = viewModel;

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "Qlock — Modern Clock",
            Visible = true
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Qlock", null, (_, _) => ShowWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("New Timer", null, (_, _) => NewTimer());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Exit());

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => ShowWindow();
    }

    private static Icon LoadIcon()
    {
        try
        {
            var info = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/icon.ico"));
            if (info?.Stream != null)
            {
                using (info.Stream)
                {
                    return new Icon(info.Stream);
                }
            }
        }
        catch
        {
            // Fall through to the default icon.
        }

        return SystemIcons.Application;
    }

    private void ShowWindow()
    {
        _window.Show();
        _window.WindowState = _viewModel.IsFullScreen ? WindowState.Maximized : WindowState.Normal;
        _window.Activate();
    }

    private void NewTimer()
    {
        ShowWindow();
        _viewModel.NavigateTo("timers");
        _viewModel.Timers.AddNew();
    }

    private void Exit()
    {
        if (_window is MainWindow mainWindow)
        {
            mainWindow.ExitApplication();
        }
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
