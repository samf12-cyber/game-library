using GameShelf.Core.Interfaces;

namespace GameShelf.Core.Services;

public sealed class LibraryStatsService(IGameRepository repository) : ILibraryStatsService
{
    public async Task<LibraryStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var games = await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        return new LibraryStats(
            games.Count,
            games.Count(g => g.IsFavorite),
            TimeSpan.FromTicks(games.Sum(g => g.TotalPlayTime.Ticks)),
            games.Where(g => g.TotalPlayTime > TimeSpan.Zero).OrderByDescending(g => g.TotalPlayTime).FirstOrDefault(),
            games.Where(g => g.LastPlayedAt is not null).OrderByDescending(g => g.LastPlayedAt).FirstOrDefault(),
            games.Count(g => g.LastPlayedAt >= weekAgo));
    }
}

public static class GameSorting
{
    public static IReadOnlyList<Models.Game> Sort(IEnumerable<Models.Game> games, GameSort sort) => sort switch
    {
        GameSort.RecentlyPlayed => games.OrderByDescending(g => g.LastPlayedAt ?? DateTime.MinValue).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList(),
        GameSort.MostPlayed => games.OrderByDescending(g => g.TotalPlayTime).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList(),
        GameSort.RecentlyAdded => games.OrderByDescending(g => g.AddedAt).ToList(),
        GameSort.FavoritesFirst => games.OrderByDescending(g => g.IsFavorite).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList(),
        _ => games.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ThenBy(g => g.AddedAt).ToList(),
    };
}
