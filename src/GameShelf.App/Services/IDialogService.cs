using GameShelf.Core.Interfaces;

namespace GameShelf.App.Services;

/// <summary>
/// Modal interactions owned by the view layer. Keeping them behind an
/// interface lets <see cref="ViewModels.MainViewModel"/> stay testable and
/// free of direct WPF dialog construction.
/// </summary>
public interface IDialogService
{
    bool ConfirmRemoveGame(string title);

    string? PromptRenameGame(string currentTitle);

    IReadOnlyList<DiscoveredGame>? ChooseDiscoveredGames(
        IReadOnlyList<DiscoveredGame> games);
}
