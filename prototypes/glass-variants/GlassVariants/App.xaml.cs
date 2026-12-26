using System.Windows;
using GlassVariants.Theme;

namespace GlassVariants;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var variant = GlassVariantParser.Parse(e.Args);
        ThemeManager.Apply(variant, Resources);

        var window = new MainWindow(variant);
        MainWindow = window;
        window.Show();
    }
}
