using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using GameShelf.Core.Services;
using Xunit;

namespace GameShelf.Tests.Unit;

public sealed class GameLibraryServiceTests
{
    [Fact]
    public async Task AddGameAsync_ValidInput_NormalizesAndPersistsGame()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var exePath = TestPaths.Exe("Hades");
        var installDir = TestPaths.Dir("Hades");

        var game = await service.AddGameAsync("  Hades  ", $"  {exePath}  ", $" {installDir} ", "  ");

        Assert.NotEqual(Guid.Empty, game.Id);
        Assert.Equal("Hades", game.Title);
        Assert.Equal(Path.GetFullPath(exePath), game.ExecutablePath);
        Assert.Equal(Path.GetFullPath(installDir), game.InstallDirectory);
        Assert.Null(game.CoverImagePath);
        Assert.Equal(TimeSpan.Zero, game.TotalPlayTime);
        Assert.Null(game.LastPlayedAt);
        Assert.NotEqual(default, game.AddedAt);
        Assert.Single(repo.Games);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddGameAsync_EmptyTitle_ThrowsValidation(string? title)
    {
        var service = new GameLibraryService(new FakeGameRepository());

        var ex = await Assert.ThrowsAsync<GameValidationException>(() => service.AddGameAsync(title!, TestPaths.Exe("game")));
        Assert.Contains("title", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-rooted-path.exe")]
    public async Task AddGameAsync_InvalidExecutablePath_ThrowsValidation(string? path)
    {
        var service = new GameLibraryService(new FakeGameRepository());

        await Assert.ThrowsAsync<GameValidationException>(() => service.AddGameAsync("Game", path!));
    }

    [Fact]
    public async Task AddGameAsync_RelativeExecutablePath_ThrowsValidation()
    {
        var service = new GameLibraryService(new FakeGameRepository());

        await Assert.ThrowsAsync<GameValidationException>(() => service.AddGameAsync("Game", "Games/game.exe"));
    }

    [Fact]
    public async Task AddGameAsync_RootedDirectoryPath_ThrowsValidation()
    {
        var service = new GameLibraryService(new FakeGameRepository());
        var dir = TestPaths.Dir("folderonly");

        await Assert.ThrowsAsync<GameValidationException>(() => service.AddGameAsync("Game", dir));
    }

    [Fact]
    public async Task AddGameAsync_RelativeInstallDirectory_ThrowsValidation()
    {
        var service = new GameLibraryService(new FakeGameRepository());

        await Assert.ThrowsAsync<GameValidationException>(() =>
            service.AddGameAsync("Game", TestPaths.Exe("game"), installDirectory: "relative/path"));
    }

    [Fact]
    public async Task AddGameAsync_WindowsStylePath_IsRejectedOnLinuxHostButNotBrittle()
    {
        // On Linux, "C:\Games\game.exe" is not fully qualified; on Windows it is.
        // This asserts the current host's Path semantics without hardcoding Windows-only behavior.
        var service = new GameLibraryService(new FakeGameRepository());
        var windowsStyle = "C:\\Games\\game.exe";
        if (Path.IsPathFullyQualified(windowsStyle))
        {
            var game = await service.AddGameAsync("Game", windowsStyle);
            Assert.Equal(Path.GetFullPath(windowsStyle), game.ExecutablePath);
        }
        else
        {
            await Assert.ThrowsAsync<GameValidationException>(() => service.AddGameAsync("Game", windowsStyle));
        }
    }

    [Fact]
    public async Task AddGameAsync_DuplicateExecutable_ThrowsDuplicateGameException()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        await service.AddGameAsync("Game 1", TestPaths.Exe("game"));

        await Assert.ThrowsAsync<DuplicateGameException>(() => service.AddGameAsync("Game 2", TestPaths.Exe("game")));
    }

    [Fact]
    public async Task AddGameAsync_DuplicateExecutableDifferentCase_ThrowsDuplicateGameException()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var exe = TestPaths.Exe("game");
        await service.AddGameAsync("Game 1", exe);

        await Assert.ThrowsAsync<DuplicateGameException>(() => service.AddGameAsync("Game 2", TestPaths.FlipCase(exe)));
    }

    [Fact]
    public async Task GetGameByIdAsync_Missing_ThrowsNotFound()
    {
        var service = new GameLibraryService(new FakeGameRepository());

        var ex = await Assert.ThrowsAsync<GameNotFoundException>(() => service.GetGameByIdAsync(Guid.NewGuid()));
        Assert.NotEqual(Guid.Empty, ex.GameId);
    }

    [Fact]
    public async Task GetAllGamesAsync_ReturnsRepositoryItems()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        await service.AddGameAsync("B", TestPaths.Exe("b"));
        await service.AddGameAsync("A", TestPaths.Exe("a"));

        var games = await service.GetAllGamesAsync();

        Assert.Equal(2, games.Count);
    }

    [Fact]
    public async Task UpdateGameAsync_Existing_UpdatesFieldsAndPreservesRuntimeState()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var existing = await service.AddGameAsync("Old", TestPaths.Exe("old"));
        var stored = repo.Games.Single(g => g.Id == existing.Id);
        stored.LastPlayedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        stored.TotalPlayTime = TimeSpan.FromHours(5);
        stored.IsFavorite = true;
        stored.Source = "Steam";
        stored.ExternalId = "1145360";

        var newExe = TestPaths.Exe("new");
        var newDir = TestPaths.Dir("new");

        var updated = await service.UpdateGameAsync(existing.Id, "New", newExe, newDir, null);

        Assert.Equal("New", updated.Title);
        Assert.Equal(Path.GetFullPath(newExe), updated.ExecutablePath);
        Assert.Equal(Path.GetFullPath(newDir), updated.InstallDirectory);
        Assert.Equal(existing.AddedAt, updated.AddedAt);
        Assert.Equal(stored.LastPlayedAt, updated.LastPlayedAt);
        Assert.Equal(stored.TotalPlayTime, updated.TotalPlayTime);
        Assert.True(updated.IsFavorite);
        Assert.Equal("Steam", updated.Source);
        Assert.Equal("1145360", updated.ExternalId);
    }

    [Fact]
    public async Task UpdateGameAsync_Missing_ThrowsNotFound()
    {
        var service = new GameLibraryService(new FakeGameRepository());

        await Assert.ThrowsAsync<GameNotFoundException>(() => service.UpdateGameAsync(Guid.NewGuid(), "Game", TestPaths.Exe("game")));
    }

    [Fact]
    public async Task UpdateGameAsync_DuplicateOtherGameExecutable_ThrowsDuplicate()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var first = await service.AddGameAsync("First", TestPaths.Exe("first"));
        var second = await service.AddGameAsync("Second", TestPaths.Exe("second"));

        await Assert.ThrowsAsync<DuplicateGameException>(() => service.UpdateGameAsync(second.Id, "Second", first.ExecutablePath));
    }

    [Fact]
    public async Task UpdateGameAsync_SameGameSameExecutable_Allows()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var exe = TestPaths.Exe("game");
        var existing = await service.AddGameAsync("Game", exe);

        var updated = await service.UpdateGameAsync(existing.Id, "Game Updated", exe);

        Assert.Equal("Game Updated", updated.Title);
    }

    [Fact]
    public async Task RemoveGameAsync_Existing_RemovesGame()
    {
        var repo = new FakeGameRepository();
        var service = new GameLibraryService(repo);
        var existing = await service.AddGameAsync("Game", TestPaths.Exe("game"));

        await service.RemoveGameAsync(existing.Id);

        Assert.Empty(repo.Games);
    }

    [Fact]
    public async Task RemoveGameAsync_Missing_ThrowsNotFound()
    {
        var service = new GameLibraryService(new FakeGameRepository());

        await Assert.ThrowsAsync<GameNotFoundException>(() => service.RemoveGameAsync(Guid.NewGuid()));
    }

    private static class TestPaths
    {
        public static string Root { get; } = Path.Combine(Path.GetTempPath(), "GameShelfTests", "unit");

        public static string Exe(string name)
        {
            Directory.CreateDirectory(Root);
            return Path.Combine(Root, name + ".exe");
        }

        public static string Dir(string name)
        {
            var path = Path.Combine(Root, name);
            Directory.CreateDirectory(path);
            return path;
        }

        public static string FlipCase(string path)
        {
            var chars = path.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = char.IsLetter(chars[i])
                    ? (char.IsUpper(chars[i]) ? char.ToLowerInvariant(chars[i]) : char.ToUpperInvariant(chars[i]))
                    : chars[i];
            }

            var flipped = new string(chars);
            return string.Equals(flipped, path, StringComparison.Ordinal) ? path + "_ALT.EXE" : flipped;
        }
    }

    private sealed class FakeGameRepository : IGameRepository
    {
        public List<Game> Games { get; } = [];

        public Task<Game> AddAsync(Game game, CancellationToken cancellationToken = default)
        {
            Games.Add(Clone(game));
            return Task.FromResult(Clone(game));
        }

        public Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var game = Games.FirstOrDefault(g => g.Id == id);
            return Task.FromResult(game is null ? null : Clone(game));
        }

        public Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Game> result = Games.Select(Clone).ToList();
            return Task.FromResult(result);
        }

        public Task<Game?> UpdateAsync(Game game, CancellationToken cancellationToken = default)
        {
            var index = Games.FindIndex(g => g.Id == game.Id);
            if (index < 0)
            {
                return Task.FromResult<Game?>(null);
            }

            Games[index] = Clone(game);
            return Task.FromResult<Game?>(Clone(game));
        }

        public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var removed = Games.RemoveAll(g => g.Id == id) > 0;
            return Task.FromResult(removed);
        }

        public Task<bool> ExistsByExecutablePathAsync(string normalizedExecutablePath, Guid? excludeGameId = null, CancellationToken cancellationToken = default)
        {
            var exists = Games.Any(g =>
                string.Equals(g.ExecutablePath, normalizedExecutablePath, StringComparison.OrdinalIgnoreCase) &&
                (!excludeGameId.HasValue || g.Id != excludeGameId.Value));
            return Task.FromResult(exists);
        }

        private static Game Clone(Game game) => new()
        {
            Id = game.Id,
            Title = game.Title,
            ExecutablePath = game.ExecutablePath,
            InstallDirectory = game.InstallDirectory,
            CoverImagePath = game.CoverImagePath,
            AddedAt = game.AddedAt,
            LastPlayedAt = game.LastPlayedAt,
            TotalPlayTime = game.TotalPlayTime,
            IsFavorite = game.IsFavorite,
            Source = game.Source,
            ExternalId = game.ExternalId
        };
    }
}
