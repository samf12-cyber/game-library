using GameShelf.Core.Common;
using GameShelf.Core.Models;
using GameShelf.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GameShelf.Tests.Integration;

public sealed class SqliteGameRepositoryTests
{
    [Fact]
    public async Task AddAndGetById_PersistsGame()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var context = db.CreateContext();
        var repo = new SqliteGameRepository(context);

        var game = NewGame("Test Game", UniqueExe("persist"));

        var added = await repo.AddAsync(game);
        var loaded = await repo.GetByIdAsync(added.Id);

        Assert.NotNull(loaded);
        Assert.Equal(game.Id, loaded.Id);
        Assert.Equal("Test Game", loaded.Title);
        Assert.Equal(game.ExecutablePath, loaded.ExecutablePath);
        Assert.Equal(game.AddedAt, loaded.AddedAt);
        Assert.Equal(TimeSpan.Zero, loaded.TotalPlayTime);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsGamesOrderedByTitle()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await repo.AddAsync(NewGame("Zed", UniqueExe("z")));
            await repo.AddAsync(NewGame("Alpha", UniqueExe("a")));
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var games = await repo.GetAllAsync();

            Assert.Equal(2, games.Count);
            Assert.Equal("Alpha", games[0].Title);
            Assert.Equal("Zed", games[1].Title);
        }
    }

    [Fact]
    public async Task UpdateAsync_UpdatesPersistedFields()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        Guid id;
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var game = await repo.AddAsync(NewGame("Old", UniqueExe("old")));
            id = game.Id;
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var updated = await repo.UpdateAsync(new Game
            {
                Id = id,
                Title = "New",
                ExecutablePath = UniqueExe("new"),
                InstallDirectory = "/games/new",
                CoverImagePath = "/covers/new.png",
                AddedAt = DateTime.UtcNow.AddDays(-1),
                LastPlayedAt = DateTime.UtcNow,
                TotalPlayTime = TimeSpan.FromMinutes(90)
            });

            Assert.NotNull(updated);
            Assert.Equal("New", updated.Title);
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var loaded = await repo.GetByIdAsync(id);
            Assert.NotNull(loaded);
            Assert.Equal("New", loaded.Title);
            Assert.Equal(TimeSpan.FromMinutes(90), loaded.TotalPlayTime);
            Assert.NotNull(loaded.LastPlayedAt);
        }
    }

    [Fact]
    public async Task UpdateAsync_MissingGame_ReturnsNull()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var context = db.CreateContext();
        var repo = new SqliteGameRepository(context);

        var result = await repo.UpdateAsync(NewGame("Missing", UniqueExe("missing")));

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateExecutablePath_DoesNotPoisonContext()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var pathA = UniqueExe("a");
        var pathB = UniqueExe("b");
        Guid idB;
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await repo.AddAsync(NewGame("A", pathA));
            var b = await repo.AddAsync(NewGame("B", pathB));
            idB = b.Id;
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var b = await repo.GetByIdAsync(idB);
            Assert.NotNull(b);

            b.Title = "B-updated";
            b.ExecutablePath = pathA; // conflicts with A

            await Assert.ThrowsAsync<DuplicateGameException>(() => repo.UpdateAsync(b));

            // Context should still be usable and the stored entity unchanged.
            b.ExecutablePath = pathB;
            b.Title = "B-fixed";
            var updated = await repo.UpdateAsync(b);
            Assert.NotNull(updated);
            Assert.Equal("B-fixed", updated.Title);
        }
    }

    [Fact]
    public async Task RemoveAsync_Existing_RemovesGame()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        Guid id;
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var game = await repo.AddAsync(NewGame("Delete Me", UniqueExe("delete")));
            id = game.Id;
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var removed = await repo.RemoveAsync(id);
            Assert.True(removed);
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            Assert.Null(await repo.GetByIdAsync(id));
        }
    }

    [Fact]
    public async Task RemoveAsync_Missing_ReturnsFalse()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var context = db.CreateContext();
        var repo = new SqliteGameRepository(context);

        var removed = await repo.RemoveAsync(Guid.NewGuid());

        Assert.False(removed);
    }

    [Fact]
    public async Task AddAsync_DuplicateExecutablePath_ThrowsDuplicateGameException()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var path = UniqueExe("dup");
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await repo.AddAsync(NewGame("First", path));
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await Assert.ThrowsAsync<DuplicateGameException>(() => repo.AddAsync(NewGame("Second", path)));
        }
    }

    [Fact]
    public async Task AddAsync_DuplicateExecutablePath_DoesNotLeaveTrackedEntity()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var path = UniqueExe("dup-track");
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await repo.AddAsync(NewGame("First", path));
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await Assert.ThrowsAsync<DuplicateGameException>(() => repo.AddAsync(NewGame("Second", path)));

            // The failed insert must not poison the context; a valid insert should succeed.
            var added = await repo.AddAsync(NewGame("Second", UniqueExe("other")));
            Assert.NotEqual(Guid.Empty, added.Id);
        }
    }

    [Fact]
    public async Task AddAsync_DuplicateExecutablePathDifferentCase_ThrowsDuplicateGameException()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var path = UniqueExe("CaseTest");
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            await repo.AddAsync(NewGame("First", path));
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var differentCase = path.ToUpperInvariant();
            // If the path has no letters, make it meaningfully different case.
            if (string.Equals(differentCase, path, StringComparison.Ordinal))
            {
                differentCase = path.ToLowerInvariant();
            }

            await Assert.ThrowsAsync<DuplicateGameException>(() => repo.AddAsync(NewGame("Second", differentCase)));
        }
    }

    [Fact]
    public async Task ExistsByExecutablePathAsync_ExcludesSpecifiedGameId()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var path = UniqueExe("exists");
        Guid id;
        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var game = await repo.AddAsync(NewGame("Game", path));
            id = game.Id;
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            Assert.True(await repo.ExistsByExecutablePathAsync(path));
            Assert.False(await repo.ExistsByExecutablePathAsync(path, excludeGameId: id));
        }
    }

    [Fact]
    public async Task TotalPlayTime_RoundTripsAsTicks()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var id = Guid.NewGuid();
        await using (var context = db.CreateContext())
        {
            context.Games.Add(new Game
            {
                Id = id,
                Title = "Ticks",
                ExecutablePath = UniqueExe("ticks"),
                AddedAt = DateTime.UtcNow,
                TotalPlayTime = TimeSpan.FromHours(12) + TimeSpan.FromMinutes(34) + TimeSpan.FromSeconds(56)
            });
            await context.SaveChangesAsync();
        }

        await using (var context = db.CreateContext())
        {
            var repo = new SqliteGameRepository(context);
            var loaded = await repo.GetByIdAsync(id);
            Assert.NotNull(loaded);
            Assert.Equal(TimeSpan.FromHours(12) + TimeSpan.FromMinutes(34) + TimeSpan.FromSeconds(56), loaded.TotalPlayTime);
        }
    }

    [Fact]
    public async Task NullableFields_RoundTripAsNull()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var context = db.CreateContext();
        var repo = new SqliteGameRepository(context);

        var added = await repo.AddAsync(NewGame("Nullable", UniqueExe("nullable")));
        var loaded = await repo.GetByIdAsync(added.Id);

        Assert.NotNull(loaded);
        Assert.Null(loaded.InstallDirectory);
        Assert.Null(loaded.CoverImagePath);
        Assert.Null(loaded.LastPlayedAt);
    }

    private static Game NewGame(string title, string executablePath) => new()
    {
        Id = Guid.NewGuid(),
        Title = title,
        ExecutablePath = executablePath,
        AddedAt = DateTime.UtcNow,
        TotalPlayTime = TimeSpan.Zero
    };

    private static string UniqueExe(string name)
    {
        var root = Path.Combine(Path.GetTempPath(), "GameShelfTests", "repos", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return Path.Combine(root, name + ".exe");
    }
}
