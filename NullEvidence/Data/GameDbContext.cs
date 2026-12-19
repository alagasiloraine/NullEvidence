using Microsoft.EntityFrameworkCore;
using NullEvidence.Models.Game;

namespace NullEvidence.Data;

public sealed class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerSettings> PlayerSettings => Set<PlayerSettings>();
    public DbSet<PlayerCaseUnlock> PlayerCaseUnlocks => Set<PlayerCaseUnlock>();
    public DbSet<Investigation> Investigations => Set<Investigation>();
    public DbSet<DiscoveredEvidence> DiscoveredEvidence => Set<DiscoveredEvidence>();
    public DbSet<QueryHistory> QueryHistory => Set<QueryHistory>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<StoryEventProgress> StoryEventProgress => Set<StoryEventProgress>();
    public DbSet<ObjectiveProgress> ObjectiveProgress => Set<ObjectiveProgress>();
    public DbSet<SuspectAnalysis> SuspectAnalyses => Set<SuspectAnalysis>();
    public DbSet<AccusationAttempt> AccusationAttempts => Set<AccusationAttempt>();
    public DbSet<AccusationEvidence> AccusationEvidence => Set<AccusationEvidence>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<PlayerSettings>().HasKey(x => x.PlayerId);
        model.Entity<PlayerSettings>().Property(x => x.Volume).HasDefaultValue(35).HasSentinel(35);
        model.Entity<Player>().HasOne(x => x.Settings).WithOne()
            .HasForeignKey<PlayerSettings>(x => x.PlayerId);
        var unlocks = model.Entity<PlayerCaseUnlock>();
        unlocks.HasKey(x => new { x.PlayerId, x.CaseId });
        unlocks.HasOne<Player>().WithMany().HasForeignKey(x => x.PlayerId);
        var saves = model.Entity<Investigation>();
        saves.HasOne<Player>().WithMany().HasForeignKey(x => x.PlayerId);
        saves.Property(x => x.Status).HasConversion<string>();
        saves.HasIndex(x => new { x.PlayerId, x.Status, x.LastSavedUtc });

        model.Entity<DiscoveredEvidence>().HasKey(x => new { x.InvestigationId, x.EvidenceId });
        model.Entity<StoryEventProgress>().HasKey(x => new { x.InvestigationId, x.EventId });
        model.Entity<ObjectiveProgress>().HasKey(x => new { x.InvestigationId, x.ObjectiveId });
        model.Entity<SuspectAnalysis>().HasKey(x => new { x.InvestigationId, x.SuspectId });
        model.Entity<AccusationAttempt>().HasKey(x => new { x.InvestigationId, x.Id });
        model.Entity<QueryHistory>().HasIndex(x => new { x.InvestigationId, x.ExecutedUtc });
        model.Entity<JournalEntry>().HasIndex(x => new { x.InvestigationId, x.CreatedUtc });

        foreach (var entity in new[] { typeof(DiscoveredEvidence), typeof(StoryEventProgress),
            typeof(ObjectiveProgress), typeof(SuspectAnalysis), typeof(AccusationAttempt),
            typeof(QueryHistory), typeof(JournalEntry) })
        {
            model.Entity(entity).HasOne(typeof(Investigation)).WithMany()
                .HasForeignKey(nameof(Models.Game.DiscoveredEvidence.InvestigationId));
        }

        var proof = model.Entity<AccusationEvidence>();
        proof.HasKey(x => new { x.InvestigationId, x.AttemptId, x.EvidenceId });
        proof.HasOne<AccusationAttempt>().WithMany()
            .HasForeignKey(x => new { x.InvestigationId, x.AttemptId });
        proof.HasOne<DiscoveredEvidence>().WithMany()
            .HasForeignKey(x => new { x.InvestigationId, x.EvidenceId });
    }
}
