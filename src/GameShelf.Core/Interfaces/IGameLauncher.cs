using GameShelf.Core.Models;

namespace GameShelf.Core.Interfaces;

/// <summary>A running game process started by <see cref="IGameLauncher"/>.</summary>
public interface ILaunchedGame
{
    int ProcessId { get; }
    DateTime StartedAtUtc { get; }
    /// <summary>Completes with the session duration when the process exits.</summary>
    Task<TimeSpan> WaitForExitAsync(CancellationToken cancellationToken = default);
}

/// <summary>Starts game executables. Abstracted so launch logic is testable without real processes.</summary>
public interface IGameLauncher
{
    ILaunchedGame Launch(Game game);
}

/// <summary>
/// Frontend-facing launch API: starts a game, stamps LastPlayedAt, and records
/// the session duration into TotalPlayTime when the process exits.
/// </summary>
public interface IGameLaunchService
{
    Task<ILaunchedGame> LaunchAsync(Guid gameId, CancellationToken cancellationToken = default);
}
