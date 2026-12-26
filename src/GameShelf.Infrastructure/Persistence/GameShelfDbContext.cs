using GameShelf.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace GameShelf.Infrastructure.Persistence;

public sealed class GameShelfDbContext : DbContext
{
    public GameShelfDbContext(DbContextOptions<GameShelfDbContext> options)
        : base(options)
    {
    }

    public DbSet<Game> Games => Set<Game>();

    public DbSet<AppSetting> Settings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GameShelfDbContext).Assembly);
        modelBuilder.Entity<AppSetting>().HasKey(s => s.Key);
        modelBuilder.Entity<AppSetting>().Property(s => s.Key).HasMaxLength(128);
    }
}
