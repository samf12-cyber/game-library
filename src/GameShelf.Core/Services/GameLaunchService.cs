using GameShelf.Core.Interfaces;

namespace GameShelf.Core.Services;

public sealed class GameLaunchService : IGameLaunchService
{
    private readonly IGameLibraryService _library;
    private readonly IGameLauncher _launcher;

    public GameLaunchService(IGameLibraryService library, IGameLauncher launcher)
    {
        _library = library ?? throw new ArgumentNullException(nameof(library));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
    }

    public async Task<ILaunchedGame> LaunchAsync(Guid gameId, CancellationToken cancellationToken = default)
    {
        var game = await _library.GetGameByIdAsync(gameId, cancellationToken).ConfigureAwait(false);
        var launched = _launcher.Launch(game);

        // Stamp LastPlayedAt immediately (zero-duration session), then record the
        // real duration when the process exits. Fire-and-forget with errors swallowed:
        // a failed playtime write must never crash the shell.
        _ = RecordSessionAsync(gameId, launched);
        return launched;
    }

    private async Task RecordSessionAsync(Guid gameId, ILaunchedGame launched)
    {
        try
        {
            await _library.RecordPlaySessionAsync(gameId, TimeSpan.Zero, launched.StartedAtUtc).ConfigureAwait(false);
            var duration = await launched.WaitForExitAsync().ConfigureAwait(false);
            await _library.RecordPlaySessionAsync(gameId, duration, launched.StartedAtUtc).ConfigureAwait(false);
        }
        catch
        {
            // Playtime tracking is best-effort.
        }
    }
}
