using NullEvidence.Models.Game;

namespace NullEvidence.Services;

internal static class DifficultyCatalog
{
    internal static readonly IReadOnlyList<DifficultyDefinition> All =
    [
        new(InvestigationDifficulty.Basic, "Rookie Detective",
            "Follow a short trail of records and compare statements with optional hints.",
            ["SELECT", "WHERE", "AND", "OR", "ORDER BY", "LIMIT", "DISTINCT"],
            "Low", HintPolicy.Optional),
        new(InvestigationDifficulty.Moderate, "Field Investigator",
            "Connect records across tables and resolve conflicting accounts.",
            ["INNER JOIN", "LEFT JOIN", "GROUP BY", "HAVING", "COUNT", "MIN", "MAX", "SUM", "AVG"],
            "Medium", HintPolicy.Limited),
        new(InvestigationDifficulty.Hard, "Master Detective",
            "Reconstruct complex timelines and uncover hidden relationships with minimal guidance.",
            ["Complex JOINs", "Subqueries", "Common table expressions", "CASE", "Window functions", "Advanced aggregation"],
            "High", HintPolicy.Minimal)
    ];
}
