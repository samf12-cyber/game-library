using System.Windows;

namespace GlassVariants.Theme;

/// <summary>
/// Swaps the active variant dictionary at runtime. The shared dictionaries stay
/// loaded, so only the palette, glass material and elevation tokens change.
/// </summary>
public static class ThemeManager
{
    private static ResourceDictionary? _current;

    public static GlassVariant Current { get; private set; } = GlassVariant.Soft;

    public static void Apply(GlassVariant variant, ResourceDictionary target)
    {
        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"Resources/Themes/{variant.ResourceName()}.xaml", UriKind.Relative)
        };

        if (_current is not null)
        {
            target.MergedDictionaries.Remove(_current);
        }

        target.MergedDictionaries.Add(dictionary);
        _current = dictionary;
        Current = variant;
    }
}
