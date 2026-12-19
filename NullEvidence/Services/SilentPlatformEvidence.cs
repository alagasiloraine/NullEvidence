namespace NullEvidence.Services;

internal static class SilentPlatformEvidence
{
    internal static readonly EvidenceRule[] Rules =
    [
        new("R01", "The last entry", "Ticket", "TicketTransactions", 9009, ["CardId", "StationId", "ScannedAt", "ScanType"], [], "N47"),
        new("R02", "An unfinished journey", "Journey", "PassengerJourneys", 9105, ["EntryId", "Carriage", "ExpectedStopId", "ExitId"], [], "N47"),
        new("R03", "The pier stop", "Timetable", "TrainSchedules", 2123, ["StationId", "RouteId", "ActualAt"], [], "N47"),
        new("R04", "Arrival at Westbridge", "Timetable", "TrainSchedules", 2124, ["StationId", "RouteId", "ActualAt"], [], "N47"),
        new("R05", "The sealed tote", "Property", "LostAndFound", 9202, ["Description", "CardId", "BatchCode", "FoundAt"], ["P105"], "LP-44"),
        new("R06", "Three days later", "Ticket", "TicketTransactions", 9010, ["CardId", "StationId", "ScannedAt", "ScanType", "BatchCode"], [], "LP-44"),
        new("R07", "Depot intake", "Report", "IncidentReports", 9704, ["Narrative"], [], "LP-44"),
        new("R08", "Seal inspection", "Archive", "ArchivedRecords", 9806, ["OriginalData"], ["P105"], "LP-44"),
        new("R09", "The sorting room", "Statement", "WitnessStatements", 9409, ["Statement"], [], "LP-44"),
        new("R10", "A station repurposed", "Station", "Stations", 6, ["Name", "ClosedToPassengersFrom", "CurrentUse"], [], "LP-44"),
        new("R11", "The last sweep", "Report", "IncidentReports", 9703, ["Narrative", "OccurredAt"], ["P104", "P105"], "N47"),
        new("R12", "A minute away", "Statement", "WitnessStatements", 9407, ["Statement"], ["P108"], "N47"),
        new("R13", "The conductor's recollection", "Statement", "WitnessStatements", 9403, ["Statement", "ObservedAt"], ["P104"], "N47"),
        new("R14", "A paper crossing", "Report", "IncidentReports", 9702, ["Narrative", "OccurredAt"], ["P106", "P107"], "W-83"),
        new("R15", "The yellow copy", "Archive", "ArchivedRecords", 9804, ["OriginalData"], ["P106", "P107"], "W-83"),
        new("R16", "Departure manifest", "Report", "IncidentReports", 9707, ["Narrative", "OccurredAt"], ["P109"], "W-83"),
        new("R17", "Harbour dispatch", "Report", "IncidentReports", 9705, ["Narrative"], [], "Gull House"),
        new("R18", "The lodge register", "Archive", "ArchivedRecords", 9807, ["OriginalData"], [], "Gull House"),
        new("R19", "End of shift", "Statement", "WitnessStatements", 9405, ["WitnessId", "Statement"], ["P106"], "Claims clinic"),
        new("R20", "Clinic duty", "Roster", "StaffSchedules", 8033, ["EmployeeId", "StationId", "EndsAt"], ["P106"], "Claims clinic"),
        new("R21", "The cafe witness", "Statement", "WitnessStatements", 9410, ["Statement", "ObservedAt"], ["P106"], "W-83"),
        new("R22", "The sailing notice", "Report", "IncidentReports", 9701, ["Narrative", "OccurredAt"], ["P107"], "Gull House"),
        new("R23", "Change of venue", "Message", "Messages", 9506, ["SenderId", "RecipientId", "Body"], ["P106"], "Gull House"),
        new("R24", "The booking request", "Message", "Messages", 9513, ["SenderId", "Body"], ["P106", "P109"], "W-83"),
        new("R25", "Reservation carbon", "Archive", "ArchivedRecords", 9802, ["OriginalData"], ["P106"], "W-83"),
        new("R26", "Monday's appointment", "Message", "Messages", 9504, ["RecipientId", "Body"], ["P106"], "H-17"),
        new("R27", "The referral", "Finance", "FinancialTransactions", 9603, ["PassengerId", "Reference", "AmountCents", "Memo"], ["P106"], "H-17"),
        new("R28", "Release payment", "Finance", "FinancialTransactions", 9605, ["PassengerId", "Reference", "Memo"], ["P106"], "H-17"),
        new("R29", "Hearing minutes", "Report", "IncidentReports", 9706, ["Narrative"], [], "H-17"),
        new("R30", "Two invoices", "Archive", "ArchivedRecords", 9803, ["OriginalData"], ["P106"], "H-17"),
        new("R31", "A disputed caption", "Archive", "ArchivedRecords", 9805, ["OriginalData"], ["P103"], "Photograph"),
        new("R32", "The photographer's account", "Statement", "WitnessStatements", 9402, ["Statement"], ["P103"], "Photograph"),
        new("R33", "The family lease", "Message", "Messages", 9514, ["RecipientId", "Body"], ["P102"], "Family"),
        new("R34", "The first report", "Report", "MissingPersonReports", 9303, ["PassengerId", "Details"], ["P102"], "Family"),
        new("R35", "The earlier warrant", "Finance", "FinancialTransactions", 9606, ["PassengerId", "Reference", "Memo"], ["P107"], "Warrants"),
        new("R36", "The agent's warning", "Message", "Messages", 9505, ["SenderId", "RecipientId", "Body"], ["P109", "P106"], "Gull House")
    ];

    internal static readonly string[] Objectives = ["journey", "property", "witnesses", "motive"];

    internal static IEnumerable<string> Achieved(HashSet<string> ids)
    {
        bool All(params string[] keys) => ids.IsSupersetOf(keys);
        if (All("R01", "R02", "R16") && (ids.Contains("R14") || ids.Contains("R15")) &&
            (ids.Contains("R17") || ids.Contains("R18"))) yield return Objectives[0];
        if (All("R05", "R06") && (ids.Contains("R07") || All("R08", "R09"))) yield return Objectives[1];
        if (All("R03", "R19", "R20") && (ids.Contains("R15") || All("R14", "R21"))) yield return Objectives[2];
        if (ids.Contains("R29") && (All("R26", "R28") || All("R27", "R30"))) yield return Objectives[3];
    }
}
