using System.Windows;
using GlassVariants.Helpers;
using GlassVariants.Theme;

namespace GlassVariants;

public partial class MainWindow : Window
{
    private GlassVariant _variant;

    public MainWindow(GlassVariant variant)
    {
        InitializeComponent();

        _variant = variant;
        ApplyVariantToUi();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowTheme.ApplyDarkTitleBar(this);
    }

    private void OnThemeToggleClick(object sender, RoutedEventArgs e)
    {
        _variant = _variant.Other();
        ThemeManager.Apply(_variant, Application.Current.Resources);
        ApplyVariantToUi();
    }

    private void ApplyVariantToUi()
    {
        VariantLabel.Text = _variant.DisplayName();
        Title = $"GameShelf Glass Prototype — {_variant.DisplayName()}";
        ThemeToggleButton.Content = $"Switch to {_variant.Other().DisplayName()}";
    }
}
