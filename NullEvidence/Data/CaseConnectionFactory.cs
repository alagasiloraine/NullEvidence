using Microsoft.Data.Sqlite;
using NullEvidence.Services;

namespace NullEvidence.Data;

public sealed class CaseConnectionFactory(DatabasePaths paths, CaseScope scope)
{
    public SqliteConnection CreateConnection() => new(new SqliteConnectionStringBuilder
    {
        DataSource = paths.ForCase(scope.Id),
        Mode = SqliteOpenMode.ReadOnly,
        Cache = SqliteCacheMode.Private,
        Pooling = false,
        ForeignKeys = true
    }.ToString());
}
