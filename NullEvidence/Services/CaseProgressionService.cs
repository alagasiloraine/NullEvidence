using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;

namespace NullEvidence.Services;

internal sealed record CaseProgress(IReadOnlySet<string> Active, IReadOnlySet<string> Completed,
    IReadOnlySet<string> Unlocked)
{
    internal bool CanPlay(CaseDefinition definition) => definition.Content != null &&
        (definition.Requires == null || Completed.Contains(definition.Requires) ||
         Active.Contains(definition.Id) || Completed.Contains(definition.Id) || Unlocked.Contains(definition.Id));
}

public sealed class CaseProgressionService(GameDbContext db)
{
    private CaseProgress? progress;

    internal async Task<CaseProgress> GetAsync(CancellationToken token)
    {
        if (progress != null) return progress;
        var saves = await db.Investigations.Where(i => i.PlayerId == GameService.LocalPlayerId)
            .Select(i => new { i.CaseId, i.Status }).Distinct().ToListAsync(token);
        var unlocked = await db.PlayerCaseUnlocks.Where(u => u.PlayerId == GameService.LocalPlayerId)
            .Select(u => u.CaseId).ToListAsync(token);
        return progress = new(
            saves.Where(i => i.Status == InvestigationStatus.Active).Select(i => i.CaseId).ToHashSet(),
            saves.Where(i => i.Status == InvestigationStatus.Completed).Select(i => i.CaseId).ToHashSet(),
            unlocked.ToHashSet());
    }

    // The verdict transaction owns SaveChanges and commit.
    internal async Task GrantAfterCompletionAsync(Investigation save, CancellationToken token)
    {
        if (save.Status != InvestigationStatus.Completed || save.PlayerId != GameService.LocalPlayerId) return;
        var current = await GetAsync(token);
        foreach (var next in CaseCatalog.All.Where(c => c.Requires == save.CaseId && c.Content != null))
        {
            if (current.Unlocked.Contains(next.Id)) continue;
            db.PlayerCaseUnlocks.Add(new PlayerCaseUnlock
            {
                PlayerId = save.PlayerId, CaseId = next.Id, UnlockSource = "Progression"
            });
        }
        progress = null;
    }
}
