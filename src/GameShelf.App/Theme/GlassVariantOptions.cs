namespace GameShelf.App.Theme;

/// <summary>
/// DI-friendly wrapper for the initial glass variant (enums cannot be
/// registered directly as singleton services). A command-line variant wins
/// over the persisted setting; otherwise App startup fills
/// <see cref="InitialVariant"/> from ISettingsService before resolving the
/// shell, defaulting to Soft when no setting exists.
/// </summary>
public sealed class GlassVariantOptions(GlassVariant initialVariant, bool hasExplicitVariant = false)
{
    public GlassVariant InitialVariant { get; set; } = initialVariant;

    public bool HasExplicitVariant { get; } = hasExplicitVariant;
}
