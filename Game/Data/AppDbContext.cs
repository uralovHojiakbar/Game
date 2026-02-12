using Game.Models;
using Microsoft.EntityFrameworkCore;
using System.Numerics;

namespace Game.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<GameMove> GameMoves => Set<GameMove>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>()
            .HasIndex(p => p.Name)
            .IsUnique();

        modelBuilder.Entity<GameSession>()
            .HasIndex(g => g.Code)
            .IsUnique();

        modelBuilder.Entity<GameMove>()
            .HasIndex(m => new { m.GameSessionId, m.MoveNumber })
            .IsUnique();

        modelBuilder.Entity<GameSession>()
            .HasMany(g => g.Moves)
            .WithOne(m => m.GameSession!)
            .HasForeignKey(m => m.GameSessionId);
    }
}
