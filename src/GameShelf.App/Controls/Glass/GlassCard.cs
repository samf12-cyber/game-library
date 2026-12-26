using System.Windows;

namespace GameShelf.App.Controls.Glass;

/// <summary>
/// A denser glass surface for grouped content such as list rows and side panels.
/// </summary>
public class GlassCard : GlassPanel
{
    static GlassCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassCard),
            new FrameworkPropertyMetadata(typeof(GlassCard)));
    }
}
