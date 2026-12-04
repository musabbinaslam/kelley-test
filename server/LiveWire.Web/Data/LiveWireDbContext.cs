using LiveWire.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Data;

public sealed class LiveWireDbContext : DbContext
{
    public LiveWireDbContext(DbContextOptions<LiveWireDbContext> options)
        : base(options)
    {
    }

    public DbSet<Signal> Signals => Set<Signal>();
    public DbSet<IndicatorStatus> IndicatorStatuses => Set<IndicatorStatus>();
    public DbSet<ConfigEntry> ConfigEntries => Set<ConfigEntry>();
    public DbSet<DiscordSecret> DiscordSecrets => Set<DiscordSecret>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Signal>(entity =>
        {
            entity.HasIndex(x => x.DedupeKey).IsUnique();
            entity.Property(x => x.Platform).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Timeframe).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Direction).HasMaxLength(16).IsRequired();
            entity.Property(x => x.DedupeKey).HasMaxLength(256).IsRequired();
            entity.Property(x => x.DiscordStatus).HasMaxLength(32).IsRequired();
            entity.Property(x => x.DiscordMessageId).HasMaxLength(64);
        });

        modelBuilder.Entity<IndicatorStatus>(entity =>
        {
            entity.HasIndex(x => new { x.Platform, x.Symbol, x.Timeframe }).IsUnique();
            entity.Property(x => x.Platform).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Timeframe).HasMaxLength(16).IsRequired();
        });

        modelBuilder.Entity<ConfigEntry>(entity =>
        {
            entity.HasIndex(x => x.Key).IsUnique();
            entity.Property(x => x.Key).HasMaxLength(32).IsRequired();
            entity.Property(x => x.JsonValue).IsRequired();
        });

        modelBuilder.Entity<DiscordSecret>(entity =>
        {
            entity.Property(x => x.EncryptedWebhookUrl).IsRequired();
        });
    }
}
