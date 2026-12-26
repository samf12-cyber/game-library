using System.Windows;
using System.Windows.Controls;

namespace GameShelf.App.Controls.Glass;

/// <summary>
/// Search input with an inline icon, placeholder and optional shortcut hint.
/// </summary>
public class GlassSearchBox : TextBox
{
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(GlassSearchBox),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShortcutTextProperty =
        DependencyProperty.Register(
            nameof(ShortcutText),
            typeof(string),
            typeof(GlassSearchBox),
            new FrameworkPropertyMetadata(string.Empty));

    static GlassSearchBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassSearchBox),
            new FrameworkPropertyMetadata(typeof(GlassSearchBox)));
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string ShortcutText
    {
        get => (string)GetValue(ShortcutTextProperty);
        set => SetValue(ShortcutTextProperty, value);
    }
}
