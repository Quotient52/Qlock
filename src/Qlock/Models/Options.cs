using System.Windows.Media;

namespace Qlock.Models;

public class ThemeOption
{
    public string Key { get; }
    public string DisplayName { get; }
    public SolidColorBrush Swatch { get; }

    public ThemeOption(string key, string displayName, string swatchHex)
    {
        Key = key;
        DisplayName = displayName;
        Swatch = new SolidColorBrush((Color)ColorConverter.ConvertFromString(swatchHex));
        Swatch.Freeze();
    }
}

public class FontOption
{
    public string Key { get; }
    public string DisplayName { get; }
    public string Category { get; }
    public FontFamily Family { get; }

    public FontOption(string key, string displayName, string category, FontFamily family)
    {
        Key = key;
        DisplayName = displayName;
        Category = category;
        Family = family;
    }
}

public class SoundThemeOption
{
    public string Key { get; }
    public string DisplayName { get; }

    public SoundThemeOption(string key, string displayName)
    {
        Key = key;
        DisplayName = displayName;
    }
}
