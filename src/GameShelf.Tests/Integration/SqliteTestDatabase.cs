using GameShelf.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameShelf.Tests.Integration;

internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<GameShelfDbContext> _options;

    private SqliteTestDatabase(SqliteConnection connection, DbContextOptions<GameShelfDbContext> options)
    {
        _connection = connection;
        _options = options;
    }

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<GameShelfDbContext>()
            .UseSqlite(connection)
            .Options;

        using (var context = new GameShelfDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();
        }

        return new SqliteTestDatabase(connection, options);
    }

    public GameShelfDbContext CreateContext() => new(_options);

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
