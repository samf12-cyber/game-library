using CommunityToolkit.Mvvm.ComponentModel;
using GameShelf.Core.Interfaces;

namespace GameShelf.App.ViewModels;

/// <summary>Selectable row in the Detect games checklist.</summary>
public sealed partial class DiscoveredGameViewModel : ObservableObject
{
    public DiscoveredGameViewModel(DiscoveredGame game)
    {
        Game = game ?? throw new ArgumentNullException(nameof(game));
        _isSelected = true;
    }

    public DiscoveredGame Game { get; }

    public string Title => Game.Title;

    public string Source => Game.Source;

    public string SourceText => string.IsNullOrWhiteSpace(Game.ExternalId)
        ? Game.Source
        : $"{Game.Source} • {Game.ExternalId}";

    public string ExecutablePath => Game.ExecutablePath;

    [ObservableProperty]
    private bool _isSelected;
}
