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
    }
}
