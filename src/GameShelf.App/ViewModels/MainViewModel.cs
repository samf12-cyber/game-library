using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;

namespace GameShelf.App.ViewModels;

/// <summary>
/// View model for the initial application shell. Feature-specific view models
/// will be introduced as the library functionality is implemented.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    public MainViewModel(ILogger<MainViewModel> logger)
    {
        logger.LogInformation("Main view model created.");
    }

    public string LibraryTitle => "Library";

    public string EmptyStateTitle => "Your library is empty";

    public string EmptyStateMessage =>
        "Game management features are coming in the next milestones. Your collection will appear here.";
}
