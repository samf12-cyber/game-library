using GameShelf.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GameShelf.Tests.Integration;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public async Task InitializeAsync_CreatesDatabaseWithoutDeletingExistingData()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), "GameShelfTests", "init", Guid.NewGuid().ToString("N"), "gameshelf.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        var connectionString = $"Data Source={dbPath}";

        var services = new ServiceCollection();
        services.AddDbContext<GameShelfDbContext>(options => options.UseSqlite(connectionString));
        await using var provider = services.BuildServiceProvider();

        await DatabaseInitializer.InitializeAsync(provider);

        var gameId = Guid.NewGuid();
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GameShelfDbContext>();
            context.Games.Add(new Core.Models.Game
            {
                Id = gameId,
                Title = "Persisted",
                ExecutablePath = dbPath + ".exe",
                AddedAt = DateTime.UtcNow,
                TotalPlayTime = TimeSpan.Zero
            });
            await context.SaveChangesAsync();
        }

        // Re-run initializer (simulates app restart). Must not delete existing data.
        await DatabaseInitializer.InitializeAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GameShelfDbContext>();
            var loaded = await context.Games.AsNoTracking().SingleOrDefaultAsync(g => g.Id == gameId);
            Assert.NotNull(loaded);
            Assert.Equal("Persisted", loaded.Title);
        }

        SqliteConnection.ClearAllPools();
        try { File.Delete(dbPath); } catch { /* best-effort cleanup */ }
    }

    [Fact]
    public void GetDefaultDatabasePath_UsesGameShelfFolderAndDbName()
    {
        var path = DatabaseOptions.GetDefaultDatabasePath();

        Assert.EndsWith(Path.Combine(DatabaseOptions.ApplicationFolderName, DatabaseOptions.DatabaseFileName), path);
        Assert.True(Path.IsPathFullyQualified(path));
    }
}
