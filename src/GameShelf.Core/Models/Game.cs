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
}
