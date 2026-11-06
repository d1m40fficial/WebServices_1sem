using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data;

/// <summary>
/// Контекст EF Core для базы данных SQLite: партии, ходы и сообщения чата.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Game> Games => Set<Game>();

    public DbSet<GameMove> Moves => Set<GameMove>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Game>(entity =>
        {
            entity.Property(g => g.Board)
                  .IsRequired()
                  .HasMaxLength(Game.MaxBoardSize * Game.MaxBoardSize);

            entity.Property(g => g.CurrentTurn).HasMaxLength(1);
            entity.Property(g => g.Winner).HasMaxLength(16);
            entity.Property(g => g.PlayerXName).HasMaxLength(50);
            entity.Property(g => g.PlayerOName).HasMaxLength(50);

            entity.HasIndex(g => g.Status);
            entity.HasIndex(g => g.CreatedAt);
        });

        modelBuilder.Entity<GameMove>(entity =>
        {
            entity.Property(m => m.Symbol).HasMaxLength(1).IsRequired();
            entity.Property(m => m.PlayerName).HasMaxLength(50).IsRequired();

            entity.HasOne(m => m.Game)
                  .WithMany(g => g.Moves)
                  .HasForeignKey(m => m.GameId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(m => m.GameId);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.Property(m => m.PlayerName).HasMaxLength(50).IsRequired();
            entity.Property(m => m.Text).HasMaxLength(500).IsRequired();

            entity.HasOne(m => m.Game)
                  .WithMany()
                  .HasForeignKey(m => m.GameId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(m => m.GameId);
        });
    }
}
