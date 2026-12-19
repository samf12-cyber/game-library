using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GameShelf.App.ViewModels;

/// <summary>
/// View model for the initial application shell. Feature-specific view models
/// will be introduced as the library functionality is implemented.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;

    public MainViewModel(ILogger<MainViewModel> logger, IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        logger.LogInformation("Main view model created.");
    }

    /// <summary>
    /// Creates a DI scope for resolving scoped backend services (e.g. IGameLibraryService)
    /// from this long-lived view model. Callers are responsible for disposing the scope.
    /// </summary>
    internal IServiceScope CreateScope() => _scopeFactory.CreateScope();

    public string LibraryTitle => "Library";

    public string EmptyStateTitle => "Your library is empty";

    public string EmptyStateMessage =>
        "Game management features are coming in the next milestones. Your collection will appear here.";
}
