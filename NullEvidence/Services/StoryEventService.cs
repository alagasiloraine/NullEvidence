using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;

namespace NullEvidence.Services;

public sealed record Dispatch(string Id, string Sender, string Subject, string Body, DateTime TriggeredUtc, bool Read)
{
    public string JournalEntry => $"Dispatch {Id} \u00b7 {Sender} \u2014 {Subject}: {Body}";
}

public sealed class StoryEventService(GameDbContext db, CaseScope scope)
{
    private IQueryable<Investigation> Active => db.Investigations.Where(i => i.PlayerId == GameService.LocalPlayerId &&
        i.CaseId == scope.Id && i.Status == InvestigationStatus.Active);

    private static Dispatch Present(StoryRule rule, StoryEventProgress progress) =>
        new(rule.Id, rule.Sender, rule.Subject, rule.Body, progress.TriggeredUtc, progress.ReadUtc.HasValue);

    public async Task<List<Dispatch>> HistoryAsync(Guid id, CancellationToken token)
    {
        var rows = await db.StoryEventProgress.AsNoTracking().Where(e => e.InvestigationId == id)
            .OrderByDescending(e => e.TriggeredUtc).ToListAsync(token);
        return rows.Join(scope.Content.Events, e => e.EventId, rule => rule.Id, (e, rule) => Present(rule, e)).ToList();
    }

    // The caller owns the transaction so evidence, dispatches and journal entries commit together.
    public async Task<List<Dispatch>> EvaluateAsync(Guid id, CancellationToken token)
    {
        var sent = await db.StoryEventProgress.Where(e => e.InvestigationId == id).Select(e => e.EventId).ToListAsync(token);
        var clues = await db.DiscoveredEvidence.Where(e => e.InvestigationId == id).Select(e => e.EvidenceId).ToListAsync(token);
        var goals = await db.ObjectiveProgress.Where(o => o.InvestigationId == id && o.CompletedUtc != null)
            .Select(o => o.ObjectiveId).ToListAsync(token);
        var reviewed = await db.SuspectAnalyses.Where(s => s.InvestigationId == id).Select(s => s.SuspectId).ToListAsync(token);
        var attempted = await db.AccusationAttempts.AnyAsync(a => a.InvestigationId == id, token);
        List<Dispatch> messages = [];
        foreach (var rule in scope.Content.Events)
        {
            if (sent.Contains(rule.Id) || clues.Count < rule.MinimumClues ||
                (rule.Evidence != null && !rule.Evidence.All(clues.Contains)) ||
                (rule.Objective != null && !goals.Contains(rule.Objective)) ||
                (rule.Suspect != null && !reviewed.Contains(rule.Suspect)) ||
                (rule.Attempted && !attempted)) continue;

            var progress = new StoryEventProgress { InvestigationId = id, EventId = rule.Id };
            var message = Present(rule, progress);
            db.StoryEventProgress.Add(progress);
            db.JournalEntries.Add(new JournalEntry { InvestigationId = id, Body = message.JournalEntry });
            messages.Add(message);
        }
        return messages;
    }

    public async Task<List<Dispatch>?> SyncAsync(Guid id, string? suspect, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var save = await Active.SingleOrDefaultAsync(i => i.Id == id, token);
        if (save is null) return null;
        if (suspect != null)
        {
            if (!scope.Content.Events.Any(rule => rule.Suspect == suspect)) return null;
            if (!await db.SuspectAnalyses.AnyAsync(s => s.InvestigationId == id && s.SuspectId == suspect, token))
            {
                db.SuspectAnalyses.Add(new SuspectAnalysis { InvestigationId = id, SuspectId = suspect });
                await db.SaveChangesAsync(token);
            }
        }
        var messages = await EvaluateAsync(id, token);
        if (messages.Count > 0)
        {
            save.LastSavedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(token);
        }
        await transaction.CommitAsync(token);
        return messages;
    }

    public async Task<bool> ReadAsync(Guid id, string eventId, CancellationToken token)
    {
        var message = await db.StoryEventProgress.SingleOrDefaultAsync(e => e.InvestigationId == id &&
            e.EventId == eventId && Active.Any(i => i.Id == e.InvestigationId), token);
        if (message is null) return false;
        message.ReadUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(token);
        return true;
    }
}
