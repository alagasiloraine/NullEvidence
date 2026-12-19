using Microsoft.Data.Sqlite;
using NullEvidence.Services;

namespace NullEvidence.Data;

public sealed class DatabasePaths
{
    public string GameSystem { get; }
    private readonly Dictionary<string, string> _cases;
    public string ForCase(string id) => _cases[id];

    public DatabasePaths(IConfiguration configuration, string contentRoot)
    {
        var root = Path.Combine(contentRoot, "App_Data") + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        string Resolve(string name)
        {
            var relative = configuration[$"DatabasePaths:{name}"];
            if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
                throw new InvalidOperationException($"DatabasePaths:{name} must be a relative path.");

            var path = Path.GetFullPath(relative, contentRoot);
            if (!path.StartsWith(root, comparison) || !path.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"DatabasePaths:{name} must be a .db file under App_Data.");
            return path;
        }

        GameSystem = Resolve("GameSystem");
        _cases = CaseCatalog.All.Where(c => c.HasArchive).ToDictionary(c => c.Id, c => Resolve($"Case{c.Id}"));
        if (_cases.Values.Append(GameSystem).Distinct(StringComparer.OrdinalIgnoreCase).Count() != _cases.Count + 1)
            throw new InvalidOperationException("Game and investigation databases must be separate files.");
    }

    public string GameConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = GameSystem,
        ForeignKeys = true
    }.ToString();
}
