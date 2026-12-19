using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using NullEvidence.Data;
using NullEvidence.Models.Queries;
using static NullEvidence.Services.Query.SqliteNative;

namespace NullEvidence.Services.Query;

public sealed class CaseQueryReader(CaseConnectionFactory factory, CaseScope scope)
{
    private static readonly HashSet<string> Functions = new(StringComparer.OrdinalIgnoreCase)
    {
        "count", "sum", "avg", "min", "max", "total", "group_concat", "string_agg", "abs", "round",
        "lower", "upper", "length", "trim", "ltrim", "rtrim", "substr", "substring", "instr", "replace",
        "like", "glob", "coalesce", "ifnull", "nullif", "iif", "typeof", "date", "time", "datetime",
        "julianday", "unixepoch", "strftime", "timediff", "current_date", "current_time", "current_timestamp",
        "row_number", "rank", "dense_rank", "lag", "lead", "first_value", "last_value", "concat", "concat_ws"
    };
    private int Authorize(nint state, int action, nint first, nint second, nint database, nint source)
    {
        const int read = 20, select = 21, function = 31, recursive = 33;
        var allowed = action switch
        {
            select or recursive => true,
            read => (database == 0 || Marshal.PtrToStringUTF8(database) == "main") &&
                scope.Content.Tables.Contains(Marshal.PtrToStringUTF8(first) ?? ""),
            function => Functions.Contains(Marshal.PtrToStringUTF8(second) ?? ""),
            _ => false
        };
        return allowed ? 0 : 1;
    }

    public QueryResult Execute(string sql, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Authorizer policy = Authorize;
        using var connection = factory.CreateConnection();
        connection.Open();
        var db = connection.Handle!.DangerousGetHandle();
        if (sqlite3_set_authorizer(db, policy, 0) != 0)
            return QueryResult.Failure("The investigation database is unavailable.");
        sqlite3_limit(db, 0, 262144); // Value or row bytes
        sqlite3_limit(db, 2, 64); // Columns
        sqlite3_limit(db, 3, 64); // Expression depth
        sqlite3_limit(db, 4, 12); // Compound terms
        sqlite3_limit(db, 5, 25000); // Compiled instructions
        sqlite3_limit(db, 7, 0); // Attached databases
        sqlite3_limit(db, 8, 512); // Pattern length
        sqlite3_limit(db, 9, 0); // Bound variables
        Progress progress = _ => token.IsCancellationRequested ? 1 : 0;
        sqlite3_progress_handler(db, 1000, progress, 0);
        try
        {
            using var registration = token.Register(() => sqlite3_interrupt(db));
            var result = Prepare(db, sql, token);
            token.ThrowIfCancellationRequested();
            return result;
        }
        finally
        {
            sqlite3_progress_handler(db, 0, null, 0);
            GC.KeepAlive(progress);
            GC.KeepAlive(policy);
        }
    }

    private static QueryResult Prepare(nint db, string sql, CancellationToken token)
    {
        var bytes = Encoding.UTF8.GetBytes(sql + "\0");
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        nint statement = 0;
        try
        {
            // SQLite's tail pointer distinguishes extra statements from comments and quoted semicolons.
            var cursor = pin.AddrOfPinnedObject();
            var end = cursor + bytes.Length - 1;
            while (cursor < end)
            {
                token.ThrowIfCancellationRequested();
                var rc = sqlite3_prepare_v2(db, cursor, (int)(end - cursor), out var next, out var tail);
                if (rc != 0) return Error(db, rc);
                if (next != 0)
                {
                    if (statement != 0)
                    {
                        sqlite3_finalize(next);
                        return QueryResult.Failure("Run one query at a time.");
                    }
                    statement = next;
                }
                if (tail <= cursor) return QueryResult.Failure("Invalid SQL statement.");
                cursor = tail;
            }
            if (statement == 0 || sqlite3_stmt_readonly(statement) == 0 || sqlite3_column_count(statement) == 0)
                return QueryResult.Failure("Enter a single read-only query.");
            var result = Read(db, statement, token);
            if (result.Rows.Count == 0) return result;

            // Compound SELECT metadata describes only one branch. Let SQLite classify it
            // without executing it again or treating keywords inside strings as operators.
            var previous = sqlite3_limit(db, 4, 1);
            try
            {
                var check = sqlite3_prepare_v2(db, pin.AddrOfPinnedObject(), bytes.Length - 1, out var probe, out _);
                if (probe != 0) sqlite3_finalize(probe);
                return check == 0 ? result : result with { Origins = [] };
            }
            finally { sqlite3_limit(db, 4, previous); }
        }
        finally
        {
            if (statement != 0) sqlite3_finalize(statement);
            pin.Free();
        }
    }

    private static QueryResult Read(nint db, nint statement, CancellationToken token)
    {
        var columns = new string[sqlite3_column_count(statement)];
        var origins = new ColumnOrigin[columns.Length];
        for (var i = 0; i < columns.Length; i++)
        {
            columns[i] = Marshal.PtrToStringUTF8(sqlite3_column_name(statement, i)) ?? "";
            origins[i] = new(Marshal.PtrToStringUTF8(sqlite3_column_table_name(statement, i)),
                Marshal.PtrToStringUTF8(sqlite3_column_origin_name(statement, i)));
        }
        var remaining = 2_000_000 - 8192 - JsonSerializer.SerializeToUtf8Bytes(columns).Length;
        if (remaining <= 0) return QueryResult.Failure("Column labels exceed the result limit.");
        List<string?[]> rows = [];
        QueryResult Finish(bool truncated) => new(columns, rows, truncated, null) { Origins = origins };
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var rc = sqlite3_step(statement);
            if (rc == 101) return Finish(false);
            if (rc != 100) return Error(db, rc);
            if (rows.Count == 500) return Finish(true);
            var row = new string?[columns.Length];
            var size = 2;
            for (var i = 0; i < columns.Length; i++)
            {
                row[i] = sqlite3_column_type(statement, i) switch
                {
                    5 => null,
                    4 => $"[Binary: {sqlite3_column_bytes(statement, i)} bytes]",
                    _ => Marshal.PtrToStringUTF8(sqlite3_column_text(statement, i), sqlite3_column_bytes(statement, i))
                };
                size += row[i] is string text ? JsonEncodedText.Encode(text).EncodedUtf8Bytes.Length + 3 : 5;
                if (size > remaining) return Finish(true);
            }
            remaining -= size;
            rows.Add(row);
        }
    }

    private static QueryResult Error(nint db, int rc)
    {
        if (rc == 1 && Marshal.PtrToStringUTF8(sqlite3_errmsg(db)) is { Length: <= 240 } message &&
            (message.StartsWith("near ") || message.StartsWith("no such ") || message.StartsWith("ambiguous column") ||
             message.StartsWith("incomplete input") || message.StartsWith("wrong number of arguments")))
            return QueryResult.Failure(message);
        return QueryResult.Failure(rc switch
        {
            23 => "Only approved case tables and read-only functions are available.",
            7 or 18 => "Query exceeds the size or complexity limit.",
            _ => "SQLite could not run this query. Check its syntax and simplify the expression."
        });
    }
}
