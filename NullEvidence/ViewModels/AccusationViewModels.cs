using System.ComponentModel.DataAnnotations;
using NullEvidence.Models.Queries;

namespace NullEvidence.ViewModels;

public sealed class AccusationInput
{
    public Guid InvestigationId { get; set; }
    [Required(ErrorMessage = "Choose one suspect.")]
    public string? SuspectId { get; set; }
    [MinLength(1, ErrorMessage = "Select supporting evidence.")]
    public string[] EvidenceIds { get; set; } = [];
}

public sealed record AttemptSummary(Guid Id, DateTime SubmittedUtc, string Name, string Outcome);
public sealed record AccusationViewModel(Guid Id, CaseIntroductionViewModel Briefing,
    List<Discovery> Evidence, List<AttemptSummary> Attempts)
{
    public AccusationInput Selection { get; init; } = new();
}
public sealed record Reconstruction(string Motive, string Method, string TimelineDate,
    Dictionary<string, string> TimelineLocal, string[] Misdirection, string? ClosingMessage = null);
public sealed record VerdictViewModel(string CaseId, string DisplayNumber, AttemptSummary Attempt, string Feedback, List<Discovery> Evidence,
    bool ReducedMotion, bool Active, Reconstruction? Resolution, InvestigationScore? Score);
