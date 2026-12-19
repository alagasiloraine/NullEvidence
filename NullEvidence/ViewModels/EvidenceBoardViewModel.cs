using NullEvidence.Models.Queries;

namespace NullEvidence.ViewModels;

public sealed record EvidenceCard(string Id, string Title, string Category, string Source, DateTime FoundUtc,
    Dictionary<string, string?> Facts, string[] Suspects, List<Discovery> Related);
public sealed record EvidenceBoardViewModel(string CaseId, string DisplayNumber, bool ReducedMotion, List<EvidenceCard> Cards, List<string> Notes, bool CanAccuse);
