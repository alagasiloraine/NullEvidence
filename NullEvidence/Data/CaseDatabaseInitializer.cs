using Microsoft.Data.Sqlite;
using NullEvidence.Services;

namespace NullEvidence.Data;

public sealed class CaseDatabaseInitializer(DatabasePaths paths)
{
    private static async Task ApplyAsync(SqliteCommand command, string caseId, string file, CancellationToken token)
    {
        using var stream = typeof(CaseDatabaseInitializer).Assembly.GetManifestResourceStream(
            $"NullEvidence.Data.Cases.Case{caseId}.{file}.sql")
            ?? throw new InvalidOperationException($"Missing Case {caseId} resource: {file}.");
        using var reader = new StreamReader(stream);
        command.CommandText = await reader.ReadToEndAsync(token);
        await command.ExecuteNonQueryAsync(token);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        foreach (var definition in CaseCatalog.All.Where(c => c.HasArchive))
            await InitializeCaseAsync(definition.Id, cancellationToken);
    }

    private async Task InitializeCaseAsync(string caseId, CancellationToken cancellationToken)
    {
        var path = paths.ForCase(caseId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            ForeignKeys = true
        };
        await using var connection = new SqliteConnection(settings.ToString());
        await connection.OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        var version = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (version == 0)
        {
            command.CommandText = "SELECT COUNT(*) FROM sqlite_schema WHERE name NOT LIKE 'sqlite_%';";
            if (Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken)) != 0)
                throw new InvalidOperationException("Cannot initialize an unrecognized nonempty case database.");

            await ApplyAsync(command, caseId, "Schema", cancellationToken);
        }
        if (version is 0 or 1)
        {
            await ApplyAsync(command, caseId, "Seed", cancellationToken);
            command.CommandText = "PRAGMA user_version = 2;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        else if (version != 2)
        {
            throw new InvalidOperationException($"Unsupported Case {caseId} schema version: {version}.");
        }
        transaction.Commit();
    }
}
