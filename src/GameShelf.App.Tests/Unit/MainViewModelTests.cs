using GameShelf.App.Services;
using GameShelf.App.Theme;
using GameShelf.App.ViewModels;
using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GameShelf.App.Tests.Unit;

public sealed class MainViewModelTests
{
    [Fact]
    public void Constructor_LogsInitialization()
    {
        var logger = new RecordingLogger<MainViewModel>();

        _ = CreateViewModel(new FakeGameLibraryService(), new FakeFilePickerService(), logger);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("Main view model created.", entry.Message);
    }

    [Fact]
    public void ShellContent_DescribesTheEmptyLibrary()
    {
        var viewModel = CreateViewModel(new FakeGameLibraryService(), new FakeFilePickerService());

        Assert.Equal("Library", viewModel.LibraryTitle);
        Assert.Equal("Your library is empty", viewModel.EmptyStateTitle);
        Assert.Contains("Add your first game", viewModel.EmptyStateMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InitializeAsync_EmptyLibrary_ShowsEmptyStateNotNoSearchResults()
    {
        var viewModel = CreateViewModel(new FakeGameLibraryService(), new FakeFilePickerService());

        await viewModel.InitializeAsync();

        Assert.False(viewModel.IsLoading);
        Assert.True(viewModel.IsLibraryEmpty);
        Assert.False(viewModel.HasNoSearchResults);
        Assert.Empty(viewModel.Games);
    }

    [Fact]
    public async Task InitializeAsync_DefaultTitleSort_AndSearchFiltersClientSide()
    {
        var libraryService = new FakeGameLibraryService
        {
            Games =
            [
                CreateGame("Beta"),
                CreateGame("Alpha")
            ]
        };
        var viewModel = CreateViewModel(libraryService, new FakeFilePickerService());

        await viewModel.InitializeAsync();

        // v7 default sort is Title (GameSorting), applied client-side.
        Assert.Equal(new[] { "Alpha", "Beta" }, viewModel.Games.Select(game => game.Title));

        viewModel.SearchText = "alp";
        Assert.Equal(new[] { "Alpha" }, viewModel.Games.Select(game => game.Title));
        Assert.False(viewModel.IsLibraryEmpty);
        Assert.False(viewModel.HasNoSearchResults);

        viewModel.SearchText = "missing";
        Assert.Empty(viewModel.Games);
        Assert.False(viewModel.IsLibraryEmpty);
        Assert.True(viewModel.HasNoSearchResults);
    }

    [Fact]
    public async Task AddGameCommand_UsesFileNameDefaultsAndReloadsLibrary()
    {
        var executablePath = CreateTempExecutablePath("Space Game", "SpaceGame.exe");
        var libraryService = new FakeGameLibraryService();
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedPath = executablePath });
        await viewModel.InitializeAsync();

        await viewModel.AddGameCommand.ExecuteAsync(null);

        Assert.Equal("SpaceGame", libraryService.LastAddedTitle);
        Assert.Equal(executablePath, libraryService.LastAddedExecutablePath);
        Assert.Equal(Path.GetDirectoryName(executablePath), libraryService.LastAddedInstallDirectory);
        Assert.Null(libraryService.LastAddedCoverImagePath);
        Assert.Equal(new[] { "SpaceGame" }, viewModel.Games.Select(game => game.Title));
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task AddGameCommand_DuplicateGame_ShowsErrorMessage()
    {
        var executablePath = CreateTempExecutablePath("SpaceGame.exe");
        var libraryService = new FakeGameLibraryService
        {
            AddException = new DuplicateGameException(executablePath)
        };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedPath = executablePath });
        await viewModel.InitializeAsync();

        await viewModel.AddGameCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsAdding);
        Assert.True(viewModel.IsErrorVisible);
        Assert.Contains(executablePath, viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddGameCommand_CancelledPicker_ChangesNoStateAndShowsNoError()
    {
        var viewModel = CreateViewModel(new FakeGameLibraryService(), new FakeFilePickerService());
        await viewModel.InitializeAsync();
        viewModel.ErrorMessage = "Existing message";

        await viewModel.AddGameCommand.ExecuteAsync(null);

        Assert.Equal("Existing message", viewModel.ErrorMessage);
        // IsLibraryEmpty is false while an error message is shown (by design);
        // cancelling must not change that state either.
        Assert.False(viewModel.IsLibraryEmpty);
        Assert.Empty(viewModel.Games);
    }

    [Fact]
    public async Task AddGameCommand_MissingSelectedFile_ShowsClearErrorWithoutCallingBackend()
    {
        var executablePath = Path.Combine(
            Path.GetTempPath(),
            $"gameshelf-missing-{Guid.NewGuid():N}",
            "MissingGame.exe");
        var libraryService = new FakeGameLibraryService();
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedPath = executablePath });
        await viewModel.InitializeAsync();

        await viewModel.AddGameCommand.ExecuteAsync(null);

        Assert.Null(libraryService.LastAddedExecutablePath);
        Assert.Contains("could not be found", viewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("moved or deleted", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Commands_AreDisabledWhileLoading()
    {
        var viewModel = CreateViewModel(new FakeGameLibraryService(), new FakeFilePickerService());

        Assert.True(viewModel.IsLoading);
        Assert.False(viewModel.LoadCommand.CanExecute(null));
        Assert.False(viewModel.RefreshCommand.CanExecute(null));
        Assert.False(viewModel.AddGameCommand.CanExecute(null));
        Assert.False(viewModel.AddFolderCommand.CanExecute(null));
    }

    [Fact]
    public async Task InitializeAsync_StorageFailure_ShowsErrorState()
    {
        var libraryService = new FakeGameLibraryService
        {
            GetAllException = new GameStorageException(
                "Failed to read the game library.",
                new InvalidOperationException("Database unavailable."))
        };
        var viewModel = CreateViewModel(libraryService, new FakeFilePickerService());

        await viewModel.InitializeAsync();

        Assert.False(viewModel.IsLoading);
        Assert.False(viewModel.IsLibraryEmpty);
        Assert.True(viewModel.ShowErrorState);
        Assert.Equal("Failed to read the game library.", viewModel.ErrorMessage);
    }


    [Fact]
    public async Task ToggleFavorite_AndFavoritesFilter_WorkTogether()
    {
        var favorite = CreateGame("Favorite Game", isFavorite: true);
        var other = CreateGame("Other Game");
        var libraryService = new FakeGameLibraryService { Games = [favorite, other] };
        var viewModel = CreateViewModel(libraryService, new FakeFilePickerService());
        await viewModel.InitializeAsync();

        viewModel.ShowFavoritesCommand.Execute(null);
        Assert.Equal(new[] { "Favorite Game" }, viewModel.Games.Select(game => game.Title));
        Assert.True(viewModel.IsFavoritesSelected);

        var otherCard = viewModel.Games.SingleOrDefault(game => game.Title == "Other Game");
        Assert.Null(otherCard);

        viewModel.ShowLibraryCommand.Execute(null);
        otherCard = viewModel.Games.Single(game => game.Title == "Other Game");
        await viewModel.ToggleFavoriteCommand.ExecuteAsync(otherCard);

        Assert.True(otherCard.IsFavorite);
        Assert.Equal(other.Id, libraryService.LastFavoriteGameId);
        Assert.True(libraryService.LastFavoriteValue);

        viewModel.ShowFavoritesCommand.Execute(null);
        Assert.Equal(
            new[] { "Favorite Game", "Other Game" },
            viewModel.Games.Select(game => game.Title));
    }

    [Fact]
    public async Task PlayGame_MarksRunningDisablesPlayAndRefreshesAfterExit()
    {
        var game = CreateGame("Playable Game");
        var libraryService = new FakeGameLibraryService { Games = [game] };
        var launched = new FakeLaunchedGame();
        var launchService = new FakeGameLaunchService { LaunchedGame = launched };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            launchService: launchService);
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);

        await viewModel.PlayGameCommand.ExecuteAsync(card);

        Assert.Equal(game.Id, launchService.LastLaunchedGameId);
        Assert.True(card.IsRunning);
        Assert.Equal("Running", card.PlayButtonText);
        Assert.False(viewModel.PlayGameCommand.CanExecute(card));

        game.TotalPlayTime = TimeSpan.FromMinutes(45);
        game.LastPlayedAt = launched.StartedAtUtc;
        launched.Complete(TimeSpan.FromMinutes(45));
        await Task.Delay(600);

        Assert.False(card.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(45), card.TotalPlayTime);
        Assert.Contains("45m played", card.Subtitle, StringComparison.Ordinal);
        Assert.True(viewModel.PlayGameCommand.CanExecute(card));
    }

    [Fact]
    public async Task PlayGame_BackendError_ShowsErrorMessage()
    {
        var game = CreateGame("Missing Game");
        var viewModel = CreateViewModel(
            new FakeGameLibraryService { Games = [game] },
            new FakeFilePickerService(),
            launchService: new FakeGameLaunchService
            {
                LaunchException = new GameValidationException("Executable file was not found.")
            });
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);

        await viewModel.PlayGameCommand.ExecuteAsync(card);

        Assert.False(card.IsRunning);
        Assert.Equal("Executable file was not found.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task AddFolderCommand_ShowsSummaryToastAndReloadsLibrary()
    {
        var added = CreateGame("Folder Game", coverImagePath: @"C:\Covers\folder.png");
        var libraryService = new FakeGameLibraryService
        {
            FolderResult = new AddGamesResult(
                [added],
                SkippedDuplicates: 2,
                Errors: ["Broken.exe: invalid path"])
        };
        var folderPath = Path.Combine(Path.GetTempPath(), $"gameshelf-folder-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folderPath);
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedFolderPath = folderPath });
        await viewModel.InitializeAsync();

        await viewModel.AddFolderCommand.ExecuteAsync(null);

        Assert.Equal(folderPath, libraryService.LastFolderPath);
        Assert.True(libraryService.LastFolderRecursive);
        Assert.Equal(new[] { "Folder Game" }, viewModel.Games.Select(game => game.Title));
        Assert.Contains("Added 1 game(s)", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("skipped 2 duplicate(s)", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("1 error(s)", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.True(viewModel.IsStatusVisible);
    }

    [Fact]
    public async Task ChangeCover_SameStoredPath_IncrementsCacheKey()
    {
        var coverPath = Path.Combine(Path.GetTempPath(), "covers", "same-game.png");
        var game = CreateGame("Cover Game", coverImagePath: coverPath);
        var imagePath = CreateTempExecutablePath("new-cover.png");
        var libraryService = new FakeGameLibraryService
        {
            Games = [game],
            StoredCoverPath = coverPath
        };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedCoverPath = imagePath });
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);
        var originalCacheKey = card.CoverCacheKey;

        await viewModel.ChangeCoverCommand.ExecuteAsync(card);

        Assert.Equal(imagePath, libraryService.LastCoverSourcePath);
        Assert.Equal(coverPath, card.CoverImagePath);
        Assert.Equal(originalCacheKey + 1, card.CoverCacheKey);
    }

    [Fact]
    public async Task ChangeCover_InvalidExtension_ShowsErrorWithoutCallingBackend()
    {
        var game = CreateGame("Cover Game");
        var imagePath = CreateTempExecutablePath("cover.gif");
        var libraryService = new FakeGameLibraryService { Games = [game] };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService { SelectedCoverPath = imagePath });
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);

        await viewModel.ChangeCoverCommand.ExecuteAsync(card);

        Assert.Null(libraryService.LastCoverSourcePath);
        Assert.Contains("PNG, JPG, WEBP or BMP", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GeneratePlaceholderCover_UpdatesCardAndCacheKey()
    {
        var game = CreateGame("Placeholder Game");
        var libraryService = new FakeGameLibraryService { Games = [game] };
        var viewModel = CreateViewModel(libraryService, new FakeFilePickerService());
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);

        await viewModel.GeneratePlaceholderCoverCommand.ExecuteAsync(card);

        Assert.Equal(game.Id, libraryService.LastPlaceholderGameId);
        Assert.NotNull(card.CoverImagePath);
        Assert.Equal(1, card.CoverCacheKey);
    }

    [Fact]
    public async Task DismissError_AndClearFilters_RestoreLibraryState()
    {
        var favorite = CreateGame("Favorite Game", isFavorite: true);
        var other = CreateGame("Other Game");
        var viewModel = CreateViewModel(
            new FakeGameLibraryService { Games = [favorite, other] },
            new FakeFilePickerService());
        await viewModel.InitializeAsync();

        viewModel.ShowFavoritesCommand.Execute(null);
        viewModel.SearchText = "missing";
        viewModel.ErrorMessage = "Temporary error";

        Assert.Equal("Favorites", viewModel.LibraryTitle);
        Assert.Contains("starred", viewModel.LibrarySubtitle, StringComparison.Ordinal);
        Assert.True(viewModel.HasNoSearchResults);
        Assert.True(viewModel.IsErrorVisible);

        viewModel.DismissErrorCommand.Execute(null);
        viewModel.ClearFiltersCommand.Execute(null);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.ShowFavoritesOnly);
        Assert.Equal(string.Empty, viewModel.SearchText);
        Assert.Equal(
            new[] { "Favorite Game", "Other Game" },
            viewModel.Games.Select(game => game.Title));
    }

    [Fact]
    public async Task SortDropdown_OrdersGamesAndPersistsSelection()
    {
        var now = DateTime.UtcNow;
        var alpha = CreateGame(
            "Alpha",
            addedAt: now.AddDays(-3),
            lastPlayedAt: now.AddDays(-2),
            totalPlayTime: TimeSpan.FromHours(1));
        var beta = CreateGame(
            "Beta",
            isFavorite: true,
            addedAt: now.AddDays(-1),
            lastPlayedAt: now.AddHours(-1),
            totalPlayTime: TimeSpan.FromHours(5));
        var gamma = CreateGame("Gamma", addedAt: now.AddDays(-2));
        var settings = new FakeSettingsService();
        var viewModel = CreateViewModel(
            new FakeGameLibraryService { Games = [alpha, beta, gamma] },
            new FakeFilePickerService(),
            settingsService: settings);
        await viewModel.InitializeAsync();

        Assert.Equal(new[] { "Alpha", "Beta", "Gamma" }, viewModel.Games.Select(game => game.Title));

        viewModel.SelectedSort = GameSort.MostPlayed;
        Assert.Equal(new[] { "Beta", "Alpha", "Gamma" }, viewModel.Games.Select(game => game.Title));

        viewModel.SelectedSort = GameSort.RecentlyAdded;
        Assert.Equal(new[] { "Beta", "Gamma", "Alpha" }, viewModel.Games.Select(game => game.Title));

        viewModel.SelectedSort = GameSort.FavoritesFirst;
        Assert.Equal(new[] { "Beta", "Alpha", "Gamma" }, viewModel.Games.Select(game => game.Title));
        await Task.Delay(50);
        Assert.Equal(nameof(GameSort.FavoritesFirst), settings.Values["library.sort"]);

        viewModel.ShowFavoritesCommand.Execute(null);
        viewModel.SearchText = "bet";
        Assert.Equal(new[] { "Beta" }, viewModel.Games.Select(game => game.Title));
    }

    [Fact]
    public async Task Settings_LoadThemeSortTrayAndStartup_AndThemeChangePersists()
    {
        var settings = new FakeSettingsService();
        settings.Values["theme.variant"] = "liquid";
        settings.Values["library.sort"] = nameof(GameSort.MostPlayed);
        settings.Values["app.minimizeToTray"] = bool.TrueString;
        settings.Values["app.startWithWindows"] = bool.TrueString;
        var startup = new FakeStartupService();
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            settingsService: settings,
            startupService: startup);

        await viewModel.InitializeAsync();

        Assert.Equal(GlassVariant.Liquid, viewModel.ThemeVariant);
        Assert.Equal(GameSort.MostPlayed, viewModel.SelectedSort);
        Assert.True(viewModel.MinimizeToTray);
        Assert.True(viewModel.StartWithWindows);

        await viewModel.SetThemeVariantAsync(GlassVariant.Soft);
        Assert.Equal("soft", settings.Values["theme.variant"]);

        viewModel.MinimizeToTray = false;
        viewModel.StartWithWindows = false;
        await Task.Delay(50);
        Assert.Equal(bool.FalseString, settings.Values["app.minimizeToTray"]);
        Assert.Equal(bool.FalseString, settings.Values["app.startWithWindows"]);
        Assert.False(startup.Enabled);
    }

    [Fact]
    public async Task StartWithWindows_FailureRevertsAndShowsError()
    {
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            startupService: new FakeStartupService { FailToSet = true });
        await viewModel.InitializeAsync();

        viewModel.StartWithWindows = true;

        Assert.False(viewModel.StartWithWindows);
        Assert.Equal("Registry unavailable.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task RecentlyPlayedAndStats_AreShownFromBackendData()
    {
        var now = DateTime.UtcNow;
        var older = CreateGame(
            "Older",
            lastPlayedAt: now.AddDays(-3),
            totalPlayTime: TimeSpan.FromHours(2));
        var recent = CreateGame(
            "Recent",
            isFavorite: true,
            lastPlayedAt: now.AddHours(-2),
            totalPlayTime: TimeSpan.FromHours(4));
        var never = CreateGame("Never");
        var viewModel = CreateViewModel(
            new FakeGameLibraryService { Games = [older, recent, never] },
            new FakeFilePickerService());
        await viewModel.InitializeAsync();

        Assert.True(viewModel.ShowRecentlyPlayedSection);
        Assert.True(viewModel.HasRecentlyPlayed);
        Assert.False(viewModel.IsRecentlyPlayedEmpty);
        Assert.Equal(
            new[] { "Recent", "Older" },
            viewModel.RecentlyPlayedGames.Select(game => game.Title));
        Assert.Equal("3", viewModel.StatsTotalGamesText);
        Assert.Equal("1", viewModel.StatsFavoritesText);
        Assert.Equal("6h", viewModel.StatsTotalPlayTimeText);
        Assert.Equal("Recent", viewModel.StatsMostPlayedText);
        Assert.Equal("Recent", viewModel.StatsRecentlyPlayedText);
        Assert.Equal("2", viewModel.StatsPlayedThisWeekText);
    }

    [Fact]
    public async Task RemoveGame_Confirmed_RemovesCardAndRefreshesStats()
    {
        var keep = CreateGame("Keep");
        var remove = CreateGame("Remove", isFavorite: true);
        var libraryService = new FakeGameLibraryService { Games = [keep, remove] };
        var dialog = new FakeDialogService { ConfirmRemoveResult = true };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            dialogService: dialog);
        await viewModel.InitializeAsync();
        var card = viewModel.Games.Single(game => game.Title == "Remove");

        await viewModel.RemoveGameCommand.ExecuteAsync(card);

        Assert.Equal("Remove", dialog.LastConfirmTitle);
        Assert.Equal(remove.Id, libraryService.LastRemovedGameId);
        Assert.Equal(new[] { "Keep" }, viewModel.Games.Select(game => game.Title));
        Assert.Equal("1", viewModel.StatsTotalGamesText);
        Assert.Equal("0", viewModel.StatsFavoritesText);
        Assert.Contains("Removed Remove", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveGame_CancelledOrBackendError_KeepsCard()
    {
        var game = CreateGame("Keep Me");
        var cancelledViewModel = CreateViewModel(
            new FakeGameLibraryService { Games = [game] },
            new FakeFilePickerService(),
            dialogService: new FakeDialogService { ConfirmRemoveResult = false });
        await cancelledViewModel.InitializeAsync();

        await cancelledViewModel.RemoveGameCommand.ExecuteAsync(
            cancelledViewModel.Games.Single());

        Assert.Single(cancelledViewModel.Games);
        Assert.Null(cancelledViewModel.ErrorMessage);

        var failingLibrary = new FakeGameLibraryService
        {
            Games = [game],
            RemoveException = new GameStorageException(
                "Remove failed.",
                new InvalidOperationException("Database unavailable."))
        };
        var failingViewModel = CreateViewModel(
            failingLibrary,
            new FakeFilePickerService(),
            dialogService: new FakeDialogService { ConfirmRemoveResult = true });
        await failingViewModel.InitializeAsync();

        await failingViewModel.RemoveGameCommand.ExecuteAsync(
            failingViewModel.Games.Single());

        Assert.Single(failingViewModel.Games);
        Assert.Equal("Remove failed.", failingViewModel.ErrorMessage);
    }

    [Fact]
    public async Task RenameGame_UpdatesInPlaceResortsAndPreservesSource()
    {
        var steam = CreateGame("Zulu", source: "Steam", externalId: "1145360");
        var alpha = CreateGame("Alpha");
        var libraryService = new FakeGameLibraryService { Games = [steam, alpha] };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            dialogService: new FakeDialogService { RenameResult = "  Aardvark  " });
        await viewModel.InitializeAsync();
        var card = viewModel.Games.Single(game => game.Title == "Zulu");

        await viewModel.RenameGameCommand.ExecuteAsync(card);

        Assert.Equal(steam.Id, libraryService.LastUpdatedGameId);
        Assert.Equal("Aardvark", libraryService.LastUpdatedTitle);
        Assert.Same(card, viewModel.Games[0]);
        Assert.Equal("Aardvark", card.Title);
        Assert.Equal("Steam", card.Source);
        Assert.Equal("1145360", card.ExternalId);
        Assert.Equal("Steam • 1145360", card.SourceText);
    }

    [Fact]
    public async Task FetchCoverArt_SteamGame_UpdatesCardAndCacheKey()
    {
        var coverPath = Path.Combine(Path.GetTempPath(), "covers", "steam-game.jpg");
        var game = CreateGame(
            "Steam Game",
            coverImagePath: coverPath,
            source: "Steam",
            externalId: "1145360");
        var libraryService = new FakeGameLibraryService { Games = [game] };
        var coverArt = new FakeCoverArtService(libraryService) { StoredCoverPath = coverPath };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            coverArtService: coverArt);
        await viewModel.InitializeAsync();
        var card = Assert.Single(viewModel.Games);

        await viewModel.FetchCoverArtCommand.ExecuteAsync(card);

        Assert.Equal(new[] { game.Id }, coverArt.FetchedGameIds);
        Assert.Equal(coverPath, card.CoverImagePath);
        Assert.Equal(1, card.CoverCacheKey);
        Assert.Contains("Fetched cover art", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FetchCoverArt_ManualOrUnavailable_ShowsClearError()
    {
        var manual = CreateGame("Manual Game");
        var manualLibrary = new FakeGameLibraryService { Games = [manual] };
        var manualCoverArt = new FakeCoverArtService(manualLibrary);
        var manualViewModel = CreateViewModel(
            manualLibrary,
            new FakeFilePickerService(),
            coverArtService: manualCoverArt);
        await manualViewModel.InitializeAsync();

        await manualViewModel.FetchCoverArtCommand.ExecuteAsync(
            manualViewModel.Games.Single());

        Assert.Empty(manualCoverArt.FetchedGameIds);
        Assert.Contains("Steam games", manualViewModel.ErrorMessage, StringComparison.Ordinal);

        var steam = CreateGame("Steam Game", source: "Steam", externalId: "42");
        var steamLibrary = new FakeGameLibraryService { Games = [steam] };
        var steamViewModel = CreateViewModel(
            steamLibrary,
            new FakeFilePickerService(),
            coverArtService: new FakeCoverArtService(steamLibrary) { ReturnNull = true });
        await steamViewModel.InitializeAsync();

        await steamViewModel.FetchCoverArtCommand.ExecuteAsync(
            steamViewModel.Games.Single());

        Assert.Contains("No cover art was found", steamViewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("connection", steamViewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DetectGames_ChecklistImportFetchesSteamCoverAndShowsSummary()
    {
        var discovered = new[]
        {
            new DiscoveredGame(
                "Hades",
                Path.Combine(Path.GetTempPath(), "Hades.exe"),
                Path.GetTempPath(),
                "Steam",
                "1145360"),
            new DiscoveredGame(
                "Celeste",
                Path.Combine(Path.GetTempPath(), "Celeste.exe"),
                Path.GetTempPath(),
                "Epic",
                "celeste-id")
        };
        var libraryService = new FakeGameLibraryService();
        var discovery = new FakeGameDiscoveryService(libraryService)
        {
            Discovered = discovered
        };
        var coverArt = new FakeCoverArtService(libraryService);
        var dialog = new FakeDialogService { ChooseReturnsAll = true };
        var viewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            discoveryService: discovery,
            coverArtService: coverArt,
            dialogService: dialog);
        await viewModel.InitializeAsync();

        await viewModel.DetectGamesCommand.ExecuteAsync(null);

        Assert.Equal(discovered, dialog.LastDiscoveredGames);
        Assert.Equal(discovered, discovery.LastImported);
        Assert.Equal(
            new[] { "Celeste", "Hades" },
            viewModel.Games.Select(game => game.Title));
        Assert.Single(coverArt.FetchedGameIds);
        Assert.Contains("Imported 2 detected game(s)", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("Fetched 1 cover(s)", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal("2", viewModel.StatsTotalGamesText);
    }

    [Fact]
    public async Task DetectGames_NoneFoundOrCancelled_ShowsStatusWithoutImport()
    {
        var libraryService = new FakeGameLibraryService();
        var noneViewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            discoveryService: new FakeGameDiscoveryService(libraryService));
        await noneViewModel.InitializeAsync();

        await noneViewModel.DetectGamesCommand.ExecuteAsync(null);

        Assert.Contains("No new Steam or Epic games", noneViewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Empty(noneViewModel.Games);

        var discovered = new[]
        {
            new DiscoveredGame(
                "Hades",
                Path.Combine(Path.GetTempPath(), "Hades.exe"),
                Path.GetTempPath(),
                "Steam",
                "1145360")
        };
        var cancelledDiscovery = new FakeGameDiscoveryService(libraryService)
        {
            Discovered = discovered
        };
        var cancelledViewModel = CreateViewModel(
            libraryService,
            new FakeFilePickerService(),
            discoveryService: cancelledDiscovery,
            dialogService: new FakeDialogService { ChooseResult = null });
        await cancelledViewModel.InitializeAsync();

        await cancelledViewModel.DetectGamesCommand.ExecuteAsync(null);

        Assert.Empty(cancelledDiscovery.LastImported);
        Assert.Contains("No detected games were imported", cancelledViewModel.StatusMessage, StringComparison.Ordinal);
    }

    private static UpdateInfo CreateUpdate(string version = "0.8.0") => new(
        Version.Parse(version),
        $"GameShelf {version}",
        "Release notes for the update.",
        "https://example.invalid/GameShelf-0.8.0.zip",
        "https://example.invalid/releases/v0.8.0");

    [Fact]
    public async Task InitializeAsync_CheckOnStartupEnabled_ShowsUpdateBannerWithNotes()
    {
        var updateService = new FakeUpdateService { AvailableUpdate = CreateUpdate() };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: updateService);

        await viewModel.InitializeAsync();

        Assert.Equal(1, updateService.CheckCount);
        Assert.True(viewModel.CheckForUpdatesOnStartup);
        Assert.Equal("Version 0.7.0", viewModel.CurrentVersionText);
        Assert.True(viewModel.IsUpdateAvailable);
        Assert.True(viewModel.IsUpdateBannerVisible);
        Assert.Equal("Update available: 0.8.0", viewModel.UpdateBannerTitle);
        Assert.Equal("Release notes for the update.", viewModel.UpdateReleaseNotes);
        Assert.True(viewModel.HasUpdateReleaseNotes);
        Assert.True(viewModel.ShowDownloadUpdateButton);
        Assert.False(viewModel.ShowRestartToUpdateButton);
        Assert.Null(viewModel.ErrorMessage);

        viewModel.DismissUpdateCommand.Execute(null);
        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.True(viewModel.IsUpdateAvailable);
    }

    [Fact]
    public async Task InitializeAsync_CheckOnStartupDisabled_SkipsUpdateCheckAndPersists()
    {
        var settings = new FakeSettingsService();
        settings.Values["update.checkOnStartup"] = bool.FalseString;
        var updateService = new FakeUpdateService { AvailableUpdate = CreateUpdate() };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            settingsService: settings,
            updateService: updateService);

        await viewModel.InitializeAsync();

        Assert.False(viewModel.CheckForUpdatesOnStartup);
        Assert.Equal(0, updateService.CheckCount);
        Assert.False(viewModel.IsUpdateAvailable);
        Assert.False(viewModel.IsUpdateBannerVisible);
        // The version label is still populated for Settings.
        Assert.Equal("Version 0.7.0", viewModel.CurrentVersionText);

        viewModel.CheckForUpdatesOnStartup = true;
        await Task.Delay(50);
        Assert.Equal(bool.TrueString, settings.Values["update.checkOnStartup"]);
    }

    [Fact]
    public async Task CheckForUpdatesCommand_NoUpdateOrNetworkNull_ShowsUpToDateStatus()
    {
        // The backend returns null both when up to date and when the network
        // check fails; the UI must treat it as "no banner", never an error.
        var updateService = new FakeUpdateService { AvailableUpdate = null };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: updateService);
        await viewModel.InitializeAsync();

        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.Null(viewModel.ErrorMessage);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Equal(2, updateService.CheckCount);
        Assert.False(viewModel.IsUpdateAvailable);
        Assert.Contains("No update available", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task CheckForUpdatesCommand_CheckThrows_ManualShowsErrorStartupStaysSilent()
    {
        var failing = new FakeUpdateService
        {
            CheckException = new HttpRequestException("Network unavailable.")
        };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: failing);

        await viewModel.InitializeAsync();

        // Startup check failure must not break or error the shell.
        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.Null(viewModel.ErrorMessage);
        Assert.True(viewModel.IsLibraryEmpty);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Contains("Could not check for updates", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadUpdate_ReportsProgressAndEnablesRestart()
    {
        var downloadedPath = Path.Combine(Path.GetTempPath(), "GameShelf-0.8.0.zip");
        var updateService = new FakeUpdateService
        {
            AvailableUpdate = CreateUpdate(),
            DownloadedPath = downloadedPath,
            ProgressReports = [0.25, 0.5, 0.75]
        };
        var restartService = new FakeUpdateRestartService();
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: updateService,
            updateRestartService: restartService);
        await viewModel.InitializeAsync();

        var observedProgress = new List<double>();
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.UpdateDownloadProgress))
            {
                observedProgress.Add(viewModel.UpdateDownloadProgress);
            }
        };

        Assert.True(viewModel.DownloadUpdateCommand.CanExecute(null));
        await viewModel.DownloadUpdateCommand.ExecuteAsync(null);

        Assert.Equal(CreateUpdate(), updateService.LastDownloadedUpdate);
        Assert.Contains(0.5, observedProgress);
        Assert.Equal(1, viewModel.UpdateDownloadProgress);
        Assert.Equal("100%", viewModel.UpdateDownloadProgressText);
        Assert.True(viewModel.ShowUpdateDownloadProgress);
        Assert.True(viewModel.IsUpdateDownloaded);
        Assert.Equal(downloadedPath, viewModel.DownloadedUpdatePath);
        Assert.False(viewModel.ShowDownloadUpdateButton);
        Assert.True(viewModel.ShowRestartToUpdateButton);
        Assert.Contains("Restart to update", viewModel.StatusMessage, StringComparison.Ordinal);

        Assert.True(viewModel.RestartToUpdateCommand.CanExecute(null));
        viewModel.RestartToUpdateCommand.Execute(null);

        Assert.Equal(downloadedPath, restartService.LastPackagePath);
        Assert.Contains("Restarting to update", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task DownloadUpdate_FailureShowsErrorAndRestartFailureKeepsAppRunning()
    {
        var failingDownload = new FakeUpdateService
        {
            AvailableUpdate = CreateUpdate(),
            DownloadException = new HttpRequestException("Connection reset.")
        };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: failingDownload);
        await viewModel.InitializeAsync();

        await viewModel.DownloadUpdateCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsDownloadingUpdate);
        Assert.False(viewModel.IsUpdateDownloaded);
        Assert.Contains("could not be downloaded", viewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.False(viewModel.RestartToUpdateCommand.CanExecute(null));

        var restartService = new FakeUpdateRestartService
        {
            FailToRestart = true,
            RestartError = "The downloaded update could not be found."
        };
        var restartViewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            updateService: new FakeUpdateService { AvailableUpdate = CreateUpdate() },
            updateRestartService: restartService);
        await restartViewModel.InitializeAsync();
        await restartViewModel.DownloadUpdateCommand.ExecuteAsync(null);
        restartViewModel.RestartToUpdateCommand.Execute(null);

        Assert.Equal(
            "The downloaded update could not be found.",
            restartViewModel.ErrorMessage);
        Assert.True(restartViewModel.IsUpdateDownloaded);
    }

    [Fact]
    public async Task CheckForUpdatesCommand_FindsUpdateAfterStartupCheckWasOff()
    {
        var settings = new FakeSettingsService();
        settings.Values["update.checkOnStartup"] = bool.FalseString;
        var updateService = new FakeUpdateService { AvailableUpdate = CreateUpdate() };
        var viewModel = CreateViewModel(
            new FakeGameLibraryService(),
            new FakeFilePickerService(),
            settingsService: settings,
            updateService: updateService);
        await viewModel.InitializeAsync();
        Assert.False(viewModel.IsUpdateBannerVisible);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Equal(1, updateService.CheckCount);
        Assert.True(viewModel.IsUpdateBannerVisible);
        Assert.Equal("Update available: 0.8.0", viewModel.UpdateBannerTitle);
    }

    private static MainViewModel CreateViewModel(
        FakeGameLibraryService libraryService,
        FakeFilePickerService filePickerService,
        RecordingLogger<MainViewModel>? logger = null,
        FakeGameLaunchService? launchService = null,
        FakeSettingsService? settingsService = null,
        FakeLibraryStatsService? statsService = null,
        FakeGameDiscoveryService? discoveryService = null,
        FakeCoverArtService? coverArtService = null,
        FakeDialogService? dialogService = null,
        FakeStartupService? startupService = null,
        FakeUpdateService? updateService = null,
        FakeUpdateRestartService? updateRestartService = null,
        GlassVariantOptions? variantOptions = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGameLibraryService>(libraryService);
        services.AddSingleton<IGameLaunchService>(launchService ?? new FakeGameLaunchService());
        services.AddSingleton<ISettingsService>(settingsService ?? new FakeSettingsService());
        services.AddSingleton<ILibraryStatsService>(
            statsService ?? new FakeLibraryStatsService(libraryService));
        services.AddSingleton<IGameDiscoveryService>(
            discoveryService ?? new FakeGameDiscoveryService(libraryService));
        services.AddSingleton<ICoverArtService>(
            coverArtService ?? new FakeCoverArtService(libraryService));
        services.AddSingleton<IUpdateService>(updateService ?? new FakeUpdateService());
        var serviceProvider = services.BuildServiceProvider();

        return new MainViewModel(
            logger ?? new RecordingLogger<MainViewModel>(),
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            filePickerService,
            dialogService ?? new FakeDialogService(),
            startupService ?? new FakeStartupService(),
            updateRestartService ?? new FakeUpdateRestartService(),
            variantOptions ?? new GlassVariantOptions(GlassVariant.Soft));
    }

    private static string CreateTempExecutablePath(params string[] pathParts)
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"gameshelf-tests-{Guid.NewGuid():N}");
        var executablePath = Path.Combine([directory, .. pathParts]);
        Directory.CreateDirectory(Path.GetDirectoryName(executablePath)!);
        File.WriteAllText(executablePath, string.Empty);
        return executablePath;
    }

    private static Game CreateGame(
        string title,
        bool isFavorite = false,
        string? coverImagePath = null,
        DateTime? addedAt = null,
        DateTime? lastPlayedAt = null,
        TimeSpan? totalPlayTime = null,
        string source = "Manual",
        string? externalId = null) => new()
    {
        Id = Guid.NewGuid(),
        Title = title,
        ExecutablePath = Path.Combine(Path.GetTempPath(), $"{title}.exe"),
        CoverImagePath = coverImagePath,
        AddedAt = addedAt ?? DateTime.UtcNow,
        LastPlayedAt = lastPlayedAt,
        TotalPlayTime = totalPlayTime ?? TimeSpan.Zero,
        IsFavorite = isFavorite,
        Source = source,
        ExternalId = externalId
    };

    private sealed class FakeFilePickerService : IFilePickerService
    {
        public string? SelectedPath { get; init; }

        public string? SelectedFolderPath { get; init; }

        public string? SelectedCoverPath { get; init; }

        public string? PickExecutableFile() => SelectedPath;

        public string? PickFolder() => SelectedFolderPath;

        public string? PickCoverImageFile() => SelectedCoverPath;
    }

    private sealed class FakeLaunchedGame : ILaunchedGame
    {
        private readonly TaskCompletionSource<TimeSpan> _exit =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int ProcessId => 1234;

        public DateTime StartedAtUtc { get; } = DateTime.UtcNow;

        public Task<TimeSpan> WaitForExitAsync(CancellationToken cancellationToken = default) =>
            _exit.Task;

        public void Complete(TimeSpan duration) => _exit.TrySetResult(duration);
    }

    private sealed class FakeGameLaunchService : IGameLaunchService
    {
        public ILaunchedGame LaunchedGame { get; init; } = new FakeLaunchedGame();

        public Exception? LaunchException { get; init; }

        public Guid? LastLaunchedGameId { get; private set; }

        public Task<ILaunchedGame> LaunchAsync(
            Guid gameId,
            CancellationToken cancellationToken = default)
        {
            LastLaunchedGameId = gameId;
            if (LaunchException is not null)
            {
                throw LaunchException;
            }

            return Task.FromResult(LaunchedGame);
        }
    }

    private sealed class FakeGameLibraryService : IGameLibraryService
    {
        public List<Game> Games { get; init; } = [];

        public Exception? GetAllException { get; init; }

        public Exception? AddException { get; init; }

        public string? LastAddedTitle { get; private set; }

        public string? LastAddedExecutablePath { get; private set; }

        public string? LastAddedInstallDirectory { get; private set; }

        public string? LastAddedCoverImagePath { get; private set; }

        public AddGamesResult? FolderResult { get; init; }

        public string? LastFolderPath { get; private set; }

        public bool LastFolderRecursive { get; private set; }

        public Guid? LastFavoriteGameId { get; private set; }

        public bool? LastFavoriteValue { get; private set; }

        public string? StoredCoverPath { get; init; }

        public string? LastCoverSourcePath { get; private set; }

        public Guid? LastPlaceholderGameId { get; private set; }

        public Guid? LastRemovedGameId { get; private set; }

        public Guid? LastUpdatedGameId { get; private set; }

        public string? LastUpdatedTitle { get; private set; }

        public Exception? RemoveException { get; init; }

        public Exception? UpdateException { get; init; }

        public Task<Game> AddGameAsync(
            string title,
            string executablePath,
            string? installDirectory = null,
            string? coverImagePath = null,
            CancellationToken cancellationToken = default)
        {
            if (AddException is not null)
            {
                throw AddException;
            }

            LastAddedTitle = title;
            LastAddedExecutablePath = executablePath;
            LastAddedInstallDirectory = installDirectory;
            LastAddedCoverImagePath = coverImagePath;

            var game = new Game
            {
                Id = Guid.NewGuid(),
                Title = title,
                ExecutablePath = executablePath,
                InstallDirectory = installDirectory,
                CoverImagePath = coverImagePath,
                AddedAt = DateTime.UtcNow,
                LastPlayedAt = null,
                TotalPlayTime = TimeSpan.Zero
            };
            Games.Add(game);
            return Task.FromResult(game);
        }

        public Task<IReadOnlyList<Game>> GetAllGamesAsync(CancellationToken cancellationToken = default)
        {
            if (GetAllException is not null)
            {
                throw GetAllException;
            }

            return Task.FromResult<IReadOnlyList<Game>>(Games.ToList());
        }

        public Task<Game> GetGameByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var game = Games.SingleOrDefault(item => item.Id == id)
                ?? throw new GameNotFoundException(id);
            return Task.FromResult(game);
        }

        public Task<Game> UpdateGameAsync(
            Guid id,
            string title,
            string executablePath,
            string? installDirectory = null,
            string? coverImagePath = null,
            CancellationToken cancellationToken = default)
        {
            if (UpdateException is not null)
            {
                throw UpdateException;
            }

            LastUpdatedGameId = id;
            LastUpdatedTitle = title;
            var game = Games.Single(item => item.Id == id);
            game.Title = title;
            game.ExecutablePath = executablePath;
            game.InstallDirectory = installDirectory;
            game.CoverImagePath = coverImagePath;
            // Source/ExternalId intentionally preserved, matching the backend.
            return Task.FromResult(game);
        }

        public Task RemoveGameAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (RemoveException is not null)
            {
                throw RemoveException;
            }

            LastRemovedGameId = id;
            Games.RemoveAll(item => item.Id == id);
            return Task.CompletedTask;
        }

        public Task<Game> SetFavoriteAsync(
            Guid id,
            bool isFavorite,
            CancellationToken cancellationToken = default)
        {
            LastFavoriteGameId = id;
            LastFavoriteValue = isFavorite;
            var game = Games.Single(item => item.Id == id);
            game.IsFavorite = isFavorite;
            return Task.FromResult(game);
        }

        public Task<AddGamesResult> AddGamesFromFolderAsync(
            string folderPath,
            bool recursive = true,
            CancellationToken cancellationToken = default)
        {
            LastFolderPath = folderPath;
            LastFolderRecursive = recursive;
            var result = FolderResult ?? new AddGamesResult([], 0, []);
            Games.AddRange(result.Added);
            return Task.FromResult(result);
        }

        public Task<Game> SetCoverAsync(
            Guid id,
            string sourceImagePath,
            CancellationToken cancellationToken = default)
        {
            LastCoverSourcePath = sourceImagePath;
            var game = Games.Single(item => item.Id == id);
            game.CoverImagePath = StoredCoverPath ?? sourceImagePath;
            return Task.FromResult(game);
        }

        public Task<Game> GeneratePlaceholderCoverAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            LastPlaceholderGameId = id;
            var game = Games.Single(item => item.Id == id);
            game.CoverImagePath = Path.Combine(Path.GetTempPath(), "covers", $"{id}.png");
            return Task.FromResult(game);
        }

        public Task<Game> RecordPlaySessionAsync(
            Guid id,
            TimeSpan duration,
            DateTime? playedAtUtc = null,
            CancellationToken cancellationToken = default)
        {
            var game = Games.Single(item => item.Id == id);
            game.TotalPlayTime += duration;
            game.LastPlayedAt = playedAtUtc ?? DateTime.UtcNow;
            return Task.FromResult(game);
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);

        public Exception? GetException { get; init; }

        public Exception? SetException { get; init; }

        public Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            if (GetException is not null)
            {
                throw GetException;
            }

            return Task.FromResult(Values.TryGetValue(key, out var value) ? value : null);
        }

        public Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
        {
            if (SetException is not null)
            {
                throw SetException;
            }

            Values[key] = value;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeLibraryStatsService(FakeGameLibraryService libraryService)
        : ILibraryStatsService
    {
        public LibraryStats? Result { get; init; }

        public Exception? GetException { get; init; }

        public Task<LibraryStats> GetStatsAsync(CancellationToken cancellationToken = default)
        {
            if (GetException is not null)
            {
                throw GetException;
            }

            if (Result is not null)
            {
                return Task.FromResult(Result);
            }

            var games = libraryService.Games;
            var weekAgo = DateTime.UtcNow.AddDays(-7);
            return Task.FromResult(new LibraryStats(
                games.Count,
                games.Count(game => game.IsFavorite),
                TimeSpan.FromTicks(games.Sum(game => game.TotalPlayTime.Ticks)),
                games.Where(game => game.TotalPlayTime > TimeSpan.Zero)
                    .OrderByDescending(game => game.TotalPlayTime)
                    .FirstOrDefault(),
                games.Where(game => game.LastPlayedAt is not null)
                    .OrderByDescending(game => game.LastPlayedAt)
                    .FirstOrDefault(),
                games.Count(game => game.LastPlayedAt >= weekAgo)));
        }
    }

    private sealed class FakeGameDiscoveryService(FakeGameLibraryService libraryService)
        : IGameDiscoveryService
    {
        public IReadOnlyList<DiscoveredGame> Discovered { get; init; } = [];

        public AddGamesResult? ImportResult { get; init; }

        public Exception? DiscoverException { get; init; }

        public List<DiscoveredGame> LastImported { get; private set; } = [];

        public Task<IReadOnlyList<DiscoveredGame>> DiscoverAsync(
            CancellationToken cancellationToken = default)
        {
            if (DiscoverException is not null)
            {
                throw DiscoverException;
            }

            return Task.FromResult(Discovered);
        }

        public Task<AddGamesResult> ImportDiscoveredAsync(
            IEnumerable<DiscoveredGame> games,
            CancellationToken cancellationToken = default)
        {
            LastImported = games.ToList();
            if (ImportResult is not null)
            {
                libraryService.Games.AddRange(ImportResult.Added);
                return Task.FromResult(ImportResult);
            }

            var added = LastImported.Select(game => new Game
            {
                Id = Guid.NewGuid(),
                Title = game.Title,
                ExecutablePath = game.ExecutablePath,
                InstallDirectory = game.InstallDirectory,
                AddedAt = DateTime.UtcNow,
                Source = game.Source,
                ExternalId = game.ExternalId
            }).ToList();
            libraryService.Games.AddRange(added);
            return Task.FromResult(new AddGamesResult(added, 0, []));
        }
    }

    private sealed class FakeCoverArtService(FakeGameLibraryService libraryService)
        : ICoverArtService
    {
        public bool ReturnNull { get; init; }

        public Exception? FetchException { get; init; }

        public string? StoredCoverPath { get; init; }

        public List<Guid> FetchedGameIds { get; } = [];

        public Task<Game?> TryFetchCoverAsync(
            Guid gameId,
            CancellationToken cancellationToken = default)
        {
            FetchedGameIds.Add(gameId);
            if (FetchException is not null)
            {
                throw FetchException;
            }

            if (ReturnNull)
            {
                return Task.FromResult<Game?>(null);
            }

            var game = libraryService.Games.Single(item => item.Id == gameId);
            game.CoverImagePath = StoredCoverPath ??
                Path.Combine(Path.GetTempPath(), "covers", $"{gameId}.jpg");
            return Task.FromResult<Game?>(game);
        }
    }

    private sealed class FakeDialogService : IDialogService
    {
        public bool ConfirmRemoveResult { get; init; } = true;

        public string? RenameResult { get; init; }

        public IReadOnlyList<DiscoveredGame>? ChooseResult { get; init; }

        public bool ChooseReturnsAll { get; init; }

        public string? LastConfirmTitle { get; private set; }

        public string? LastRenameTitle { get; private set; }

        public IReadOnlyList<DiscoveredGame>? LastDiscoveredGames { get; private set; }

        public bool ConfirmRemoveGame(string title)
        {
            LastConfirmTitle = title;
            return ConfirmRemoveResult;
        }

        public string? PromptRenameGame(string currentTitle)
        {
            LastRenameTitle = currentTitle;
            return RenameResult;
        }

        public IReadOnlyList<DiscoveredGame>? ChooseDiscoveredGames(
            IReadOnlyList<DiscoveredGame> games)
        {
            LastDiscoveredGames = games;
            return ChooseReturnsAll ? games : ChooseResult;
        }
    }

    private sealed class FakeStartupService : IStartupService
    {
        public bool Enabled { get; set; }

        public bool FailToSet { get; init; }

        public bool IsEnabled() => Enabled;

        public bool TrySetEnabled(bool enabled, out string? error)
        {
            if (FailToSet)
            {
                error = "Registry unavailable.";
                return false;
            }

            Enabled = enabled;
            error = null;
            return true;
        }
    }

    private sealed class FakeUpdateService : IUpdateService
    {
        public Version CurrentVersion { get; init; } = new(0, 7, 0);

        public UpdateInfo? AvailableUpdate { get; init; }

        public Exception? CheckException { get; init; }

        public Exception? DownloadException { get; init; }

        public string DownloadedPath { get; init; } =
            Path.Combine(Path.GetTempPath(), "GameShelf-update.zip");

        public IReadOnlyList<double> ProgressReports { get; init; } = [];

        public int CheckCount { get; private set; }

        public UpdateInfo? LastDownloadedUpdate { get; private set; }

        public Task<UpdateInfo?> CheckForUpdateAsync(
            CancellationToken cancellationToken = default)
        {
            CheckCount++;
            if (CheckException is not null)
            {
                throw CheckException;
            }

            return Task.FromResult(AvailableUpdate);
        }

        public Task<string> DownloadUpdateAsync(
            UpdateInfo update,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            LastDownloadedUpdate = update;
            if (DownloadException is not null)
            {
                throw DownloadException;
            }

            foreach (var value in ProgressReports)
            {
                progress?.Report(value);
            }

            return Task.FromResult(DownloadedPath);
        }
    }

    private sealed class FakeUpdateRestartService : IUpdateRestartService
    {
        public bool FailToRestart { get; init; }

        public string? RestartError { get; init; }

        public string? LastPackagePath { get; private set; }

        public bool TryRestartToUpdate(string downloadedPackagePath, out string? error)
        {
            LastPackagePath = downloadedPackagePath;
            if (FailToRestart)
            {
                error = RestartError ?? "Restart failed.";
                return false;
            }

            error = null;
            return true;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
