using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GameShelf.App.Controls.Glass;

/// <summary>
/// Base translucent glass surface used by every elevated container.
/// The shadow is applied to the background chrome only, so text stays crisp.
/// </summary>
public class GlassPanel : ContentControl
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(GlassPanel),
            new FrameworkPropertyMetadata(new CornerRadius(22)));

    public static readonly DependencyProperty ShadowProperty =
        DependencyProperty.Register(
            nameof(Shadow),
            typeof(Effect),
            typeof(GlassPanel),
            new FrameworkPropertyMetadata(null));

    static GlassPanel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassPanel),
            new FrameworkPropertyMetadata(typeof(GlassPanel)));
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Effect? Shadow
    {
        get => (Effect?)GetValue(ShadowProperty);
        set => SetValue(ShadowProperty, value);
    }
}
