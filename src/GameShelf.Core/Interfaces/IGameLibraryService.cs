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

    Task<Game> SetFavoriteAsync(Guid id, bool isFavorite, CancellationToken cancellationToken = default);

    /// <summary>Records a finished play session: adds duration to TotalPlayTime and stamps LastPlayedAt.</summary>
    /// <summary>Bulk-add: scans a folder for .exe files and adds each as a game (title = file name,
    /// install directory = containing folder, placeholder cover generated). Duplicates are skipped.</summary>
    Task<AddGamesResult> AddGamesFromFolderAsync(string folderPath, bool recursive = true, CancellationToken cancellationToken = default);

    /// <summary>Sets cover from a user-picked image file (copied into app data).</summary>
    Task<Game> SetCoverAsync(Guid id, string sourceImagePath, CancellationToken cancellationToken = default);

    /// <summary>Generates a placeholder gradient cover from the title.</summary>
    Task<Game> GeneratePlaceholderCoverAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Game> RecordPlaySessionAsync(Guid id, TimeSpan duration, DateTime? playedAtUtc = null, CancellationToken cancellationToken = default);
}
