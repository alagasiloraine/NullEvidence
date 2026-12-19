namespace NullEvidence.Services;

internal sealed record EvidenceRule(string Id, string Title, string Category, string Table, int Key,
    string[] Fields, string[] Suspects, string Thread);

internal static class CaseEvidence
{
    internal static readonly EvidenceRule[] Rules =
    [
        new("E001", "Two entries, one register", "Archive", "ArchivedRecords", 8804, ["OriginalData"], ["EMP005"], "Night register"),
        new("E002", "A late opening", "Access", "AccessLogs", 8211, ["EmployeeId", "DeviceId", "AccessTime", "Resource"], ["EMP001"], "Northstar"),
        new("E003", "Beyond the annex", "Transfer", "FileTransfers", 8304, ["DocumentId", "TransferTime", "Destination"], [], "Northstar"),
        new("E004", "The escrow receipt", "Archive", "ArchivedRecords", 8802, ["OriginalData"], ["EMP003"], "Northstar"),
        new("E005", "Signed out at stores", "Custody", "SecurityLogs", 8601, ["EmployeeId", "DeviceId", "Details"], ["EMP004"], "Equipment loan"),
        new("E006", "The late return", "Custody", "SecurityLogs", 8608, ["EmployeeId", "DeviceId", "Details"], ["EMP004"], "Equipment loan"),
        new("E007", "Inventory room observation", "Witness", "SecurityLogs", 8605, ["Details"], ["EMP001"], "Room observations"),
        new("E008", "Dispatch room observation", "Witness", "SecurityLogs", 8606, ["Details"], ["EMP004"], "Room observations"),
        new("E009", "The carbon copy", "Archive", "ArchivedRecords", 8805, ["OriginalData"], ["EMP004"], "Night register"),
        new("E010", "A revised entry", "Archive", "ArchivedRecords", 8806, ["OriginalData"], ["EMP001", "EMP004"], "Night register"),
        new("E011", "An advance", "Finance", "FinancialTransactions", 8704, ["EmployeeId", "Counterparty", "Memo"], ["EMP004"], "Remittance"),
        new("E012", "Terms of payment", "Archive", "ArchivedRecords", 8803, ["OriginalData"], [], "Remittance"),
        new("E013", "The balance", "Finance", "FinancialTransactions", 8708, ["EmployeeId", "Counterparty", "Memo"], ["EMP004"], "Remittance"),
        new("E014", "An unused exception", "Witness", "SecurityLogs", 8607, ["Details"], ["EMP002"], "Courier booking"),
        new("E015", "The cancellation slip", "Archive", "ArchivedRecords", 8801, ["OriginalData"], ["EMP006"], "Courier booking"),
        new("E016", "A second pair of eyes", "Witness", "SecurityLogs", 8604, ["EmployeeId", "Details"], ["EMP005", "EMP002"], "Room observations"),
        new("E017", "A reimbursement reversed", "Finance", "FinancialTransactions", 8702, ["EmployeeId", "Memo"], ["EMP003"], "Expenses"),
        new("E018", "The disputed claim", "Message", "Messages", 8410, ["Body"], ["EMP003", "EMP004"], "Expenses"),
        new("E019", "Both copies kept", "Message", "Messages", 8416, ["Body"], ["EMP006", "EMP004"], "Night register"),
        new("E020", "The loan deadline", "Message", "Messages", 8409, ["Body"], ["EMP005", "EMP004"], "Equipment loan"),
        new("E021", "Dispatch duty roster", "Schedule", "EmployeeSchedules", 8104, ["EmployeeId", "Location", "ShiftStart", "ShiftEnd"], ["EMP004"], "Equipment loan")
    ];

    internal static readonly string[] Objectives = ["timeline", "custody", "corroboration"];

    internal static IEnumerable<string> Achieved(HashSet<string> ids)
    {
        if (ids.Contains("E003")) yield return Objectives[0];
        if (ids.IsSupersetOf(["E002", "E021"]) && (ids.Contains("E008") || ids.IsSupersetOf(["E005", "E006"])))
            yield return Objectives[1];
        if (ids.IsSupersetOf(["E009", "E010"]) && (ids.Contains("E013") || ids.IsSupersetOf(["E011", "E012"])))
            yield return Objectives[2];
    }
}
