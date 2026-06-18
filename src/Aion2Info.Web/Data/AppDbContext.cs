using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Models;

namespace Aion2Info.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<CombatSession> CombatSessions => Set<CombatSession>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<PlayerRecord> PlayerRecords => Set<PlayerRecord>();
    public DbSet<SkillRecord> SkillRecords => Set<SkillRecord>();
    public DbSet<BuffRecord> BuffRecords => Set<BuffRecord>();
    public DbSet<BossDebuffRecord> BossDebuffRecords => Set<BossDebuffRecord>();
    public DbSet<TimelineEntry> TimelineEntries => Set<TimelineEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // === CombatSession ===
        modelBuilder.Entity<CombatSession>(entity =>
        {
            entity.HasIndex(e => e.Timestamp).HasDatabaseName("IX_CombatSession_Timestamp");
            entity.HasIndex(e => e.DungeonId).HasDatabaseName("IX_CombatSession_DungeonId");
            entity.HasIndex(e => e.Target).HasDatabaseName("IX_CombatSession_Target");
        });

        // === Character ===
        modelBuilder.Entity<Character>(entity =>
        {
            entity.HasIndex(e => new { e.Name, e.ServerId })
                  .IsUnique()
                  .HasDatabaseName("IX_Character_Name_ServerId");
        });

        // === PlayerRecord ===
        modelBuilder.Entity<PlayerRecord>(entity =>
        {
            entity.HasIndex(e => e.CombatSessionId).HasDatabaseName("IX_PlayerRecord_CombatSessionId");
            entity.HasIndex(e => e.CharacterId).HasDatabaseName("IX_PlayerRecord_CharacterId");
            entity.HasIndex(e => e.Dps).HasDatabaseName("IX_PlayerRecord_Dps");

            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.PlayerRecords)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Character)
                  .WithMany(c => c.PlayerRecords)
                  .HasForeignKey(e => e.CharacterId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === SkillRecord ===
        modelBuilder.Entity<SkillRecord>(entity =>
        {
            entity.HasOne(e => e.PlayerRecord)
                  .WithMany(p => p.SkillRecords)
                  .HasForeignKey(e => e.PlayerRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === BuffRecord ===
        modelBuilder.Entity<BuffRecord>(entity =>
        {
            entity.HasOne(e => e.PlayerRecord)
                  .WithMany(p => p.BuffRecords)
                  .HasForeignKey(e => e.PlayerRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === BossDebuffRecord ===
        modelBuilder.Entity<BossDebuffRecord>(entity =>
        {
            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.BossDebuffRecords)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === TimelineEntry ===
        modelBuilder.Entity<TimelineEntry>(entity =>
        {
            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.TimelineEntries)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
