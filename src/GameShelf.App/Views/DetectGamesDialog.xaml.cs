using System.Collections.ObjectModel;
using System.Windows;
using GameShelf.App.Theme;
using GameShelf.App.ViewModels;
using GameShelf.Core.Interfaces;

namespace GameShelf.App.Views;

public partial class DetectGamesDialog : Window
{
    public DetectGamesDialog(IReadOnlyList<DiscoveredGame> games)
    {
        InitializeComponent();
        ThemeManager.ApplyToAdditionalTarget(ThemeManager.Current, Resources);
        Choices = new ObservableCollection<DiscoveredGameViewModel>(
            games.Select(game => new DiscoveredGameViewModel(game)));
        GamesList.ItemsSource = Choices;
        Loaded += (_, _) => GamesList.Focus();
    }

    public ObservableCollection<DiscoveredGameViewModel> Choices { get; }

    public IReadOnlyList<DiscoveredGame>? SelectedGames { get; private set; }

    private void OnSelectAllClick(object sender, RoutedEventArgs e) => SetAllSelected(true);

    private void OnSelectNoneClick(object sender, RoutedEventArgs e) => SetAllSelected(false);

    private void SetAllSelected(bool selected)
    {
        foreach (var choice in Choices)
        {
            choice.IsSelected = selected;
        }

        ValidationText.Text = string.Empty;
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        SelectedGames = Choices
            .Where(choice => choice.IsSelected)
            .Select(choice => choice.Game)
            .ToList();

        if (SelectedGames.Count == 0)
        {
            ValidationText.Text = "Select at least one game to import, or cancel.";
            return;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
