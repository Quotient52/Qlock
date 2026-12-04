using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Qlock.ViewModels;

namespace Qlock;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;
    private bool _isExiting;
    private WindowState _stateBeforeFullScreen = WindowState.Normal;

    public MainWindow()
    {
        InitializeComponent();
        LoadWindowIcon();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => RestoreWindowBounds();
    }

    private void LoadWindowIcon()
    {
        try
        {
            var info = Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/icon.ico"));

            if (info?.Stream != null)
            {
                using (info.Stream)
                {
                    Icon = BitmapFrame.Create(info.Stream);
                }
            }
        }
        catch
        {
            // The executable icon (ApplicationIcon) is still used by the shell.
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = e.NewValue as MainViewModel;

        if (_viewModel != null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            ShowContent(_viewModel.SelectedNavItem.View, animate: false);
            ApplyFullScreen(_viewModel.IsFullScreen);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedNavItem) && _viewModel != null)
        {
            ShowContent(_viewModel.SelectedNavItem.View, animate: true);
        }
        else if (e.PropertyName == nameof(MainViewModel.IsFullScreen) && _viewModel != null)
        {
            ApplyFullScreen(_viewModel.IsFullScreen);
        }
    }

    private void ShowContent(object content, bool animate)
    {
        if (ReferenceEquals(ContentHost.Content, content))
        {
            return;
        }

        if (!animate || ContentHost.Content == null)
        {
            ContentHost.Content = content;
            return;
        }

        var current = ContentHost.Content as UIElement;
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        fadeOut.Completed += (_, _) =>
        {
            ContentHost.Content = content;
            AnimateIn(content as UIElement);
        };

        if (current != null)
        {
            current.BeginAnimation(OpacityProperty, fadeOut);
        }
        else
        {
            ContentHost.Content = content;
            AnimateIn(content as UIElement);
        }
    }

    private static void AnimateIn(UIElement? view)
    {
        if (view == null) return;

        view.Opacity = 0;
        var translate = new TranslateTransform(0, 18);
        view.RenderTransform = translate;

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slide = new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        view.BeginAnimation(OpacityProperty, fade);
        translate.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void RestoreWindowBounds()
    {
        var s = App.Settings.Current;
        if (double.IsNaN(s.WindowLeft) || s.WindowWidth < MinWidth || s.WindowHeight < MinHeight)
        {
            return;
        }

        if (_viewModel?.IsFullScreen == true)
        {
            return;
        }

        double vLeft = SystemParameters.VirtualScreenLeft;
        double vTop = SystemParameters.VirtualScreenTop;
        double vRight = vLeft + SystemParameters.VirtualScreenWidth;
        double vBottom = vTop + SystemParameters.VirtualScreenHeight;

        if (s.WindowLeft < vLeft - 40 || s.WindowTop < vTop - 40 ||
            s.WindowLeft > vRight - 120 || s.WindowTop > vBottom - 120)
        {
            return;
        }

        Left = s.WindowLeft;
        Top = s.WindowTop;
        Width = s.WindowWidth;
        Height = s.WindowHeight;

        if (s.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void SaveWindowBounds()
    {
        var s = App.Settings.Current;
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;

        if (bounds.Width < MinWidth || bounds.Height < MinHeight)
        {
            return;
        }

        s.WindowLeft = bounds.Left;
        s.WindowTop = bounds.Top;
        s.WindowWidth = bounds.Width;
        s.WindowHeight = bounds.Height;
        s.WindowMaximized = WindowState == WindowState.Maximized;
        App.Settings.Save();
    }

    private void ApplyFullScreen(bool full)
    {
        if (full)
        {
            if (WindowState != WindowState.Maximized)
            {
                _stateBeforeFullScreen = WindowState;
            }

            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = _stateBeforeFullScreen == WindowState.Minimized
                ? WindowState.Normal
                : _stateBeforeFullScreen;
        }
    }

    private void FullScreen_Click(object sender, RoutedEventArgs e) => ToggleFullScreen();

    private void ExitFullScreen_Click(object sender, RoutedEventArgs e) => SetFullScreen(false);

    private void ToggleFullScreen()
    {
        if (_viewModel != null)
        {
            _viewModel.IsFullScreen = !_viewModel.IsFullScreen;
        }
    }

    private void SetFullScreen(bool value)
    {
        if (_viewModel != null)
        {
            _viewModel.IsFullScreen = value;
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Key == Key.F11)
        {
            ToggleFullScreen();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && _viewModel?.IsFullScreen == true)
        {
            SetFullScreen(false);
            e.Handled = true;
            return;
        }

        if (_viewModel != null && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.N)
            {
                _viewModel.NavigateTo("timers");
                _viewModel.Timers.AddNew();
                e.Handled = true;
            }
            else if (e.Key == Key.L)
            {
                _viewModel.Stopwatch.LapCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        MaxButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";

        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        SaveWindowBounds();

        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
        }
    }

    public void ExitApplication()
    {
        _isExiting = true;
        Application.Current.Shutdown();
    }
}
