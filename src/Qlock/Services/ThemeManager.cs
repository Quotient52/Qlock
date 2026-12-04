using System.Windows;

namespace Qlock.Services;

/// <summary>
/// Applies and hot-swaps the active color theme at runtime.
/// </summary>
public static class ThemeManager
{
    public static event EventHandler? ThemeChanged;

    public static string CurrentTheme { get; private set; } = "dark";

    private static ResourceDictionary? _currentDictionary;

    public static void ApplyTheme(string key)
    {
        CurrentTheme = key?.ToLowerInvariant() ?? "dark";

        var file = CurrentTheme switch
        {
            "light" => "Themes/Light.xaml",
            "luxury" => "Themes/Luxury.xaml",
            _ => "Themes/Dark.xaml",
        };

        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Qlock;component/{file}", UriKind.Absolute)
        };

        var merged = Application.Current.Resources.MergedDictionaries;

        if (_currentDictionary != null)
        {
            merged.Remove(_currentDictionary);
        }

        merged.Insert(0, dictionary);
        _currentDictionary = dictionary;

        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }
}
