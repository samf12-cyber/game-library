using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameShelf.App.Services;
using GameShelf.App.Theme;
using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using GameShelf.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GameShelf.App.ViewModels;

/// <summary>
/// View model for the library screen: loading/searching/sorting the backend
/// library, adding games individually/from a folder/by Steam-Epic detection,
/// favorites, launching, covers, rename/remove, library statistics and
/// persisted theme/sort/tray/startup settings and v8 auto-update wiring
/// (startup check, update banner, download progress, restart-to-update).
/// Scoped backend services are resolved per operation through
/// <see cref="IServiceScopeFactory"/>.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private const string ThemeSettingKey = "theme.variant";
    private const string SortSettingKey = "library.sort";
    private const string MinimizeToTraySettingKey = "app.minimizeToTray";
    private const string StartWithWindowsSettingKey = "app.startWithWindows";
    private const string CheckForUpdatesOnStartupSettingKey = "update.checkOnStartup";

    private static readonly HashSet<string> AllowedCoverExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".bmp" };

    private readonly ILogger<MainViewModel> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IFilePickerService _filePickerService;
    private readonly IDialogService _dialogService;
    private readonly IStartupService _startupService;
    private readonly IUpdateRestartService _updateRestartService;
    private readonly GlassVariantOptions _variantOptions;
    private readonly List<GameCardViewModel> _allGames = [];
    private bool _hasLoaded;
    private bool _isApplyingSettings;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isAdding;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isDetecting;

    [ObservableProperty]
    private GameSort _selectedSort = GameSort.Title;

    [ObservableProperty]
    private GlassVariant _themeVariant = GlassVariant.Soft;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _startWithWindows;

    [ObservableProperty]
    private bool _checkForUpdatesOnStartup = true;

    [ObservableProperty]
    private string _currentVersionText = "Version —";

    [ObservableProperty]
    private UpdateInfo? _availableUpdate;

    [ObservableProperty]
    private bool _isCheckingForUpdate;

    [ObservableProperty]
    private bool _isDownloadingUpdate;

    [ObservableProperty]
    private double _updateDownloadProgress;

    [ObservableProperty]
    private bool _isUpdateDownloaded;

    [ObservableProperty]
    private string? _downloadedUpdatePath;

    [ObservableProperty]
    private bool _isUpdateBannerDismissed;

    [ObservableProperty]
    private LibraryStats? _stats;

    [ObservableProperty]
    private bool _showFavoritesOnly;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    public MainViewModel(
        ILogger<MainViewModel> logger,
        IServiceScopeFactory scopeFactory,
        IFilePickerService filePickerService,
        IDialogService dialogService,
        IStartupService startupService,
        IUpdateRestartService updateRestartService,
        GlassVariantOptions variantOptions)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _filePickerService = filePickerService ?? throw new ArgumentNullException(nameof(filePickerService));
        _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _updateRestartService = updateRestartService ?? throw new ArgumentNullException(nameof(updateRestartService));
        _variantOptions = variantOptions ?? throw new ArgumentNullException(nameof(variantOptions));
        _themeVariant = _variantOptions.InitialVariant;
        _logger.LogInformation("Main view model created.");
    }

    public sealed record GameSortOption(GameSort Value, string DisplayName);

    public IReadOnlyList<GameSortOption> SortOptions { get; } =
    [
        new(GameSort.Title, "Title"),
        new(GameSort.RecentlyPlayed, "Recently played"),
        new(GameSort.MostPlayed, "Most played"),
        new(GameSort.RecentlyAdded, "Recently added"),
        new(GameSort.FavoritesFirst, "Favorites first")
    ];

    /// <summary>
    /// Games currently visible after favorites/search filtering and the
    /// selected v7 sort. Sorting is client-side over the loaded list through
    /// the backend <see cref="GameSorting"/> helper.
    /// </summary>
    public ObservableCollection<GameCardViewModel> Games { get; } = [];

    /// <summary>Most recently played games, newest first, for the horizontal row.</summary>
    public ObservableCollection<GameCardViewModel> RecentlyPlayedGames { get; } = [];

    public string LibraryTitle => ShowFavoritesOnly ? "Favorites" : "Library";

    public string LibrarySubtitle => ShowFavoritesOnly
        ? "Your starred games, all in one place."
        : "Your games, all in one place.";

    public string EmptyStateTitle => "Your library is empty";

    public string EmptyStateMessage =>
        "Add your first game and it will appear here.";

    public string NoSearchResultsTitle => "No games found";

    public string NoSearchResultsMessage =>
        "No games match the current search and filter.";

    public string NoFavoritesTitle => "No favorites yet";

    public string NoFavoritesMessage =>
        "Use the star on a game card to add it to Favorites.";

    public string LoadingTitle => "Loading your library";

    public string LoadingMessage => "Reading your saved games...";

    public string ErrorTitle => "Something went wrong";

    public bool HasVisibleGames => Games.Count > 0;

    public bool IsLibrarySelected => !ShowFavoritesOnly;

    public bool IsFavoritesSelected => ShowFavoritesOnly;

    public string FavoriteCountText =>
        _allGames.Count(game => game.IsFavorite).ToString();

    public bool HasRecentlyPlayed => RecentlyPlayedGames.Count > 0;

    public bool ShowRecentlyPlayedSection =>
        !IsLoading && _allGames.Count > 0 && !ShowFavoritesOnly &&
        string.IsNullOrWhiteSpace(SearchText);

    public bool IsRecentlyPlayedEmpty =>
        ShowRecentlyPlayedSection && RecentlyPlayedGames.Count == 0;

    public string RecentlyPlayedEmptyMessage =>
        "Play a game and it will appear here.";

    public string StatsTotalGamesText => (Stats?.TotalGames ?? _allGames.Count).ToString();

    public string StatsFavoritesText =>
        (Stats?.Favorites ?? _allGames.Count(game => game.IsFavorite)).ToString();

    public string StatsTotalPlayTimeText => FormatDuration(Stats?.TotalPlayTime ?? TimeSpan.Zero);

    public string StatsPlayedThisWeekText => (Stats?.PlayedThisWeek ?? 0).ToString();

    public string StatsMostPlayedText => Stats?.MostPlayed?.Title ?? "—";

    public string StatsRecentlyPlayedText => Stats?.RecentlyPlayed?.Title ?? "—";

    public bool IsUpdateAvailable => AvailableUpdate is not null;

    public bool IsUpdateBannerVisible => IsUpdateAvailable && !IsUpdateBannerDismissed;

    public string UpdateBannerTitle => AvailableUpdate is null
        ? string.Empty
        : $"Update available: {FormatVersion(AvailableUpdate.LatestVersion)}";

    public string UpdateReleaseNotes => AvailableUpdate?.ReleaseNotes ?? string.Empty;

    public bool HasUpdateReleaseNotes =>
        !string.IsNullOrWhiteSpace(UpdateReleaseNotes);

    public bool ShowDownloadUpdateButton => IsUpdateAvailable && !IsUpdateDownloaded;

    public bool ShowRestartToUpdateButton => IsUpdateAvailable && IsUpdateDownloaded;

    public bool ShowUpdateDownloadProgress =>
        IsDownloadingUpdate || IsUpdateDownloaded;

    public string UpdateDownloadProgressText =>
        $"{Math.Round(Math.Clamp(UpdateDownloadProgress, 0, 1) * 100):0}%";

    /// <summary>
    /// True only when the loaded library itself has no games. This is kept
    /// separate from search/favorites empty states.
    /// </summary>
    public bool IsLibraryEmpty =>
        !IsLoading && _allGames.Count == 0 && string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasNoSearchResults =>
        !IsLoading && _allGames.Count > 0 && Games.Count == 0 &&
        !string.IsNullOrWhiteSpace(SearchText);

    public bool HasNoFavorites =>
        !IsLoading && _allGames.Count > 0 && Games.Count == 0 &&
        ShowFavoritesOnly && string.IsNullOrWhiteSpace(SearchText);

    public bool IsErrorVisible => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsStatusVisible => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool ShowErrorState =>
        IsErrorVisible && _allGames.Count == 0 && !IsLoading;

    public async Task InitializeAsync()
    {
        if (_hasLoaded)
        {
            return;
        }

        await LoadSettingsAsync();
        await LoadCoreAsync(showLoading: true);

        // The library is already visible at this point; a startup update
        // check must never block or fail the shell. The backend returns null
        // for network failures instead of throwing.
        if (CheckForUpdatesOnStartup)
        {
            await CheckForUpdateCoreAsync(showNoUpdateStatus: false);
        }
    }

    /// <summary>
    /// Applies and persists a theme choice. The window observes
    /// <see cref="ThemeVariant"/> and swaps the glass dictionary.
    /// </summary>
    public async Task SetThemeVariantAsync(GlassVariant variant)
    {
        ThemeVariant = variant;
        _variantOptions.InitialVariant = variant;
        await SaveSettingAsync(ThemeSettingKey, variant.SettingName(), "save the theme setting");
    }

    [RelayCommand(CanExecute = nameof(CanLoad))]
    private Task LoadAsync() => LoadCoreAsync(showLoading: true);

    private async Task LoadCoreAsync(bool showLoading)
    {
        if (showLoading)
        {
            IsLoading = true;
        }

        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var games = await libraryService.GetAllGamesAsync();

            var existingById = _allGames.ToDictionary(game => game.Id);
            var loaded = new List<GameCardViewModel>(games.Count);
            foreach (var game in games)
            {
                if (existingById.TryGetValue(game.Id, out var existing))
                {
                    existing.UpdateFromGame(game);
                    loaded.Add(existing);
                }
                else
                {
                    loaded.Add(GameCardViewModel.FromGame(game));
                }
            }

            _allGames.Clear();
            _allGames.AddRange(loaded);
            _hasLoaded = true;
            ApplySearchFilter();
            await RefreshStatsCoreAsync(scope.ServiceProvider);
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "load the game library",
                "Your library could not be loaded. Please try again.");
        }
        finally
        {
            if (showLoading)
            {
                IsLoading = false;
            }

            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanAddGame))]
    private async Task AddGameAsync()
    {
        var executablePath = _filePickerService.PickExecutableFile();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            // Cancelling the picker changes no state and shows no error.
            return;
        }

        if (!File.Exists(executablePath))
        {
            ErrorMessage =
                "The selected file could not be found. It may have been moved or deleted. Please choose it again.";
            return;
        }

        IsAdding = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            var title = Path.GetFileNameWithoutExtension(executablePath);
            var installDirectory = Path.GetDirectoryName(executablePath);

            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var added = await libraryService.AddGameAsync(
                title,
                executablePath,
                installDirectory,
                coverImagePath: null);

            // A placeholder cover makes a newly added single game look alive.
            // It is cosmetic, so a cover failure must not fail the add itself.
            try
            {
                await libraryService.GeneratePlaceholderCoverAsync(added.Id);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Could not generate a placeholder cover for {GameId}.",
                    added.Id);
            }

            SearchText = string.Empty;
            ShowFavoritesOnly = false;
            _hasLoaded = false;
            await LoadCoreAsync(showLoading: false);
            StatusMessage = $"Added {title}.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "add the selected game",
                "The selected game could not be added. Please try again.");
        }
        finally
        {
            IsAdding = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanAddGame))]
    private async Task AddFolderAsync()
    {
        var folderPath = _filePickerService.PickFolder();
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            return;
        }

        if (!Directory.Exists(folderPath))
        {
            ErrorMessage =
                "The selected folder could not be found. It may have been moved or deleted. Please choose it again.";
            return;
        }

        IsAdding = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            AddGamesResult result;
            using (var scope = CreateScope())
            {
                var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
                result = await libraryService.AddGamesFromFolderAsync(folderPath, recursive: true);
            }

            SearchText = string.Empty;
            ShowFavoritesOnly = false;
            _hasLoaded = false;
            await LoadCoreAsync(showLoading: false);

            var summary = result.Added.Count == 0 && result.Errors.Count == 0
                ? result.SkippedDuplicates > 0
                    ? "No new games found — everything in that folder is already in your library."
                    : "No games (.exe files) were found in that folder."
                : $"Added {result.Added.Count} game(s), skipped {result.SkippedDuplicates} duplicate(s), {result.Errors.Count} error(s).";
            if (result.Errors.Count > 0)
            {
                summary += Environment.NewLine +
                    string.Join(Environment.NewLine, result.Errors.Take(3));
                if (result.Errors.Count > 3)
                {
                    summary += Environment.NewLine + $"...and {result.Errors.Count - 3} more error(s).";
                }
            }

            StatusMessage = summary;
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "add games from the selected folder",
                "Games could not be added from the selected folder. Please try again.");
        }
        finally
        {
            IsAdding = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyGame))]
    private async Task ToggleFavoriteAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var updated = await libraryService.SetFavoriteAsync(game.Id, !game.IsFavorite);
            game.UpdateFromGame(updated);
            ApplySearchFilter();
            await RefreshStatsCoreAsync(scope.ServiceProvider);
            StatusMessage = updated.IsFavorite
                ? $"Added {updated.Title} to Favorites."
                : $"Removed {updated.Title} from Favorites.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "update the favorite state",
                "The favorite state could not be updated. Please try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanPlayGame))]
    private async Task PlayGameAsync(GameCardViewModel? game)
    {
        if (game is null || game.IsRunning)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        IServiceScope? scope = null;
        try
        {
            scope = CreateScope();
            var launchService = scope.ServiceProvider.GetRequiredService<IGameLaunchService>();
            var launched = await launchService.LaunchAsync(game.Id);

            game.MarkLaunched(launched.StartedAtUtc);
            ApplySearchFilter();
            StatusMessage = $"Playing {game.Title}.";
            await RefreshStatsAsync();

            // The launch service records the session in the background using
            // services from this scope, so the monitor owns and disposes the
            // scope only after the process exits.
            _ = MonitorLaunchedGameAsync(game, launched, scope);
            scope = null;
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "launch the selected game",
                "The selected game could not be launched. Please try again.");
        }
        finally
        {
            scope?.Dispose();
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyGame))]
    private async Task ChangeCoverAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        var imagePath = _filePickerService.PickCoverImageFile();
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return;
        }

        if (!File.Exists(imagePath))
        {
            ErrorMessage =
                "The selected cover image could not be found. It may have been moved or deleted. Please choose it again.";
            return;
        }

        if (!AllowedCoverExtensions.Contains(Path.GetExtension(imagePath)))
        {
            ErrorMessage = "Cover images must be PNG, JPG, WEBP or BMP files.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var updated = await libraryService.SetCoverAsync(game.Id, imagePath);

            // Force a no-cache reload even when id+extension keep the path equal.
            game.UpdateFromGame(updated, forceCoverReload: true);
            StatusMessage = $"Updated the cover for {game.Title}.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "change the game cover",
                "The game cover could not be changed. Please try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyGame))]
    private async Task GeneratePlaceholderCoverAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var updated = await libraryService.GeneratePlaceholderCoverAsync(game.Id);
            game.UpdateFromGame(updated, forceCoverReload: true);
            StatusMessage = $"Generated a placeholder cover for {game.Title}.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "generate a placeholder cover",
                "A placeholder cover could not be generated. Please try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveGame))]
    private async Task RemoveGameAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        if (game.IsRunning)
        {
            ErrorMessage = "Stop the game before removing it from GameShelf.";
            return;
        }

        if (!_dialogService.ConfirmRemoveGame(game.Title))
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            await libraryService.RemoveGameAsync(game.Id);

            _allGames.Remove(game);
            ApplySearchFilter();
            await RefreshStatsCoreAsync(scope.ServiceProvider);
            StatusMessage = $"Removed {game.Title} from GameShelf.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "remove the selected game",
                "The selected game could not be removed. Please try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyGame))]
    private async Task RenameGameAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        var requestedTitle = _dialogService.PromptRenameGame(game.Title);
        if (requestedTitle is null)
        {
            return;
        }

        var title = requestedTitle.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            ErrorMessage = "Enter a title for this game.";
            return;
        }

        if (title.Length > 200)
        {
            ErrorMessage = "Game title must be 200 characters or fewer.";
            return;
        }

        if (string.Equals(title, game.Title, StringComparison.Ordinal))
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var libraryService = scope.ServiceProvider.GetRequiredService<IGameLibraryService>();
            var updated = await libraryService.UpdateGameAsync(
                game.Id,
                title,
                game.ExecutablePath,
                game.InstallDirectory,
                game.CoverImagePath);

            // In-place update preserves running/favorite/cover state; the
            // backend preserves Source/ExternalId across the rename.
            game.UpdateFromGame(updated);
            ApplySearchFilter();
            await RefreshStatsCoreAsync(scope.ServiceProvider);
            StatusMessage = $"Renamed the game to {updated.Title}.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "rename the selected game",
                "The selected game could not be renamed. Please try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyGame))]
    private async Task FetchCoverArtAsync(GameCardViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        if (!game.CanFetchCoverArt)
        {
            ErrorMessage =
                "Fetch cover art is available for Steam games with a Steam app ID. " +
                "Use Change Cover for other games.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var coverArtService = scope.ServiceProvider.GetRequiredService<ICoverArtService>();
            var updated = await coverArtService.TryFetchCoverAsync(game.Id);
            if (updated is null)
            {
                ErrorMessage =
                    $"No cover art was found for {game.Title}. Check your connection and try again.";
                return;
            }

            game.UpdateFromGame(updated, forceCoverReload: true);
            ApplySearchFilter();
            StatusMessage = $"Fetched cover art for {game.Title}.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "fetch cover art",
                "Cover art could not be fetched. Check your connection and try again.");
        }
        finally
        {
            IsBusy = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDetectGames))]
    private async Task DetectGamesAsync()
    {
        IsDetecting = true;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            IReadOnlyList<DiscoveredGame> discovered;
            using (var scope = CreateScope())
            {
                var discoveryService =
                    scope.ServiceProvider.GetRequiredService<IGameDiscoveryService>();
                discovered = await discoveryService.DiscoverAsync();
            }

            if (discovered.Count == 0)
            {
                StatusMessage = "No new Steam or Epic games were found.";
                return;
            }

            var selected = _dialogService.ChooseDiscoveredGames(discovered);
            if (selected is null || selected.Count == 0)
            {
                StatusMessage = "No detected games were imported.";
                return;
            }

            AddGamesResult result;
            var fetchedCovers = 0;
            using (var scope = CreateScope())
            {
                var discoveryService =
                    scope.ServiceProvider.GetRequiredService<IGameDiscoveryService>();
                result = await discoveryService.ImportDiscoveredAsync(selected);

                // Real Steam covers after import are best-effort: a network
                // or CDN failure must not turn a successful import into an error.
                var coverArtService =
                    scope.ServiceProvider.GetRequiredService<ICoverArtService>();
                foreach (var added in result.Added.Where(game =>
                             game.Source.Equals("Steam", StringComparison.OrdinalIgnoreCase) &&
                             !string.IsNullOrWhiteSpace(game.ExternalId)))
                {
                    try
                    {
                        if (await coverArtService.TryFetchCoverAsync(added.Id) is not null)
                        {
                            fetchedCovers++;
                        }
                    }
                    catch (Exception exception)
                    {
                        _logger.LogWarning(
                            exception,
                            "Could not fetch cover art for imported game {GameId}.",
                            added.Id);
                    }
                }
            }

            SearchText = string.Empty;
            ShowFavoritesOnly = false;
            _hasLoaded = false;
            await LoadCoreAsync(showLoading: false);

            var summary =
                $"Imported {result.Added.Count} detected game(s), skipped {result.SkippedDuplicates} duplicate(s), {result.Errors.Count} error(s).";
            if (fetchedCovers > 0)
            {
                summary += $" Fetched {fetchedCovers} cover(s).";
            }

            if (result.Errors.Count > 0)
            {
                summary += Environment.NewLine +
                    string.Join(Environment.NewLine, result.Errors.Take(3));
                if (result.Errors.Count > 3)
                {
                    summary += Environment.NewLine + $"...and {result.Errors.Count - 3} more error(s).";
                }
            }

            StatusMessage = summary;
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "detect installed games",
                "Installed games could not be detected. Please try again.");
        }
        finally
        {
            IsDetecting = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanCheckForUpdates))]
    private Task CheckForUpdatesAsync() =>
        CheckForUpdateCoreAsync(showNoUpdateStatus: true);

    private async Task CheckForUpdateCoreAsync(bool showNoUpdateStatus)
    {
        if (IsCheckingForUpdate || IsDownloadingUpdate)
        {
            return;
        }

        IsCheckingForUpdate = true;
        RefreshStateProperties();

        try
        {
            using var scope = CreateScope();
            var updateService = scope.ServiceProvider.GetRequiredService<IUpdateService>();
            CurrentVersionText = $"Version {FormatVersion(updateService.CurrentVersion)}";

            // Null means up to date OR the check failed (network errors are
            // swallowed by the backend); either way there is no banner.
            var update = await updateService.CheckForUpdateAsync();
            if (update is null)
            {
                AvailableUpdate = null;
                IsUpdateDownloaded = false;
                DownloadedUpdatePath = null;
                UpdateDownloadProgress = 0;
                if (showNoUpdateStatus)
                {
                    StatusMessage = "No update available. GameShelf is up to date.";
                }

                return;
            }

            var isNewUpdate = AvailableUpdate?.LatestVersion != update.LatestVersion;
            AvailableUpdate = update;
            IsUpdateBannerDismissed = false;
            if (isNewUpdate)
            {
                IsUpdateDownloaded = false;
                DownloadedUpdatePath = null;
                UpdateDownloadProgress = 0;
            }
        }
        catch (Exception exception)
        {
            // A failed update check is never fatal: startup checks stay
            // silent, a manual Check now explains what happened.
            _logger.LogWarning(exception, "Could not check for updates.");
            if (showNoUpdateStatus)
            {
                ErrorMessage =
                    "Could not check for updates. Check your connection and try again.";
            }
        }
        finally
        {
            IsCheckingForUpdate = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDownloadUpdate))]
    private async Task DownloadUpdateAsync()
    {
        var update = AvailableUpdate;
        if (update is null || IsDownloadingUpdate)
        {
            return;
        }

        IsDownloadingUpdate = true;
        IsUpdateDownloaded = false;
        DownloadedUpdatePath = null;
        UpdateDownloadProgress = 0;
        ErrorMessage = null;
        RefreshStateProperties();

        try
        {
            // Report progress on the UI synchronization context when there is
            // one; tests (no context) get direct synchronous callbacks.
            var syncContext = SynchronizationContext.Current;
            var progress = new SynchronousProgress(value =>
            {
                if (syncContext is null)
                {
                    UpdateDownloadProgress = Math.Clamp(value, 0, 1);
                }
                else
                {
                    syncContext.Post(
                        _ => UpdateDownloadProgress = Math.Clamp(value, 0, 1),
                        null);
                }
            });

            using var scope = CreateScope();
            var updateService = scope.ServiceProvider.GetRequiredService<IUpdateService>();
            var path = await updateService.DownloadUpdateAsync(update, progress);

            DownloadedUpdatePath = path;
            IsUpdateDownloaded = true;
            UpdateDownloadProgress = 1;
            StatusMessage =
                $"Update {FormatVersion(update.LatestVersion)} downloaded. Restart to update when ready.";
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                "download the update",
                "The update could not be downloaded. Check your connection and try again.");
        }
        finally
        {
            IsDownloadingUpdate = false;
            RefreshStateProperties();
        }
    }

    [RelayCommand(CanExecute = nameof(CanRestartToUpdate))]
    private void RestartToUpdate()
    {
        if (!IsUpdateDownloaded || string.IsNullOrWhiteSpace(DownloadedUpdatePath))
        {
            return;
        }

        if (!_updateRestartService.TryRestartToUpdate(DownloadedUpdatePath, out var error))
        {
            ErrorMessage = error ?? "The update could not be started. Please try again.";
            RefreshStateProperties();
            return;
        }

        StatusMessage = "Restarting to update GameShelf...";
        RefreshStateProperties();
    }

    [RelayCommand]
    private void DismissUpdate()
    {
        IsUpdateBannerDismissed = true;
    }

    private static string FormatVersion(Version version) =>
        version.Build >= 0
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : $"{version.Major}.{version.Minor}";

    private sealed class SynchronousProgress(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }

    [RelayCommand(CanExecute = nameof(CanLoad))]
    private Task RefreshAsync() => LoadCoreAsync(showLoading: true);

    [RelayCommand]
    private void ShowLibrary()
    {
        ShowFavoritesOnly = false;
    }

    [RelayCommand]
    private void ShowFavorites()
    {
        ShowFavoritesOnly = true;
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        ShowFavoritesOnly = false;
    }

    [RelayCommand]
    private void DismissStatus()
    {
        StatusMessage = null;
    }

    [RelayCommand]
    private void DismissError()
    {
        ErrorMessage = null;
    }

    /// <summary>
    /// Creates a DI scope for resolving scoped backend services from this
    /// long-lived view model. Callers are responsible for disposing the scope.
    /// </summary>
    internal IServiceScope CreateScope() => _scopeFactory.CreateScope();

    partial void OnSearchTextChanged(string value)
    {
        ApplySearchFilter();
        RefreshStateProperties();
    }

    partial void OnShowFavoritesOnlyChanged(bool value)
    {
        ApplySearchFilter();
        RefreshStateProperties();
    }

    partial void OnIsLoadingChanged(bool value) => RefreshStateProperties();

    partial void OnIsAddingChanged(bool value) => RefreshStateProperties();

    partial void OnIsBusyChanged(bool value) => RefreshStateProperties();

    partial void OnIsDetectingChanged(bool value) => RefreshStateProperties();

    partial void OnSelectedSortChanged(GameSort value)
    {
        ApplySearchFilter();
        RefreshStateProperties();
        if (!_isApplyingSettings)
        {
            _ = SaveSettingAsync(SortSettingKey, value.ToString(), "save the sort setting");
        }
    }

    partial void OnThemeVariantChanged(GlassVariant value) => RefreshStateProperties();

    partial void OnStatsChanged(LibraryStats? value) => RefreshStateProperties();

    partial void OnMinimizeToTrayChanged(bool value)
    {
        RefreshStateProperties();
        if (!_isApplyingSettings)
        {
            _ = SaveSettingAsync(
                MinimizeToTraySettingKey,
                value.ToString(),
                "save the minimize-to-tray setting");
        }
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        RefreshStateProperties();
        if (_isApplyingSettings)
        {
            return;
        }

        if (!_startupService.TrySetEnabled(value, out var error))
        {
            _isApplyingSettings = true;
            try
            {
                StartWithWindows = !value;
            }
            finally
            {
                _isApplyingSettings = false;
            }

            ErrorMessage = error ?? "Start with Windows could not be updated.";
            RefreshStateProperties();
            return;
        }

        _ = SaveSettingAsync(
            StartWithWindowsSettingKey,
            value.ToString(),
            "save the start-with-Windows setting");
    }

    partial void OnCheckForUpdatesOnStartupChanged(bool value)
    {
        RefreshStateProperties();
        if (!_isApplyingSettings)
        {
            _ = SaveSettingAsync(
                CheckForUpdatesOnStartupSettingKey,
                value.ToString(),
                "save the update-check setting");
        }
    }

    partial void OnCurrentVersionTextChanged(string value) => RefreshStateProperties();

    partial void OnAvailableUpdateChanged(UpdateInfo? value) => RefreshStateProperties();

    partial void OnIsCheckingForUpdateChanged(bool value) => RefreshStateProperties();

    partial void OnIsDownloadingUpdateChanged(bool value) => RefreshStateProperties();

    partial void OnUpdateDownloadProgressChanged(double value) => RefreshStateProperties();

    partial void OnIsUpdateDownloadedChanged(bool value) => RefreshStateProperties();

    partial void OnDownloadedUpdatePathChanged(string? value) => RefreshStateProperties();

    partial void OnIsUpdateBannerDismissedChanged(bool value) => RefreshStateProperties();

    partial void OnErrorMessageChanged(string? value) => RefreshStateProperties();

    partial void OnStatusMessageChanged(string? value) => RefreshStateProperties();

    private async Task LoadSettingsAsync()
    {
        _isApplyingSettings = true;
        try
        {
            using var scope = CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<ISettingsService>();

            if (!_variantOptions.HasExplicitVariant &&
                GlassVariantParser.TryFromName(
                    await settings.GetAsync(ThemeSettingKey), out var savedTheme))
            {
                ThemeVariant = savedTheme;
                _variantOptions.InitialVariant = savedTheme;
            }

            var savedSort = await settings.GetAsync(SortSettingKey);
            if (Enum.TryParse<GameSort>(savedSort, ignoreCase: true, out var sort) &&
                Enum.IsDefined(sort))
            {
                SelectedSort = sort;
            }

            MinimizeToTray = ParseBooleanSetting(
                await settings.GetAsync(MinimizeToTraySettingKey));

            var savedStartup = await settings.GetAsync(StartWithWindowsSettingKey);
            StartWithWindows = savedStartup is null
                ? _startupService.IsEnabled()
                : ParseBooleanSetting(savedStartup);

            // update.checkOnStartup defaults to true when never saved.
            var savedUpdateCheck =
                await settings.GetAsync(CheckForUpdatesOnStartupSettingKey);
            CheckForUpdatesOnStartup = savedUpdateCheck is null ||
                ParseBooleanSetting(savedUpdateCheck);

            try
            {
                var updateService =
                    scope.ServiceProvider.GetRequiredService<IUpdateService>();
                CurrentVersionText =
                    $"Version {FormatVersion(updateService.CurrentVersion)}";
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not read the current version.");
            }
        }
        catch (Exception exception)
        {
            // Settings are preferences, not library data: log and continue
            // with Soft/Title/no-tray defaults rather than blocking startup.
            _logger.LogWarning(exception, "Could not load persisted settings.");
        }
        finally
        {
            _isApplyingSettings = false;
            RefreshStateProperties();
        }
    }

    private async Task SaveSettingAsync(string key, string value, string operation)
    {
        try
        {
            using var scope = CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<ISettingsService>();
            await settings.SetAsync(key, value);
        }
        catch (Exception exception)
        {
            HandleException(
                exception,
                operation,
                "The setting could not be saved. Please try again.");
        }
        finally
        {
            RefreshStateProperties();
        }
    }

    private static bool ParseBooleanSetting(string? value) =>
        bool.TryParse(value, out var parsed) && parsed;

    private async Task RefreshStatsAsync()
    {
        using var scope = CreateScope();
        await RefreshStatsCoreAsync(scope.ServiceProvider);
    }

    private async Task RefreshStatsCoreAsync(IServiceProvider serviceProvider)
    {
        try
        {
            var statsService = serviceProvider.GetRequiredService<ILibraryStatsService>();
            Stats = await statsService.GetStatsAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not load library statistics.");
            ErrorMessage ??= "Library statistics could not be loaded.";
        }
        finally
        {
            RefreshStateProperties();
        }
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            return "0m";
        }

        if (duration.TotalHours >= 1)
        {
            var hours = (int)duration.TotalHours;
            return duration.Minutes > 0 ? $"{hours}h {duration.Minutes}m" : $"{hours}h";
        }

        return duration.TotalMinutes >= 1
            ? $"{(int)duration.TotalMinutes}m"
            : "Less than 1m";
    }

    private async Task MonitorLaunchedGameAsync(
        GameCardViewModel game,
        ILaunchedGame launched,
        IServiceScope launchScope)
    {
        try
        {
            await launched.WaitForExitAsync();
            game.MarkExited();
            RefreshStateProperties();

            // Give the launch service's best-effort session recording a brief
            // moment to persist TotalPlayTime before refreshing the card.
            await Task.Delay(300);

            for (var attempt = 0; attempt < 20 && (IsLoading || IsAdding || IsBusy || IsDetecting); attempt++)
            {
                await Task.Delay(250);
            }

            if (!IsLoading && !IsAdding && !IsBusy && !IsDetecting)
            {
                await LoadCoreAsync(showLoading: false);
            }

            StatusMessage = $"Finished playing {game.Title}.";
        }
        catch (Exception exception)
        {
            game.MarkExited();
            HandleException(
                exception,
                "track the launched game",
                "The game exited, but its play time could not be refreshed.");
        }
        finally
        {
            launchScope.Dispose();
            RefreshStateProperties();
        }
    }

    private bool CanCheckForUpdates() => !IsCheckingForUpdate && !IsDownloadingUpdate;

    private bool CanDownloadUpdate() =>
        AvailableUpdate is not null && !IsCheckingForUpdate &&
        !IsDownloadingUpdate && !IsUpdateDownloaded;

    private bool CanRestartToUpdate() =>
        IsUpdateDownloaded && !string.IsNullOrWhiteSpace(DownloadedUpdatePath) &&
        !IsDownloadingUpdate;

    private bool CanLoad() => !IsLoading && !IsAdding && !IsBusy && !IsDetecting;

    private bool CanAddGame() => !IsLoading && !IsAdding && !IsBusy && !IsDetecting;

    private bool CanDetectGames() => !IsLoading && !IsAdding && !IsBusy && !IsDetecting;

    private bool CanModifyGame(GameCardViewModel? game) =>
        game is not null && !IsLoading && !IsAdding && !IsBusy && !IsDetecting;

    private bool CanRemoveGame(GameCardViewModel? game) =>
        CanModifyGame(game) && game is { IsRunning: false };

    private bool CanPlayGame(GameCardViewModel? game) =>
        game is not null && !game.IsRunning && !IsLoading && !IsAdding && !IsBusy && !IsDetecting;

    private void ApplySearchFilter()
    {
        var searchText = SearchText.Trim();
        IEnumerable<GameCardViewModel> visibleGames = _allGames;

        if (ShowFavoritesOnly)
        {
            visibleGames = visibleGames.Where(game => game.IsFavorite);
        }

        if (!string.IsNullOrEmpty(searchText))
        {
            visibleGames = visibleGames.Where(game =>
                game.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        Games.Clear();
        foreach (var game in SortCards(visibleGames, SelectedSort))
        {
            Games.Add(game);
        }

        RecentlyPlayedGames.Clear();
        foreach (var game in _allGames
                     .Where(game => game.LastPlayedAt is not null)
                     .OrderByDescending(game => game.LastPlayedAt)
                     .ThenBy(game => game.Title, StringComparer.OrdinalIgnoreCase)
                     .Take(8))
        {
            RecentlyPlayedGames.Add(game);
        }
    }

    private static IReadOnlyList<GameCardViewModel> SortCards(
        IEnumerable<GameCardViewModel> cards,
        GameSort sort)
    {
        var cardList = cards.ToList();
        var byId = cardList.ToDictionary(card => card.Id);
        var models = cardList.Select(card => new Game
        {
            Id = card.Id,
            Title = card.Title,
            ExecutablePath = card.ExecutablePath,
            InstallDirectory = card.InstallDirectory,
            CoverImagePath = card.CoverImagePath,
            AddedAt = card.AddedAt,
            LastPlayedAt = card.LastPlayedAt,
            TotalPlayTime = card.TotalPlayTime,
            IsFavorite = card.IsFavorite,
            Source = card.Source,
            ExternalId = card.ExternalId
        });

        return GameSorting.Sort(models, sort)
            .Select(game => byId[game.Id])
            .ToList();
    }

    private void HandleException(Exception exception, string operation, string genericMessage)
    {
        if (exception is GameShelfException)
        {
            _logger.LogWarning(exception, "Could not {Operation}.", operation);
            ErrorMessage = exception.Message;
        }
        else
        {
            _logger.LogError(exception, "Unexpected error while trying to {Operation}.", operation);
            ErrorMessage = genericMessage;
        }
    }

    private void RefreshStateProperties()
    {
        OnPropertyChanged(nameof(LibraryTitle));
        OnPropertyChanged(nameof(LibrarySubtitle));
        OnPropertyChanged(nameof(HasVisibleGames));
        OnPropertyChanged(nameof(IsLibrarySelected));
        OnPropertyChanged(nameof(IsFavoritesSelected));
        OnPropertyChanged(nameof(FavoriteCountText));
        OnPropertyChanged(nameof(IsLibraryEmpty));
        OnPropertyChanged(nameof(HasNoSearchResults));
        OnPropertyChanged(nameof(HasNoFavorites));
        OnPropertyChanged(nameof(IsErrorVisible));
        OnPropertyChanged(nameof(IsStatusVisible));
        OnPropertyChanged(nameof(ShowErrorState));
        OnPropertyChanged(nameof(HasRecentlyPlayed));
        OnPropertyChanged(nameof(ShowRecentlyPlayedSection));
        OnPropertyChanged(nameof(IsRecentlyPlayedEmpty));
        OnPropertyChanged(nameof(StatsTotalGamesText));
        OnPropertyChanged(nameof(StatsFavoritesText));
        OnPropertyChanged(nameof(StatsTotalPlayTimeText));
        OnPropertyChanged(nameof(StatsPlayedThisWeekText));
        OnPropertyChanged(nameof(StatsMostPlayedText));
        OnPropertyChanged(nameof(StatsRecentlyPlayedText));
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(IsUpdateBannerVisible));
        OnPropertyChanged(nameof(UpdateBannerTitle));
        OnPropertyChanged(nameof(UpdateReleaseNotes));
        OnPropertyChanged(nameof(HasUpdateReleaseNotes));
        OnPropertyChanged(nameof(ShowDownloadUpdateButton));
        OnPropertyChanged(nameof(ShowRestartToUpdateButton));
        OnPropertyChanged(nameof(ShowUpdateDownloadProgress));
        OnPropertyChanged(nameof(UpdateDownloadProgressText));
        LoadCommand.NotifyCanExecuteChanged();
        RefreshCommand.NotifyCanExecuteChanged();
        AddGameCommand.NotifyCanExecuteChanged();
        AddFolderCommand.NotifyCanExecuteChanged();
        DetectGamesCommand.NotifyCanExecuteChanged();
        ToggleFavoriteCommand.NotifyCanExecuteChanged();
        PlayGameCommand.NotifyCanExecuteChanged();
        ChangeCoverCommand.NotifyCanExecuteChanged();
        GeneratePlaceholderCoverCommand.NotifyCanExecuteChanged();
        RemoveGameCommand.NotifyCanExecuteChanged();
        RenameGameCommand.NotifyCanExecuteChanged();
        FetchCoverArtCommand.NotifyCanExecuteChanged();
        CheckForUpdatesCommand.NotifyCanExecuteChanged();
        DownloadUpdateCommand.NotifyCanExecuteChanged();
        RestartToUpdateCommand.NotifyCanExecuteChanged();
    }
}
