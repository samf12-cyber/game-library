using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;

namespace GameShelf.Core.Services;

public sealed class GameLibraryService : IGameLibraryService
{
    private readonly IGameRepository _repository;
    private readonly ICoverStore? _coverStore;

    public GameLibraryService(IGameRepository repository) : this(repository, null) { }

    public GameLibraryService(IGameRepository repository, ICoverStore? coverStore)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _coverStore = coverStore;
    }

    public async Task<Game> AddGameAsync(
        string title,
        string executablePath,
        string? installDirectory = null,
        string? coverImagePath = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedTitle = ValidateTitle(title);
        var normalizedExecutablePath = ValidateExecutablePath(executablePath);
        var normalizedInstallDirectory = NormalizeOptionalPath(installDirectory);
        var normalizedCoverImagePath = NormalizeOptionalPath(coverImagePath);

        if (await _repository.ExistsByExecutablePathAsync(normalizedExecutablePath, cancellationToken: cancellationToken).ConfigureAwait(false))
        {
            throw new DuplicateGameException(normalizedExecutablePath);
        }

        var game = new Game
        {
            Id = Guid.NewGuid(),
            Title = normalizedTitle,
            ExecutablePath = normalizedExecutablePath,
            InstallDirectory = normalizedInstallDirectory,
            CoverImagePath = normalizedCoverImagePath,
            AddedAt = DateTime.UtcNow,
            LastPlayedAt = null,
            TotalPlayTime = TimeSpan.Zero
        };

        return await _repository.AddAsync(game, cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<Game>> GetAllGamesAsync(CancellationToken cancellationToken = default)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public async Task<Game> GetGameByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var game = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return game ?? throw new GameNotFoundException(id);
    }

    public async Task<Game> UpdateGameAsync(
        Guid id,
        string title,
        string executablePath,
        string? installDirectory = null,
        string? coverImagePath = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);

        var normalizedTitle = ValidateTitle(title);
        var normalizedExecutablePath = ValidateExecutablePath(executablePath);
        var normalizedInstallDirectory = NormalizeOptionalPath(installDirectory);
        var normalizedCoverImagePath = NormalizeOptionalPath(coverImagePath);

        if (await _repository.ExistsByExecutablePathAsync(normalizedExecutablePath, excludeGameId: id, cancellationToken: cancellationToken).ConfigureAwait(false))
        {
            throw new DuplicateGameException(normalizedExecutablePath);
        }

        var updatedGame = new Game
        {
            Id = existing.Id,
            Title = normalizedTitle,
            ExecutablePath = normalizedExecutablePath,
            InstallDirectory = normalizedInstallDirectory,
            CoverImagePath = normalizedCoverImagePath,
            AddedAt = existing.AddedAt,
            LastPlayedAt = existing.LastPlayedAt,
            TotalPlayTime = existing.TotalPlayTime,
            IsFavorite = existing.IsFavorite,
            Source = existing.Source,
            ExternalId = existing.ExternalId
        };

        var updated = await _repository.UpdateAsync(updatedGame, cancellationToken).ConfigureAwait(false);
        return updated ?? throw new GameNotFoundException(id);
    }

    public async Task RemoveGameAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var removed = await _repository.RemoveAsync(id, cancellationToken).ConfigureAwait(false);
        if (!removed)
        {
            throw new GameNotFoundException(id);
        }
    }

    public async Task<AddGamesResult> AddGamesFromFolderAsync(string folderPath, bool recursive = true, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            throw new GameValidationException("Folder does not exist.");

        var added = new List<Game>();
        var errors = new List<string>();
        var skipped = 0;
        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var exe in Directory.EnumerateFiles(folderPath, "*.exe", option).OrderBy(p => p))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var title = Path.GetFileNameWithoutExtension(exe);
                var game = await AddGameAsync(title, exe, Path.GetDirectoryName(exe), null, cancellationToken).ConfigureAwait(false);
                if (_coverStore is not null)
                {
                    try { game = await GeneratePlaceholderCoverAsync(game.Id, cancellationToken).ConfigureAwait(false); }
                    catch { /* cover is cosmetic; game stays added */ }
                }
                added.Add(game);
            }
            catch (DuplicateGameException) { skipped++; }
            catch (Exception ex) when (ex is GameShelfException or IOException or UnauthorizedAccessException)
            {
                errors.Add($"{exe}: {ex.Message}");
            }
        }
        return new AddGamesResult(added, skipped, errors);
    }

    public async Task<Game> SetCoverAsync(Guid id, string sourceImagePath, CancellationToken cancellationToken = default)
    {
        var store = _coverStore ?? throw new GameValidationException("Cover store is not configured.");
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
        var stored = await store.ImportCoverAsync(id, sourceImagePath, cancellationToken).ConfigureAwait(false);
        var old = existing.CoverImagePath;
        existing.CoverImagePath = stored;
        var updated = await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
        if (!string.Equals(old, stored, StringComparison.OrdinalIgnoreCase)) store.DeleteCover(old);
        return updated;
    }

    public async Task<Game> GeneratePlaceholderCoverAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var store = _coverStore ?? throw new GameValidationException("Cover store is not configured.");
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
        existing.CoverImagePath = await store.GeneratePlaceholderCoverAsync(id, existing.Title, cancellationToken).ConfigureAwait(false);
        return await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
    }

    public async Task<Game> SetFavoriteAsync(Guid id, bool isFavorite, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
        existing.IsFavorite = isFavorite;
        return await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
    }

    public async Task<Game> RecordPlaySessionAsync(Guid id, TimeSpan duration, DateTime? playedAtUtc = null, CancellationToken cancellationToken = default)
    {
        if (duration < TimeSpan.Zero)
            throw new GameValidationException("Play session duration cannot be negative.");
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
        existing.TotalPlayTime += duration;
        existing.LastPlayedAt = playedAtUtc ?? DateTime.UtcNow;
        return await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false)
            ?? throw new GameNotFoundException(id);
    }

    private static string ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new GameValidationException("Game title is required.");
        }

        var normalized = title.Trim();
        if (normalized.Length > 200)
        {
            throw new GameValidationException("Game title must be 200 characters or fewer.");
        }

        return normalized;
    }

    private static string ValidateExecutablePath(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new GameValidationException("Executable path is required.");
        }

        var normalized = executablePath.Trim();
        if (normalized.Length > 1024)
        {
            throw new GameValidationException("Executable path must be 1024 characters or fewer.");
        }

        if (normalized.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new GameValidationException("Executable path contains invalid characters.");
        }

        if (!Path.IsPathFullyQualified(normalized))
        {
            throw new GameValidationException("Executable path must be an absolute path.");
        }

        try
        {
            normalized = Path.GetFullPath(normalized);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new GameValidationException("Executable path is not valid.");
        }

        // Reject directory/root paths; the library stores executable file paths.
        var fileName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(fileName) || !Path.HasExtension(normalized))
        {
            throw new GameValidationException("Executable path must point to a file.");
        }

        return normalized;
    }

    private static string? NormalizeOptionalPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var normalized = path.Trim();
        if (normalized.Length > 1024)
        {
            throw new GameValidationException("Path must be 1024 characters or fewer.");
        }

        if (normalized.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new GameValidationException("Path contains invalid characters.");
        }

        if (!Path.IsPathFullyQualified(normalized))
        {
            throw new GameValidationException("Path must be an absolute path.");
        }

        try
        {
            return Path.GetFullPath(normalized);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new GameValidationException("Path is not valid.");
        }
    }
}
