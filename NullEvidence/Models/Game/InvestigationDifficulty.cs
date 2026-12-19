namespace NullEvidence.Models.Game;

public enum InvestigationDifficulty
{
    Basic = 1,
    Moderate = 2,
    Hard = 3
}

public sealed record DifficultyDefinition(InvestigationDifficulty Level, string DetectiveRank,
    string Description, IReadOnlyList<string> SqlConcepts, string Complexity, HintPolicy Hints)
{
    public string DisplayName => Level.ToString().ToUpperInvariant();
    public int DisplayOrder => (int)Level;
}
