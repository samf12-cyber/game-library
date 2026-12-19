using GameShelf.Core.Interfaces;
using GameShelf.Infrastructure.Persistence;
using GameShelf.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameShelf.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? databasePath = null)
    {
        var connectionString = DatabaseOptions.BuildConnectionString(databasePath);

        services.AddDbContext<GameShelfDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IGameRepository, SqliteGameRepository>();

        return services;
    }
}
