namespace NullEvidence.ViewModels;

public sealed record InvestigationScore(int EvidencePoints, int AccuracyPoints)
{
    public const int SolvedPoints = 60;
    public int Total => SolvedPoints + EvidencePoints + AccuracyPoints;
    public string Rating => Total switch
    {
        100 => "Perfect",
        >= 90 => "Excellent",
        >= 80 => "Strong",
        _ => "Solved"
    };
}

public sealed record CompletedRun(string CaseId, string DisplayNumber, string Title, DateTime? CompletedUtc,
    Guid? VerdictId, InvestigationScore Score, bool PersonalBest);

public sealed record Achievement(string Name, string Requirement, int Progress, int Target)
{
    public bool Unlocked => Progress >= Target;
}

public sealed record ProfileViewModel(string Name, string Rank, int Experience, string? NextRank, int? NextThreshold,
    int CasesSolved, int ActiveRuns, int Clues, int Queries, int Attempts, int CorrectAttempts,
    IReadOnlyList<CompletedRun> History, IReadOnlyList<Achievement> Achievements, bool ReducedMotion);
