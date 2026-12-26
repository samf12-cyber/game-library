using GameShelf.Core.Models;

namespace GameShelf.Core.Interfaces;

public enum GameSort { Title, RecentlyPlayed, MostPlayed, RecentlyAdded, FavoritesFirst }

public sealed record LibraryStats(
    int TotalGames, int Favorites, TimeSpan TotalPlayTime,
    Game? MostPlayed, Game? RecentlyPlayed, int PlayedThisWeek);

public interface ILibraryStatsService
{
    Task<LibraryStats> GetStatsAsync(CancellationToken cancellationToken = default);
}

public interface ISettingsService
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);
}

public sealed record DiscoveredGame(string Title, string ExecutablePath, string? InstallDirectory, string Source, string? ExternalId);

public interface IGameDiscoveryService
{
    /// <summary>Scans Steam/Epic/GOG install locations; returns games not yet in the library.</summary>
    Task<IReadOnlyList<DiscoveredGame>> DiscoverAsync(CancellationToken cancellationToken = default);
    Task<AddGamesResult> ImportDiscoveredAsync(IEnumerable<DiscoveredGame> games, CancellationToken cancellationToken = default);
}

public interface ICoverArtService
{
    /// <summary>Downloads real cover art (Steam CDN for Steam games); null when unavailable.</summary>
    Task<Game?> TryFetchCoverAsync(Guid gameId, CancellationToken cancellationToken = default);
}
