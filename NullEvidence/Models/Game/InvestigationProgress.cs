namespace NullEvidence.Models.Game;

public sealed class DiscoveredEvidence
{
    public Guid InvestigationId { get; set; }
    public required string EvidenceId { get; set; }
    public DateTime DiscoveredUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StoryEventProgress
{
    public Guid InvestigationId { get; set; }
    public required string EventId { get; set; }
    public DateTime TriggeredUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadUtc { get; set; }
}

public sealed class ObjectiveProgress
{
    public Guid InvestigationId { get; set; }
    public required string ObjectiveId { get; set; }
    public DateTime? CompletedUtc { get; set; }
}

public sealed class SuspectAnalysis
{
    public Guid InvestigationId { get; set; }
    public required string SuspectId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime ReviewedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class JournalEntry
{
    public long Id { get; set; }
    public Guid InvestigationId { get; set; }
    public required string Body { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class QueryHistory
{
    public long Id { get; set; }
    public Guid InvestigationId { get; set; }
    public required string SqlText { get; set; }
    public DateTime ExecutedUtc { get; set; } = DateTime.UtcNow;
    public long DurationMs { get; set; }
    public int RowCount { get; set; }
    public bool Truncated { get; set; }
    public bool Succeeded { get; set; }
}
