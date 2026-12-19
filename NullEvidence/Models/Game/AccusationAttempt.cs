namespace NullEvidence.Models.Game;

public sealed class AccusationAttempt
{
    public Guid InvestigationId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string SuspectId { get; set; }
    public required string VerdictCode { get; set; }
    public DateTime SubmittedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AccusationEvidence
{
    public Guid InvestigationId { get; set; }
    public Guid AttemptId { get; set; }
    public required string EvidenceId { get; set; }
}
