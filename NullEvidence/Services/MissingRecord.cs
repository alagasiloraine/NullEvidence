using NullEvidence.ViewModels;

namespace NullEvidence.Services;

internal static class MissingRecord
{
    internal static readonly CaseContent Content = new(Briefing, new(StringComparer.OrdinalIgnoreCase)
    {
        "Employees", "Documents", "ArchiveAccess", "DocumentActivity"
    }, MissingRecordEvidence.Rules, MissingRecordEvidence.Objectives, MissingRecordEvidence.Achieved, MissingRecordStory.Events);

    private static CaseIntroductionViewModel Briefing(CaseCard file, SettingsViewModel settings) => new(
        file, settings,
        [
            new("R11", "Nina Flores", "Records Assistant",
                "I returned three folders. The audit was one of them. I waited for the shelf reader before I left."),
            new("R12", "Caleb Torres", "Finance Officer",
                "I went straight to the expense summary. That's the only file I touched. I took it upstairs for the night."),
            new("R13", "Julia Mendoza", "Administrative Coordinator",
                "I was the last one in. I collected the meeting pack and left. Nobody asked me to check the shelves.")
        ],
        [
            "Find the missing confidential document and its assigned shelf.",
            "Identify the employee who opened it after it was shelved. Verify their name, entry and exit.",
            "Trace the move, compare the return with the final scan and decide whether the discrepancy was deliberate."
        ],
        "10 September 2026 / Halcyon Records Center",
        "At 20:15 the evening inventory flagged a missing confidential document. The supervisor checked the shelf twice. The space was empty.",
        "The archive switched to restricted access at 18:00. Three employees visited before the alert. Their signed activity slips and the archive's automatic readings are filed together.",
        "The register distinguishes a person's declaration from a physical scan. A blank employee number on a scan means it was automatic. All times are local.",
        "Attach the missing document, employee identity, entry and exit, signed opening, move, declared return and final scan.",
        Hints: [
            "Start with Documents. Look for the status that matches the supervisor's report. Include the primary key and the other facts in each result.",
            "Use the document number in DocumentActivity. Compare the employee number with Employees and ArchiveAccess. You can run a separate query for each table.",
            "Try SELECT * FROM DocumentActivity WHERE DocumentId = 202 ORDER BY ActivityTime; then replace the example number with yours. Compare the last two actions."
        ]);
}
