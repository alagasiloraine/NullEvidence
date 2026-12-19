namespace NullEvidence.Services;

internal static class MissingRecordStory
{
    internal static readonly StoryRule[] Events =
    [
        new("M01", "Archive supervisor", "Your first file", "I need the original before the morning review. Start with the empty shelf. If you get stuck, the case desk has optional hints."),
        new("M02", "Records desk", "A number to follow", "Titles can change between departments. The document number stays with the folder. Follow that number through the activity register.", Objective: "document"),
        new("M03", "Duty officer", "Inside the archive", "You've placed the employee in the room. Compare that visit with the file they say they came for.", Objective: "visit"),
        new("M04", "Archive supervisor", "Two versions of a return", "The last scan and the declaration disagree. Read the signed notice again. Was the employee free to move this folder?", Objective: "movement"),
        new("M05", "Nina Flores", "Waiting for the light", "I file the payroll register last. By the time I picked it up, the reader had already confirmed the audit folder.", Suspect: "R11"),
        new("M06", "Caleb Torres", "One overnight loan", "You'll find my name on the expense summary. I had permission to take it. Check the loan register.", Suspect: "R12"),
        new("M07", "Julia Mendoza", "Morning delivery", "The meeting pack was already tied up. I didn't even open it. I signed it out and headed back upstairs.", Suspect: "R13"),
        new("M08", "Duty officer", "One more look", "Keep your notes. Check the proof list on the accusation form and compare the employee numbers on the records you attached.", Attempted: true)
    ];
}
