using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GameShelf.App.Controls.Glass;

/// <summary>
/// Sidebar navigation row. Supports a line or filled icon, an optional colour dot
/// for collection groups, a trailing count and a proper selected state.
/// </summary>
public class GlassNavigationItem : Button
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon),
            typeof(Geometry),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty TrailingTextProperty =
        DependencyProperty.Register(
            nameof(TrailingText),
            typeof(string),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty DotBrushProperty =
        DependencyProperty.Register(
            nameof(DotBrush),
            typeof(Brush),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty IconFilledProperty =
        DependencyProperty.Register(
            nameof(IconFilled),
            typeof(bool),
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(false));

    static GlassNavigationItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassNavigationItem),
            new FrameworkPropertyMetadata(typeof(GlassNavigationItem)));
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public string TrailingText
    {
        get => (string)GetValue(TrailingTextProperty);
        set => SetValue(TrailingTextProperty, value);
    }

    public Brush? DotBrush
    {
        get => (Brush?)GetValue(DotBrushProperty);
        set => SetValue(DotBrushProperty, value);
    }

    public bool IconFilled
    {
        get => (bool)GetValue(IconFilledProperty);
        set => SetValue(IconFilledProperty, value);
    }
}
