using NullEvidence.Models.Game;

namespace NullEvidence.ViewModels;

public sealed record DifficultyCard(DifficultyDefinition Difficulty, int TotalCases, int AvailableCases,
    int CompletedCases);

public sealed record DifficultySelectionViewModel(IReadOnlyList<DifficultyCard> Levels, bool ReducedMotion);
