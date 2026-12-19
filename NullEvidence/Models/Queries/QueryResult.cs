namespace NullEvidence.Models.Queries;

internal sealed record ColumnOrigin(string? Table, string? Field);
public sealed record Discovery(string Id, string Title, string? JournalEntry = null);

public sealed record QueryResult(string[] Columns, List<string?[]> Rows, bool Truncated, string? Error)
{
    internal ColumnOrigin[] Origins { get; init; } = [];
    public List<Discovery> Discoveries { get; init; } = [];
    public List<NullEvidence.Services.Dispatch> Dispatches { get; init; } = [];
    public List<string> CompletedObjectives { get; init; } = [];
    public long DurationMs { get; init; }
    public bool Recorded { get; init; }
    public int RowCount => Rows.Count;
    public static QueryResult Failure(string message) => new([], [], false, message);
}
