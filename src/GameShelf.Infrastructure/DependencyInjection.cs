using GameShelf.Core.Interfaces;
using GameShelf.Infrastructure.Covers;
using GameShelf.Infrastructure.Launching;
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
        services.AddSingleton<IGameLauncher, ProcessGameLauncher>();
        services.AddSingleton<ICoverStore, CoverStore>();
        services.AddScoped<ISettingsService, Settings.SettingsService>();
        services.AddScoped<ILibraryStatsService, Core.Services.LibraryStatsService>();
        services.AddScoped<IGameDiscoveryService, Discovery.GameDiscoveryService>();
        services.AddSingleton(new HttpClient());
        services.AddScoped<ICoverArtService, Covers.CoverArtService>();
        services.AddScoped<IUpdateService, Updates.GitHubUpdateService>();

        return services;
    }
}
