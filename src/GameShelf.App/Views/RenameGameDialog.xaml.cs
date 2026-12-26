using System.Windows;
using GameShelf.App.Theme;

namespace GameShelf.App.Views;

public partial class RenameGameDialog : Window
{
    public RenameGameDialog(string currentTitle)
    {
        InitializeComponent();
        ThemeManager.ApplyToAdditionalTarget(ThemeManager.Current, Resources);
        TitleTextBox.Text = currentTitle;
        Loaded += (_, _) =>
        {
            TitleTextBox.Focus();
            TitleTextBox.SelectAll();
        };
    }

    public string? ResultTitle { get; private set; }

    private void OnRenameClick(object sender, RoutedEventArgs e)
    {
        var title = TitleTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            ValidationText.Text = "Enter a title for this game.";
            TitleTextBox.Focus();
            return;
        }

        ResultTitle = title;
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
