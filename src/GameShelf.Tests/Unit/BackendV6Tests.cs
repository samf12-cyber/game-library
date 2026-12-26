using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using GameShelf.Core.Services;
using Xunit;

namespace GameShelf.Tests.Unit;

public sealed class BackendV6Tests
{
    private static async Task<(GameLibraryService Service, Game Game)> SeedAsync()
    {
        var service = new GameLibraryService(new InMemoryGameRepository());
        var exe = Path.Combine(Path.GetTempPath(), "gameshelf-v6", "Hades.exe");
        var game = await service.AddGameAsync("Hades", exe);
        return (service, game);
    }

    [Fact]
    public async Task SetFavoriteAsync_TogglesAndPersists()
    {
        var (service, game) = await SeedAsync();
        Assert.False(game.IsFavorite);
        var fav = await service.SetFavoriteAsync(game.Id, true);
        Assert.True(fav.IsFavorite);
        var unfav = await service.SetFavoriteAsync(game.Id, false);
        Assert.False(unfav.IsFavorite);
    }

    [Fact]
    public async Task SetFavoriteAsync_Missing_ThrowsNotFound()
    {
        var (service, _) = await SeedAsync();
        await Assert.ThrowsAsync<GameNotFoundException>(() => service.SetFavoriteAsync(Guid.NewGuid(), true));
    }

    [Fact]
    public async Task RecordPlaySessionAsync_AddsDurationAndStampsLastPlayed()
    {
        var (service, game) = await SeedAsync();
        var when = new DateTime(2026, 12, 27, 1, 0, 0, DateTimeKind.Utc);
        await service.RecordPlaySessionAsync(game.Id, TimeSpan.FromMinutes(30), when);
        var updated = await service.RecordPlaySessionAsync(game.Id, TimeSpan.FromMinutes(15), when);
        Assert.Equal(TimeSpan.FromMinutes(45), updated.TotalPlayTime);
        Assert.Equal(when, updated.LastPlayedAt);
    }

    [Fact]
    public async Task RecordPlaySessionAsync_NegativeDuration_ThrowsValidation()
    {
        var (service, game) = await SeedAsync();
        await Assert.ThrowsAsync<GameValidationException>(
            () => service.RecordPlaySessionAsync(game.Id, TimeSpan.FromMinutes(-1)));
    }

    [Fact]
    public async Task LaunchAsync_RecordsPlaytimeOnExit()
    {
        var (service, game) = await SeedAsync();
        var launcher = new FakeLauncher(TimeSpan.FromMinutes(12));
        var launchService = new GameLaunchService(service, launcher);

        var launched = await launchService.LaunchAsync(game.Id);
        Assert.Equal(4242, launched.ProcessId);

        // Session recording is fire-and-forget; poll briefly.
        Game? updated = null;
        for (var i = 0; i < 50; i++)
        {
            updated = await service.GetGameByIdAsync(game.Id);
            if (updated.TotalPlayTime == TimeSpan.FromMinutes(12)) break;
            await Task.Delay(20);
        }
        Assert.Equal(TimeSpan.FromMinutes(12), updated!.TotalPlayTime);
        Assert.NotNull(updated.LastPlayedAt);
    }

    [Fact]
    public async Task LaunchAsync_MissingGame_ThrowsNotFound()
    {
        var (service, _) = await SeedAsync();
        var launchService = new GameLaunchService(service, new FakeLauncher(TimeSpan.Zero));
        await Assert.ThrowsAsync<GameNotFoundException>(() => launchService.LaunchAsync(Guid.NewGuid()));
    }

    private sealed class InMemoryGameRepository : IGameRepository
    {
        private readonly List<Game> _games = [];
        public Task<Game> AddAsync(Game game, CancellationToken cancellationToken = default)
        { _games.Add(game); return Task.FromResult(game); }
        public Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.FirstOrDefault(g => g.Id == id));
        public Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Game>>(_games.OrderBy(g => g.Title).ToList());
        public Task<Game?> UpdateAsync(Game game, CancellationToken cancellationToken = default)
        {
            var i = _games.FindIndex(g => g.Id == game.Id);
            if (i < 0) return Task.FromResult<Game?>(null);
            _games[i] = game; return Task.FromResult<Game?>(game);
        }
        public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.RemoveAll(g => g.Id == id) > 0);
        public Task<bool> ExistsByExecutablePathAsync(string normalizedExecutablePath, Guid? excludeGameId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.Any(g => g.Id != excludeGameId &&
                string.Equals(g.ExecutablePath, normalizedExecutablePath, StringComparison.OrdinalIgnoreCase)));
    }

    private sealed class FakeLauncher : IGameLauncher
    {
        private readonly TimeSpan _duration;
        public FakeLauncher(TimeSpan duration) => _duration = duration;
        public ILaunchedGame Launch(Game game) => new FakeLaunchedGame(_duration);

        private sealed class FakeLaunchedGame : ILaunchedGame
        {
            private readonly TimeSpan _duration;
            public FakeLaunchedGame(TimeSpan duration) => _duration = duration;
            public int ProcessId => 4242;
            public DateTime StartedAtUtc { get; } = DateTime.UtcNow;
            public Task<TimeSpan> WaitForExitAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(_duration);
        }
    }
}

public sealed class CoverAndAddingTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "gameshelf-tests-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    private GameLibraryService ServiceWithCovers(out string coversDir)
    {
        coversDir = Path.Combine(_root, "Covers");
        var store = new GameShelf.Infrastructure.Covers.CoverStore(coversDir);
        return new GameLibraryService(new BackendV6TestsRepo(), store);
    }

    [Fact]
    public async Task AddGamesFromFolderAsync_AddsExesSkipsDuplicatesGeneratesCovers()
    {
        var gamesDir = Path.Combine(_root, "Games");
        Directory.CreateDirectory(Path.Combine(gamesDir, "Hades"));
        Directory.CreateDirectory(Path.Combine(gamesDir, "Celeste"));
        await File.WriteAllTextAsync(Path.Combine(gamesDir, "Hades", "Hades.exe"), "x");
        await File.WriteAllTextAsync(Path.Combine(gamesDir, "Celeste", "Celeste.exe"), "x");
        await File.WriteAllTextAsync(Path.Combine(gamesDir, "readme.txt"), "x");

        var service = ServiceWithCovers(out _);
        var first = await service.AddGamesFromFolderAsync(gamesDir);
        Assert.Equal(2, first.Added.Count);
        Assert.Equal(0, first.SkippedDuplicates);
        Assert.All(first.Added, g => Assert.True(File.Exists(g.CoverImagePath)));

        var second = await service.AddGamesFromFolderAsync(gamesDir);
        Assert.Empty(second.Added);
        Assert.Equal(2, second.SkippedDuplicates);
    }

    [Fact]
    public async Task SetCoverAsync_CopiesImageIntoCoversFolder()
    {
        var service = ServiceWithCovers(out var coversDir);
        var exe = Path.Combine(_root, "Hades.exe");
        Directory.CreateDirectory(_root);
        var game = await service.AddGameAsync("Hades", exe);
        var source = Path.Combine(_root, "art.png");
        await File.WriteAllBytesAsync(source, [137, 80, 78, 71]);

        var updated = await service.SetCoverAsync(game.Id, source);
        Assert.StartsWith(coversDir, updated.CoverImagePath);
        Assert.True(File.Exists(updated.CoverImagePath));
    }

    [Fact]
    public async Task SetCoverAsync_InvalidExtension_ThrowsValidation()
    {
        var service = ServiceWithCovers(out _);
        Directory.CreateDirectory(_root);
        var game = await service.AddGameAsync("Hades", Path.Combine(_root, "Hades.exe"));
        var source = Path.Combine(_root, "art.gif");
        await File.WriteAllBytesAsync(source, [1, 2, 3]);
        await Assert.ThrowsAsync<GameValidationException>(() => service.SetCoverAsync(game.Id, source));
    }

    [Fact]
    public async Task GeneratePlaceholderCoverAsync_WritesValidPng()
    {
        var service = ServiceWithCovers(out _);
        Directory.CreateDirectory(_root);
        var game = await service.AddGameAsync("Hades", Path.Combine(_root, "Hades.exe"));
        var updated = await service.GeneratePlaceholderCoverAsync(game.Id);
        var bytes = await File.ReadAllBytesAsync(updated.CoverImagePath!);
        Assert.Equal([137, 80, 78, 71, 13, 10, 26, 10], bytes[..8]);
        Assert.True(bytes.Length > 1000);
    }

    private sealed class BackendV6TestsRepo : IGameRepository
    {
        private readonly List<Game> _games = [];
        public Task<Game> AddAsync(Game game, CancellationToken cancellationToken = default)
        { _games.Add(game); return Task.FromResult(game); }
        public Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.FirstOrDefault(g => g.Id == id));
        public Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Game>>(_games.ToList());
        public Task<Game?> UpdateAsync(Game game, CancellationToken cancellationToken = default)
        {
            var i = _games.FindIndex(g => g.Id == game.Id);
            if (i < 0) return Task.FromResult<Game?>(null);
            _games[i] = game; return Task.FromResult<Game?>(game);
        }
        public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.RemoveAll(g => g.Id == id) > 0);
        public Task<bool> ExistsByExecutablePathAsync(string p, Guid? excludeGameId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(_games.Any(g => g.Id != excludeGameId &&
                string.Equals(g.ExecutablePath, p, StringComparison.OrdinalIgnoreCase)));
    }
}
