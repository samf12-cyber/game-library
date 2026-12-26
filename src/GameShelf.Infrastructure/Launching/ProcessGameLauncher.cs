using System.Diagnostics;
using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;

namespace GameShelf.Infrastructure.Launching;

/// <summary>Starts games as real OS processes (Windows shell execute).</summary>
public sealed class ProcessGameLauncher : IGameLauncher
{
    public ILaunchedGame Launch(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!File.Exists(game.ExecutablePath))
            throw new GameValidationException($"Executable not found: {game.ExecutablePath}");

        var workingDirectory = !string.IsNullOrWhiteSpace(game.InstallDirectory) && Directory.Exists(game.InstallDirectory)
            ? game.InstallDirectory
            : Path.GetDirectoryName(game.ExecutablePath);

        var startInfo = new ProcessStartInfo
        {
            FileName = game.ExecutablePath,
            WorkingDirectory = workingDirectory ?? string.Empty,
            UseShellExecute = true
        };

        var process = Process.Start(startInfo)
            ?? throw new GameValidationException("Failed to start the game process.");
        return new LaunchedGame(process);
    }

    private sealed class LaunchedGame : ILaunchedGame
    {
        private readonly Process _process;
        public LaunchedGame(Process process)
        {
            _process = process;
            StartedAtUtc = DateTime.UtcNow;
        }
        public int ProcessId => _process.Id;
        public DateTime StartedAtUtc { get; }
        public async Task<TimeSpan> WaitForExitAsync(CancellationToken cancellationToken = default)
        {
            await _process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return DateTime.UtcNow - StartedAtUtc;
        }
    }
}
