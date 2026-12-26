using GameShelf.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameShelf.Infrastructure.Persistence;

internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games");
        builder.HasKey(game => game.Id);

        builder.Property(game => game.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(game => game.ExecutablePath)
            .IsRequired()
            .HasMaxLength(1024)
            .UseCollation("NOCASE");

        // A unique index enforces duplicate prevention at the database level.
        // The executable path is stored normalized by the service; NOCASE handles
        // Windows path case-insensitivity.
        builder.HasIndex(game => game.ExecutablePath)
            .IsUnique();

        builder.Property(game => game.InstallDirectory)
            .HasMaxLength(1024);

        builder.Property(game => game.CoverImagePath)
            .HasMaxLength(1024);

        builder.Property(game => game.AddedAt)
            .IsRequired();

        builder.Property(game => game.LastPlayedAt);

        builder.Property(game => game.IsFavorite)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(game => game.TotalPlayTime)
            .IsRequired()
            .HasConversion(
                value => value.Ticks,
                value => TimeSpan.FromTicks(value));
    }
}
