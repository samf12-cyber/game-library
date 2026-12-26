using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Effects;

namespace GameShelf.App.Controls.Glass;

public enum GlassGameCardLayout
{
    Horizontal,
    Vertical
}

/// <summary>
/// Clickable game tile used for continue-playing rows and recently-added grids.
/// The layout switch swaps between two templates instead of duplicating markup.
/// </summary>
public class GlassGameCard : Button
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(
            nameof(Subtitle),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty CoverTextProperty =
        DependencyProperty.Register(
            nameof(CoverText),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(
            nameof(Progress),
            typeof(double),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(-1d));

    public static readonly DependencyProperty CoverBrushProperty =
        DependencyProperty.Register(
            nameof(CoverBrush),
            typeof(Brush),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty LayoutProperty =
        DependencyProperty.Register(
            nameof(Layout),
            typeof(GlassGameCardLayout),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(GlassGameCardLayout.Horizontal));

    public static readonly DependencyProperty ShadowProperty =
        DependencyProperty.Register(
            nameof(Shadow),
            typeof(Effect),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CoverImagePathProperty =
        DependencyProperty.Register(
            nameof(CoverImagePath),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CoverCacheKeyProperty =
        DependencyProperty.Register(
            nameof(CoverCacheKey),
            typeof(long),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(0L));

    public static readonly DependencyProperty IsFavoriteProperty =
        DependencyProperty.Register(
            nameof(IsFavorite),
            typeof(bool),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsRunningProperty =
        DependencyProperty.Register(
            nameof(IsRunning),
            typeof(bool),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty FavoriteGlyphProperty =
        DependencyProperty.Register(
            nameof(FavoriteGlyph),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata("☆"));

    public static readonly DependencyProperty PlayButtonTextProperty =
        DependencyProperty.Register(
            nameof(PlayButtonText),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata("Play"));

    public static readonly DependencyProperty SourceTextProperty =
        DependencyProperty.Register(
            nameof(SourceText),
            typeof(string),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlayCommandProperty =
        DependencyProperty.Register(
            nameof(PlayCommand),
            typeof(ICommand),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty ToggleFavoriteCommandProperty =
        DependencyProperty.Register(
            nameof(ToggleFavoriteCommand),
            typeof(ICommand),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CardCommandParameterProperty =
        DependencyProperty.Register(
            nameof(CardCommandParameter),
            typeof(object),
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(null));

    static GlassGameCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassGameCard),
            new FrameworkPropertyMetadata(typeof(GlassGameCard)));
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public string CoverText
    {
        get => (string)GetValue(CoverTextProperty);
        set => SetValue(CoverTextProperty, value);
    }

    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Brush? CoverBrush
    {
        get => (Brush?)GetValue(CoverBrushProperty);
        set => SetValue(CoverBrushProperty, value);
    }

    public GlassGameCardLayout Layout
    {
        get => (GlassGameCardLayout)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public Effect? Shadow
    {
        get => (Effect?)GetValue(ShadowProperty);
        set => SetValue(ShadowProperty, value);
    }
    public string? CoverImagePath
    {
        get => (string?)GetValue(CoverImagePathProperty);
        set => SetValue(CoverImagePathProperty, value);
    }

    public long CoverCacheKey
    {
        get => (long)GetValue(CoverCacheKeyProperty);
        set => SetValue(CoverCacheKeyProperty, value);
    }

    public bool IsFavorite
    {
        get => (bool)GetValue(IsFavoriteProperty);
        set => SetValue(IsFavoriteProperty, value);
    }

    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    public string FavoriteGlyph
    {
        get => (string)GetValue(FavoriteGlyphProperty);
        set => SetValue(FavoriteGlyphProperty, value);
    }

    public string PlayButtonText
    {
        get => (string)GetValue(PlayButtonTextProperty);
        set => SetValue(PlayButtonTextProperty, value);
    }

    public string SourceText
    {
        get => (string)GetValue(SourceTextProperty);
        set => SetValue(SourceTextProperty, value);
    }

    public ICommand? PlayCommand
    {
        get => (ICommand?)GetValue(PlayCommandProperty);
        set => SetValue(PlayCommandProperty, value);
    }

    public ICommand? ToggleFavoriteCommand
    {
        get => (ICommand?)GetValue(ToggleFavoriteCommandProperty);
        set => SetValue(ToggleFavoriteCommandProperty, value);
    }

    public object? CardCommandParameter
    {
        get => GetValue(CardCommandParameterProperty);
        set => SetValue(CardCommandParameterProperty, value);
    }
}
