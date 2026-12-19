using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class InvestigationService(GameDbContext db, CaseConnectionFactory factory, CaseService cases,
    EvidenceService evidence, StoryEventService story, CaseScope scope)
{
    private IQueryable<Investigation> Active => db.Investigations.Where(i =>
        i.PlayerId == GameService.LocalPlayerId && i.CaseId == scope.Id && i.Status == InvestigationStatus.Active);

    public async Task<WorkstationViewModel?> LoadAsync(CancellationToken token)
    {
        var save = await Active.AsNoTracking().OrderByDescending(i => i.LastSavedUtc).FirstOrDefaultAsync(token);
        if (save is null) return null;
        var briefing = await cases.GetIntroductionAsync(token);
        var notes = await db.JournalEntries.Where(n => n.InvestigationId == save.Id)
            .OrderByDescending(n => n.CreatedUtc).Select(n => n.Body).ToListAsync(token);
        var history = await db.QueryHistory.Where(q => q.InvestigationId == save.Id)
            .OrderByDescending(q => q.ExecutedUtc).Take(50).Select(q => q.SqlText).ToListAsync(token);
        var completed = await db.ObjectiveProgress.Where(o => o.InvestigationId == save.Id && o.CompletedUtc != null)
            .Select(o => o.ObjectiveId).ToListAsync(token);
        var goals = scope.Content.Objectives.Zip(briefing.Objectives, (id, text) => new Goal(id, text, completed.Contains(id))).ToList();
        var reviewed = await db.SuspectAnalyses.Where(s => s.InvestigationId == save.Id)
            .Select(s => s.SuspectId).ToListAsync(token);
        return new(save.Id, save.StartedUtc, briefing, await SchemaAsync(token), notes, history,
            await evidence.ListAsync(save.Id, token), goals, await story.HistoryAsync(save.Id, token), reviewed);
    }

    private async Task<Dictionary<string, List<SchemaColumn>>> SchemaAsync(CancellationToken token)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.name, c.name, c.type, c.pk, c."notnull"
            FROM sqlite_schema AS t CROSS JOIN pragma_table_info(t.name) AS c
            WHERE t.type = 'table' AND t.name NOT GLOB 'sqlite_*'
            ORDER BY t.name, c.cid
            """;
        var tables = new Dictionary<string, List<SchemaColumn>>();
        await using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token))
        {
            var name = reader.GetString(0);
            if (!scope.Content.Tables.Contains(name)) continue;
            if (!tables.TryGetValue(name, out var columns)) tables[name] = columns = [];
            var primaryKey = reader.GetInt32(3) > 0;
            // STRICT primary keys cannot store NULL even if pragma_table_info reports notnull = 0.
            columns.Add(new(reader.GetString(1), reader.GetString(2), primaryKey, primaryKey || reader.GetBoolean(4)));
        }
        return tables;
    }

    public async Task<bool> AddNoteAsync(Guid id, string body, CancellationToken token)
    {
        var save = await Active.SingleOrDefaultAsync(i => i.Id == id, token);
        if (save is null) return false;
        save.LastSavedUtc = DateTime.UtcNow;
        db.JournalEntries.Add(new JournalEntry { InvestigationId = id, Body = body.Trim() });
        await db.SaveChangesAsync(token);
        return true;
    }
}
