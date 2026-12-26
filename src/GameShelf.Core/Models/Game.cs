namespace GameShelf.Core.Models;

/// <summary>
/// Represents a game entry in the local library.
/// </summary>
public sealed class Game
{
    public Guid Id { get; set; }

    public required string Title { get; set; }

    public required string ExecutablePath { get; set; }

    public string? InstallDirectory { get; set; }

    public string? CoverImagePath { get; set; }

    public DateTime AddedAt { get; set; }

    public DateTime? LastPlayedAt { get; set; }

    public TimeSpan TotalPlayTime { get; set; }

    public bool IsFavorite { get; set; }

    /// <summary>Where the game came from: Manual, Folder, Steam, Epic, Gog.</summary>
    public string Source { get; set; } = "Manual";

    /// <summary>Store-specific id (e.g. Steam app id), when known.</summary>
    public string? ExternalId { get; set; }
}
