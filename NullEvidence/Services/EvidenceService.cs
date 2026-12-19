using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.Models.Queries;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class EvidenceService(GameDbContext db, CaseConnectionFactory factory, CaseScope scope)
{
    private static async Task<Dictionary<string, string?>> FactsAsync(SqliteConnection connection, EvidenceRule rule, CancellationToken token)
    {
        // Only server-defined identifiers enter this lookup. Each supported table has an INTEGER PRIMARY KEY.
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM [{rule.Table}] WHERE rowid = $key";
        command.Parameters.AddWithValue("$key", rule.Key);
        await using var reader = await command.ExecuteReaderAsync(token);
        if (!await reader.ReadAsync(token)) return [];
        return rule.Fields.Prepend(reader.GetName(0)).ToDictionary(field => field, field =>
        {
            var index = reader.GetOrdinal(field);
            return reader.IsDBNull(index) ? null : reader.GetString(index);
        });
    }

    private static bool Matches(QueryResult result, EvidenceRule rule, Dictionary<string, string?> facts)
    {
        if (facts.Count == 0) return false;
        var checks = facts.Select(f => (Index: Array.IndexOf(result.Origins, new ColumnOrigin(rule.Table, f.Key)), f.Value)).ToArray();
        return checks.All(c => c.Index >= 0) && result.Rows.Any(row => checks.All(c => row[c.Index] == c.Value));
    }

    public async Task CollectAsync(Guid id, QueryResult result, CancellationToken token)
    {
        if (result.Error != null || result.Rows.Count == 0) return;
        var known = (await db.DiscoveredEvidence.Where(e => e.InvestigationId == id)
            .Select(e => e.EvidenceId).ToListAsync(token)).ToHashSet();
        await using var connection = factory.CreateConnection();
        foreach (var rule in scope.Content.Evidence)
        {
            if (known.Contains(rule.Id) || !result.Origins.Any(o => o.Table == rule.Table)) continue;
            if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync(token);
            var facts = await FactsAsync(connection, rule, token);
            if (!Matches(result, rule, facts)) continue;
            known.Add(rule.Id);
            db.DiscoveredEvidence.Add(new() { InvestigationId = id, EvidenceId = rule.Id });
            var note = $"{rule.Id} \u00b7 {rule.Title} \u2014 {rule.Table} #{rule.Key}";
            db.JournalEntries.Add(new() { InvestigationId = id, Body = note });
            result.Discoveries.Add(new(rule.Id, rule.Title, note));
        }
        if (result.Discoveries.Count == 0) return;
        var progress = await db.ObjectiveProgress.Where(o => o.InvestigationId == id).ToListAsync(token);
        foreach (var goal in scope.Content.Achieved(known))
        {
            var entry = progress.SingleOrDefault(o => o.ObjectiveId == goal);
            if (entry?.CompletedUtc != null) continue;
            if (entry is null)
            {
                entry = new ObjectiveProgress { InvestigationId = id, ObjectiveId = goal };
                db.ObjectiveProgress.Add(entry);
            }
            entry.CompletedUtc = DateTime.UtcNow;
            result.CompletedObjectives.Add(goal);
        }
    }

    public async Task<List<Discovery>> ListAsync(Guid id, CancellationToken token)
    {
        var keys = await db.DiscoveredEvidence.Where(e => e.InvestigationId == id)
            .OrderByDescending(e => e.DiscoveredUtc).Select(e => e.EvidenceId).ToListAsync(token);
        return keys.Join(scope.Content.Evidence, key => key, r => r.Id, (_, r) => new Discovery(r.Id, r.Title)).ToList();
    }

    public async Task<EvidenceBoardViewModel> BoardAsync(WorkstationViewModel save, CancellationToken token)
    {
        var times = await db.DiscoveredEvidence.Where(e => e.InvestigationId == save.Id)
            .ToDictionaryAsync(e => e.EvidenceId, e => e.DiscoveredUtc, token);
        var unlocked = scope.Content.Evidence.Where(r => times.ContainsKey(r.Id)).OrderByDescending(r => times[r.Id]).ToList();
        List<EvidenceCard> cards = [];
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(token);
        foreach (var rule in unlocked)
        {
            var facts = await FactsAsync(connection, rule, token);
            var suspects = save.Briefing.Suspects.Where(s => rule.Suspects.Contains(s.Id)).Select(s => s.Name).ToArray();
            var related = unlocked.Where(r => r.Id != rule.Id && (r.Thread == rule.Thread || r.Suspects.Intersect(rule.Suspects).Any()))
                .Select(r => new Discovery(r.Id, r.Title)).ToList();
            cards.Add(new(rule.Id, rule.Title, rule.Category, $"{rule.Table} #{rule.Key}", times[rule.Id], facts, suspects, related));
        }
        return new(scope.Id, scope.Definition.DisplayNumber, save.Briefing.Settings.ReducedMotion, cards, save.Notes, !scope.Content.Preview);
    }
}
