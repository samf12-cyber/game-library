using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;

namespace GameShelf.Infrastructure.Covers;

/// <summary>Downloads real cover art from Steam CDN for Steam-sourced games.</summary>
public sealed class CoverArtService(IGameLibraryService library, HttpClient http) : ICoverArtService
{
    public async Task<Game?> TryFetchCoverAsync(Guid gameId, CancellationToken cancellationToken = default)
    {
        var game = await library.GetGameByIdAsync(gameId, cancellationToken).ConfigureAwait(false);
        if (game.Source != "Steam" || string.IsNullOrWhiteSpace(game.ExternalId)) return null;
        foreach (var url in new[]
        {
            $"https://cdn.steamstatic.com/steam/apps/{game.ExternalId}/library_600x900.jpg",
            $"https://cdn.steamstatic.com/steam/apps/{game.ExternalId}/header.jpg",
        })
        {
            try
            {
                var bytes = await http.GetByteArrayAsync(url, cancellationToken).ConfigureAwait(false);
                if (bytes.Length < 1024) continue;
                var temp = Path.Combine(Path.GetTempPath(), $"gameshelf-cover-{gameId:N}.jpg");
                await File.WriteAllBytesAsync(temp, bytes, cancellationToken).ConfigureAwait(false);
                try { return await library.SetCoverAsync(gameId, temp, cancellationToken).ConfigureAwait(false); }
                finally { File.Delete(temp); }
            }
            catch (HttpRequestException) { /* try next size */ }
        }
        return null;
    }
}
