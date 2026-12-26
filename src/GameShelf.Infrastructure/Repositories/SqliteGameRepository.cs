using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using GameShelf.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameShelf.Infrastructure.Repositories;

public sealed class SqliteGameRepository : IGameRepository
{
    private readonly GameShelfDbContext _dbContext;

    public SqliteGameRepository(GameShelfDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Game> AddAsync(Game game, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(game);

        _dbContext.Games.Add(game);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return game;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(game).State = EntityState.Detached;
            throw new DuplicateGameException(game.ExecutablePath);
        }
        catch (DbUpdateException ex)
        {
            _dbContext.Entry(game).State = EntityState.Detached;
            throw new GameStorageException("Failed to add the game to the database.", ex);
        }
    }

    public async Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Games
            .AsNoTracking()
            .FirstOrDefaultAsync(game => game.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Games
            .AsNoTracking()
            .OrderBy(game => game.Title)
            .ThenBy(game => game.AddedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Game?> UpdateAsync(Game game, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(game);

        var existing = await _dbContext.Games.FirstOrDefaultAsync(g => g.Id == game.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            return null;
        }

        existing.Title = game.Title;
        existing.ExecutablePath = game.ExecutablePath;
        existing.InstallDirectory = game.InstallDirectory;
        existing.CoverImagePath = game.CoverImagePath;
        existing.AddedAt = game.AddedAt;
        existing.LastPlayedAt = game.LastPlayedAt;
        existing.TotalPlayTime = game.TotalPlayTime;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return existing;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            // Prevent a poisoned tracked entity from breaking later operations in this scope.
            await TryReloadAsync(existing, cancellationToken).ConfigureAwait(false);
            throw new DuplicateGameException(game.ExecutablePath);
        }
        catch (DbUpdateException ex)
        {
            await TryReloadAsync(existing, cancellationToken).ConfigureAwait(false);
            throw new GameStorageException("Failed to update the game in the database.", ex);
        }
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Games.FirstOrDefaultAsync(game => game.Id == id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            return false;
        }

        _dbContext.Games.Remove(existing);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException ex)
        {
            await TryReloadAsync(existing, cancellationToken).ConfigureAwait(false);
            throw new GameStorageException("Failed to remove the game from the database.", ex);
        }
    }

    public async Task<bool> ExistsByExecutablePathAsync(string normalizedExecutablePath, Guid? excludeGameId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Games.AsNoTracking()
            .Where(game => EF.Functions.Collate(game.ExecutablePath, "NOCASE") == normalizedExecutablePath);
        if (excludeGameId.HasValue)
        {
            query = query.Where(game => game.Id != excludeGameId.Value);
        }

        return await query.AnyAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task TryReloadAsync(Game entity, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.Entry(entity).ReloadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Best-effort recovery: preserve the original domain/storage exception.
            _dbContext.Entry(entity).State = EntityState.Detached;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        if (exception.InnerException is SqliteException sqliteException)
        {
            // 19 = SQLITE_CONSTRAINT; 2067 = SQLITE_CONSTRAINT_UNIQUE.
            return sqliteException.SqliteErrorCode == 19 &&
                   sqliteException.SqliteExtendedErrorCode is 19 or 2067;
        }

        return exception.InnerException?.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) == true;
    }
}
