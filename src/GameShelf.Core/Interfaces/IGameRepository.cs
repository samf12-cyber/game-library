using GameShelf.Core.Models;

namespace GameShelf.Core.Interfaces;

public interface IGameRepository
{
    Task<Game> AddAsync(Game game, CancellationToken cancellationToken = default);

    Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Game?> UpdateAsync(Game game, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByExecutablePathAsync(string normalizedExecutablePath, Guid? excludeGameId = null, CancellationToken cancellationToken = default);
}
