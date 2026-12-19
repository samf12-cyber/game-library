using GameShelf.Core.Models;

namespace GameShelf.Core.Interfaces;

public interface IGameLibraryService
{
    Task<Game> AddGameAsync(
        string title,
        string executablePath,
        string? installDirectory = null,
        string? coverImagePath = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Game>> GetAllGamesAsync(CancellationToken cancellationToken = default);

    Task<Game> GetGameByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Game> UpdateGameAsync(
        Guid id,
        string title,
        string executablePath,
        string? installDirectory = null,
        string? coverImagePath = null,
        CancellationToken cancellationToken = default);

    Task RemoveGameAsync(Guid id, CancellationToken cancellationToken = default);
}
