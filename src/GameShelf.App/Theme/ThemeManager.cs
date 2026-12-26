using System.Windows;

namespace GameShelf.App.Theme;

/// <summary>
/// Swaps the active glass variant dictionary at runtime. The shared
/// (theme-neutral) dictionaries stay loaded, so only the palette, glass
/// material and elevation tokens change.
///
/// The production shell merges the glass dictionaries into
/// <c>MainWindow.Resources</c> only (not <c>Application.Resources</c>), so the
/// glass keys that collide with the legacy production tokens
/// (e.g. <c>SurfaceBrush</c>, <c>TextPrimaryBrush</c>, <c>PageTitleTextStyle</c>)
/// win inside the glass-themed window without silently restyling the rest of
/// the application. Callers therefore pass the window's resource dictionary
/// as <paramref name="target"/>.
/// </summary>
public static class ThemeManager
{
    private static ResourceDictionary? _current;
    private static ResourceDictionary? _currentTarget;

    public static GlassVariant Current { get; private set; } = GlassVariant.Soft;

    public static void Apply(GlassVariant variant, ResourceDictionary target)
    {
        ArgumentNullException.ThrowIfNull(target);

        // Absolute pack URI: unambiguous regardless of which dictionary the
        // theme is merged into (a relative URI would resolve against the
        // merging XAML file's folder, e.g. Views/).
        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/Resources/Glass/Themes/{variant.ResourceName()}.xaml",
                UriKind.Absolute)
        };

        if (_current is not null && _currentTarget is not null)
        {
            _currentTarget.MergedDictionaries.Remove(_current);
        }

        target.MergedDictionaries.Add(dictionary);
        _current = dictionary;
        _currentTarget = target;
        Current = variant;
    }

    /// <summary>
    /// Applies a variant to a secondary window (for example a dialog)
    /// without stealing the tracked dictionary from the main shell.
    /// </summary>
    public static void ApplyToAdditionalTarget(GlassVariant variant, ResourceDictionary target)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/Resources/Glass/Themes/{variant.ResourceName()}.xaml",
                UriKind.Absolute)
        });
    }
}
