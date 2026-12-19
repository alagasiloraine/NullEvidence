namespace NullEvidence.Services;

internal static class MissingRecordEvidence
{
    internal static readonly EvidenceRule[] Rules =
    [
        new("B01", "The empty shelf", "Document", "Documents", 204, ["Title", "Classification", "StorageLocation", "Status"], [], "Shelf"),
        new("B02", "Finance roster", "Identity", "Employees", 12, ["FullName", "Department"], ["R12"], "Visit"),
        new("B03", "Evening entry", "Access", "ArchiveAccess", 305, ["EmployeeId", "AccessTime", "Action"], ["R12"], "Visit"),
        new("B04", "Evening exit", "Access", "ArchiveAccess", 306, ["EmployeeId", "AccessTime", "Action"], ["R12"], "Visit"),
        new("B05", "Signed hold notice", "Activity", "DocumentActivity", 407, ["DocumentId", "EmployeeId", "ActivityTime", "Action", "Details"], ["R12"], "Visit"),
        new("B06", "A different destination", "Activity", "DocumentActivity", 408, ["DocumentId", "EmployeeId", "ActivityTime", "Action", "Destination"], ["R12"], "Location"),
        new("B07", "Return declaration", "Activity", "DocumentActivity", 409, ["DocumentId", "EmployeeId", "ActivityTime", "Action", "Destination", "Details"], ["R12"], "Location"),
        new("B08", "Inventory exception", "Scan", "DocumentActivity", 411, ["DocumentId", "ActivityTime", "Action", "Destination", "Details"], [], "Location"),
        new("B09", "First shelf confirmation", "Scan", "DocumentActivity", 404, ["DocumentId", "ActivityTime", "Action", "Destination"], [], "Shelf"),
        new("B10", "The meeting pack", "Activity", "DocumentActivity", 410, ["DocumentId", "EmployeeId", "ActivityTime", "Action", "Details"], ["R13"], "Visit")
    ];

    internal static readonly string[] Objectives = ["document", "visit", "movement"];

    internal static IEnumerable<string> Achieved(HashSet<string> known)
    {
        if (known.Contains("B01")) yield return "document";
        if (known.IsSupersetOf(["B02", "B03", "B04", "B05"])) yield return "visit";
        if (known.IsSupersetOf(["B05", "B06", "B07", "B08"])) yield return "movement";
    }
}
