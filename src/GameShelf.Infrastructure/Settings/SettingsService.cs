using GameShelf.Core.Interfaces;
using GameShelf.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameShelf.Infrastructure.Settings;

public sealed class SettingsService(GameShelfDbContext db) : ISettingsService
{
    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, cancellationToken).ConfigureAwait(false);
        return setting?.Value;
    }

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken).ConfigureAwait(false);
        if (setting is null) db.Settings.Add(new AppSetting { Key = key, Value = value });
        else setting.Value = value;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
