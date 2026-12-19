namespace NullEvidence.Models.Game;

public sealed class PlayerCaseUnlock
{
    public int PlayerId { get; set; }
    public required string CaseId { get; set; }
    public DateTime UnlockedUtc { get; set; } = DateTime.UtcNow;
    public required string UnlockSource { get; set; }
}
