namespace GameShelf.Core.Interfaces;

/// <summary>Stores cover images in the app data Covers folder.</summary>
public interface ICoverStore
{
    /// <summary>Copies a user-picked image into the covers folder; returns stored path.</summary>
    Task<string> ImportCoverAsync(Guid gameId, string sourceImagePath, CancellationToken cancellationToken = default);
    /// <summary>Generates a deterministic gradient placeholder cover from the title; returns stored path.</summary>
    Task<string> GeneratePlaceholderCoverAsync(Guid gameId, string title, CancellationToken cancellationToken = default);
    void DeleteCover(string? coverImagePath);
}

public sealed record AddGamesResult(
    IReadOnlyList<Models.Game> Added,
    int SkippedDuplicates,
    IReadOnlyList<string> Errors);
