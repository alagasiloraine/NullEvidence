using NullEvidence.Models.Game;

namespace NullEvidence.ViewModels;

public sealed record CaseCard(string Id, string DisplayNumber, string Title, string Summary, InvestigationDifficulty Difficulty,
    bool Available, bool Active, bool Completed, string? RequiredDisplayNumber, bool Released, bool Preview)
{
    public string Status => !Released ? "Coming soon" : !Available ? "Locked"
        : Active ? (Completed ? "Replay in progress" : "In progress") : Completed ? "Completed" : "Available";
    public string Completion => Preview ? "Investigation preview" : Completed ? "Solved" : "Unsolved";
}

public sealed record CaseSelectionViewModel(IReadOnlyList<CaseCard> Cases, bool ReducedMotion,
    IReadOnlyList<DifficultyDefinition> Filters, InvestigationDifficulty? SelectedDifficulty = null);
public sealed record SuspectProfile(string Id, string Name, string Department, string Statement);
public sealed record CaseIntroductionViewModel(CaseCard File, SettingsViewModel Settings,
    IReadOnlyList<SuspectProfile> Suspects, IReadOnlyList<string> Objectives,
    string DateLocation, string Report, string Background, string InitialEvidence, string ProofPrompt,
    MissingPerson? Missing = null, IReadOnlyList<string>? Hints = null);

public sealed record MissingPerson(string Name, int Age, string Occupation, string Train, string Origin,
    string Destination, string EntryTime, string DueTime);
