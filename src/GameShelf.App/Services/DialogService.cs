using System.Windows;
using GameShelf.App.Views;
using GameShelf.Core.Interfaces;

namespace GameShelf.App.Services;

/// <summary>WPF implementation of the shell's modal interactions.</summary>
public sealed class DialogService : IDialogService
{
    public bool ConfirmRemoveGame(string title)
    {
        var owner = GetOwner();
        var result = owner is null
            ? MessageBox.Show(
                $"Remove {title} from GameShelf? The game files will not be deleted.",
                "Remove game",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No)
            : MessageBox.Show(
                owner,
                $"Remove {title} from GameShelf? The game files will not be deleted.",
                "Remove game",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);
        return result == MessageBoxResult.Yes;
    }

    public string? PromptRenameGame(string currentTitle)
    {
        var dialog = new RenameGameDialog(currentTitle);
        Prepare(dialog);
        return dialog.ShowDialog() == true ? dialog.ResultTitle : null;
    }

    public IReadOnlyList<DiscoveredGame>? ChooseDiscoveredGames(
        IReadOnlyList<DiscoveredGame> games)
    {
        var dialog = new DetectGamesDialog(games);
        Prepare(dialog);
        return dialog.ShowDialog() == true ? dialog.SelectedGames : null;
    }

    private static void Prepare(Window dialog)
    {
        var owner = GetOwner();
        if (owner is not null)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    private static Window? GetOwner()
    {
        var owner = Application.Current?.MainWindow;
        return owner is { IsVisible: true } ? owner : null;
    }
}
