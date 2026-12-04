using System.Globalization;
using System.IO;
using System.Windows.Media;
using Qlock.Models;

namespace Qlock.Services;

/// <summary>
/// Provides the switchable clock fonts (Luxury / Clean / Pixel) plus any
/// custom fonts dropped into the application's "Fonts" folder.
/// </summary>
public class FontManager
{
    public IReadOnlyList<FontOption> Options => _options;

    private readonly List<FontOption> _options = new();

    public FontManager()
    {
        // Three guaranteed built-in families (always present on Windows).
        _options.Add(new FontOption("luxury", "Luxury", "Serif", new FontFamily("Georgia")));
        _options.Add(new FontOption("clean", "Clean", "Sans-serif", new FontFamily("Segoe UI")));
        _options.Add(new FontOption("pixel", "Pixel", "Monospace", new FontFamily("Consolas")));

        LoadCustomFonts();
    }

    public FontOption Resolve(string? key)
    {
        return _options.FirstOrDefault(o => string.Equals(o.Key, key, StringComparison.OrdinalIgnoreCase))
               ?? _options[0];
    }

    private void LoadCustomFonts()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Fonts");
        if (!Directory.Exists(dir))
        {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(dir, "*.ttf")
                     .Concat(Directory.EnumerateFiles(dir, "*.otf")))
        {
            try
            {
                var directoryUri = new Uri(
                    Path.GetDirectoryName(path) + Path.DirectorySeparatorChar, UriKind.Absolute);

                string? familyName;
                var glyph = new GlyphTypeface(new Uri(path, UriKind.Absolute));
                if (!glyph.FamilyNames.TryGetValue(new CultureInfo("en-us"), out familyName))
                {
                    familyName = glyph.FamilyNames.Count > 0
                        ? glyph.FamilyNames.First().Value
                        : Path.GetFileNameWithoutExtension(path);
                }

                var family = new FontFamily(directoryUri, $"./{Path.GetFileName(path)}#{familyName}");
                _options.Add(new FontOption("custom:" + familyName, $"{familyName} (Custom)", "Custom", family));
            }
            catch
            {
                // Best-effort: skip any font that cannot be loaded.
            }
        }
    }
}
