using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameShelf.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Ensures the SQLite database exists without deleting or recreating existing data.
    /// EnsureCreated is suitable for this initial prototype, but schema migrations
    /// will be needed once the data model evolves.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<GameShelfDbContext>();
        await context.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        // Lightweight schema evolution for existing databases (pre-migrations):
        // add columns introduced after first release if they are missing.
        var columns = await context.Database
            .SqlQueryRaw<string>("SELECT name FROM pragma_table_info('Games')")
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        if (!columns.Contains("Source"))
            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Games ADD COLUMN Source TEXT NOT NULL DEFAULT 'Manual'", cancellationToken).ConfigureAwait(false);
        if (!columns.Contains("ExternalId"))
            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Games ADD COLUMN ExternalId TEXT NULL", cancellationToken).ConfigureAwait(false);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS Settings (Key TEXT NOT NULL PRIMARY KEY, Value TEXT NOT NULL)", cancellationToken).ConfigureAwait(false);
        if (!columns.Contains("IsFavorite"))
        {
            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Games ADD COLUMN IsFavorite INTEGER NOT NULL DEFAULT 0",
                cancellationToken).ConfigureAwait(false);
        }
    }
}
