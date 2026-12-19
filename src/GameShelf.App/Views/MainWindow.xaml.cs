using System.Windows;
using GameShelf.App.Helpers;
using GameShelf.App.ViewModels;

namespace GameShelf.App.Views;

/// <summary>
/// Initial application shell.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowTheme.ApplyDarkTitleBar(this);
    }
}
