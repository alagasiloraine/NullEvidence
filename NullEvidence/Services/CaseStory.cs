namespace NullEvidence.Services;

internal sealed record StoryRule(string Id, string Sender, string Subject, string Body,
    string[]? Evidence = null, string? Objective = null, string? Suspect = null,
    int MinimumClues = 0, bool Attempted = false);

internal static class CaseStory
{
    internal static readonly StoryRule[] Events =
    [
        new("D01", "Inspector Vale", "Before the board meets",
            "The board wants a name by eight. I told them they could have a timeline first. Start with the dossier. Separate the copies that stayed inside from the one that left."),
        new("D02", "Unknown sender", "A name in a box",
            "I used to type those night books. The operator field is what Records signed off on in the morning. That isn’t always what the first sheet said.", Evidence: ["E002"]),
        new("D03", "Records desk", "The second sheet",
            "We kept both pages. The ink dries faster on the top sheet, but the carbon underneath keeps the pressure of the first signature.", Evidence: ["E001", "E019"]),
        new("D04", "Inspector Vale", "Fix the minute",
            "Now we have a departure time. Put everyone somewhere at that minute. A scheduled shift tells you where someone should have been, not where they were.", Objective: "timeline"),
        new("D05", "Night clerk", "Property of Meridian",
            "The device register lists the person responsible for the equipment cupboard. The receipts tell you who walked away with each unit.", Evidence: ["E020"]),
        new("D06", "Inspector Vale", "Two rooms",
            "Read the room observations side by side. Draw two lines through the same six minutes. Which statement can no longer be true as written?", Evidence: ["E007", "E008"]),
        new("D07", "Unknown sender", "An empty lobby",
            "A courier booking, a signed exception, an empty lobby. I nearly lost a week’s pay over a collection that never happened.", Evidence: ["E014", "E015"]),
        new("D08", "Board liaison", "A question of timing",
            "Three items on the board already. Before you draw a line between two names, find a record neither of them wrote.", MinimumClues: 3),
        new("D09", "Inspector Vale", "Custody established",
            "You’ve separated an account from a person. Now compare the paperwork filed before the transfer with what was filed afterward.", Objective: "custody"),
        new("D10", "Finance desk", "Terms, not totals",
            "Large figures get everyone’s attention. I’d read the memo first. A balance usually has an advance, and an advance has terms.", Evidence: ["E018"]),
        new("D11", "Inspector Vale", "Keep the originals",
            "Your reconstruction has independent support. Keep the originals beside the corrections. The board will ask why the first version matters.", Objective: "corroboration"),
        new("D12", "Adrian Cruz", "Addendum to statement",
            "I said we started together. I didn’t say we finished together. The count sheet stayed on my desk when Sophia went downstairs.", Suspect: "EMP001"),
        new("D13", "Marcus Reyes", "A signature in advance",
            "I signed the collection slip before my tea went cold. That’s why I remember it. I can’t tell you the driver’s name. I never saw one.", Suspect: "EMP002"),
        new("D14", "Elena Torres", "Two copies",
            "I asked Records to witness mine. If you find two copies of the same size, look at the destinations before you decide which one was mine.", Suspect: "EMP003"),
        new("D15", "Victor Santos", "End of shift",
            "A manifest isn’t a delivery, Detective. Half the things that leave this office have my department’s name on them. Ask Finance about the envelope.", Suspect: "EMP004"),
        new("D16", "Sophia Lim", "In the margin",
            "Yes, the note is mine. I wrote it standing up. That’s why the last word runs off the edge. I wanted the next shift to see the tray was empty.", Suspect: "EMP005"),
        new("D17", "Daniel Ramos", "Overtime",
            "They told me to go home at ten. Then they said I couldn’t claim the extra hours without a closed visitor book. I kept every slip.", Suspect: "EMP006"),
        new("D18", "Inspector Vale", "Reconsider the file",
            "The inquiry remains open. Separate what establishes the transfer from what establishes who was there and why. Which claim lacks a second source?", Attempted: true)
    ];
}
