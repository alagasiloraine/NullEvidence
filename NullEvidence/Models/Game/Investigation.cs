namespace NullEvidence.Models.Game;

public enum InvestigationStatus { Active, Completed }

public sealed class Investigation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int PlayerId { get; set; }
    public required string CaseId { get; set; }
    public InvestigationStatus Status { get; set; }
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastSavedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }
}
