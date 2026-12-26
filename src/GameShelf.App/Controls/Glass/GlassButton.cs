using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GameShelf.App.Controls.Glass;

public enum GlassButtonAppearance
{
    Primary,
    Ghost,
    Icon,
    Link
}

/// <summary>
/// Button with the glass design-system appearances. One template serves every
/// appearance; the style switches colours, metrics and elevation.
/// </summary>
public class GlassButton : Button
{
    public static readonly DependencyProperty AppearanceProperty =
        DependencyProperty.Register(
            nameof(Appearance),
            typeof(GlassButtonAppearance),
            typeof(GlassButton),
            new FrameworkPropertyMetadata(GlassButtonAppearance.Primary));

    public static readonly DependencyProperty ShadowProperty =
        DependencyProperty.Register(
            nameof(Shadow),
            typeof(Effect),
            typeof(GlassButton),
            new FrameworkPropertyMetadata(null));

    static GlassButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassButton),
            new FrameworkPropertyMetadata(typeof(GlassButton)));
    }

    public GlassButtonAppearance Appearance
    {
        get => (GlassButtonAppearance)GetValue(AppearanceProperty);
        set => SetValue(AppearanceProperty, value);
    }

    public Effect? Shadow
    {
        get => (Effect?)GetValue(ShadowProperty);
        set => SetValue(ShadowProperty, value);
    }
}
