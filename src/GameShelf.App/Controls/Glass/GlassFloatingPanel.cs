using System.Windows;

namespace GameShelf.App.Controls.Glass;

/// <summary>
/// A glass surface with stronger elevation, intended for overlay or rail content
/// that should read as floating above the workspace.
/// </summary>
public class GlassFloatingPanel : GlassPanel
{
    static GlassFloatingPanel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(GlassFloatingPanel),
            new FrameworkPropertyMetadata(typeof(GlassFloatingPanel)));
    }
}
