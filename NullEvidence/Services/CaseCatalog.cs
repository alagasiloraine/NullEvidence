using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

internal sealed record CaseContent(
    Func<CaseCard, SettingsViewModel, CaseIntroductionViewModel> Briefing,
    HashSet<string> Tables, EvidenceRule[] Evidence, string[] Objectives,
    Func<HashSet<string>, IEnumerable<string>> Achieved, StoryRule[] Events, bool Preview = false);

internal sealed record CaseDefinition(string Id, string DisplayNumber, string Title, string Summary, InvestigationDifficulty Difficulty,
    string? Requires, CaseContent? Content, bool ArchiveReady = false)
{
    public bool HasArchive => ArchiveReady || Content != null;
}

internal static class CaseCatalog
{
    internal const string First = "001";
    internal const string Beginner = "003";
    internal static bool BeginnerReleased => All.Any(c => c.Id == Beginner && c.Content is { Preview: false });
    internal static readonly CaseDefinition[] All =
    [
        new(Beginner, "001", "The Missing Record",
            "Three employees visited a restricted archive. At evening inventory, a confidential folder was missing from its shelf.",
            InvestigationDifficulty.Basic, null, MissingRecord.Content),
        new(First, "002", "The Traitor Protocol",
            "Six employees stayed late. A classified dossier left the building. The night register tells two different stories.",
            InvestigationDifficulty.Moderate, Beginner, new(CaseService.FirstBriefing, new(StringComparer.OrdinalIgnoreCase)
            {
                "Departments", "Employees", "Devices", "EmployeeSchedules", "Documents", "AccessLogs",
                "SecurityLogs", "SecurityOverrides", "Messages", "FileTransfers", "FinancialTransactions", "ArchivedRecords"
            }, CaseEvidence.Rules, CaseEvidence.Objectives, CaseEvidence.Achieved, CaseStory.Events)),
        new("002", "003", "The Silent Platform",
            "A commuter disappears between two stations. Her ticket is scanned again three days later.",
            InvestigationDifficulty.Hard, First, SilentPlatform.Content)
    ];

    internal static readonly CaseDefinition LegacyDefault = All.Single(c => c.Id == First);

    internal static string? DisplayNumberFor(string? id) => All.SingleOrDefault(c => c.Id == id)?.DisplayNumber;
}

// One scope per request; legacy unprefixed game links refer to the original case only.
public sealed class CaseScope
{
    internal CaseDefinition Definition { get; set; } = CaseCatalog.LegacyDefault;
    internal string Id => Definition.Id;
    internal CaseContent Content => Definition.Content ?? throw new InvalidOperationException("Case not released.");
}
