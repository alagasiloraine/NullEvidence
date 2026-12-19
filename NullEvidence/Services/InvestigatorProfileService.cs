using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class InvestigatorProfileService(GameDbContext db, GameService game)
{
    internal static InvestigationScore Score(int clues, int possible, int attempts)
    {
        var coverage = possible == 0 ? 0 : Math.Min(20, 20 * clues / possible);
        var accuracy = attempts == 0 ? 0 : Math.Max(0, 20 - 5 * (attempts - 1));
        return new(coverage, accuracy);
    }

    public async Task<ProfileViewModel> LoadAsync(CancellationToken token)
    {
        const int playerId = GameService.LocalPlayerId;
        var name = await db.Players.Where(p => p.Id == playerId).Select(p => p.DisplayName)
            .SingleOrDefaultAsync(token) ?? "Detective";
        var cases = CaseCatalog.All.Where(c => c.Content != null).ToDictionary(c => c.Id);
        var runs = await db.Investigations.Where(i => i.PlayerId == playerId)
            .OrderByDescending(i => i.CompletedUtc).ThenByDescending(i => i.LastSavedUtc)
            .Select(i => new
            {
                i.CaseId, i.Status, i.CompletedUtc,
                Clues = db.DiscoveredEvidence.Count(e => e.InvestigationId == i.Id),
                Queries = db.QueryHistory.Count(q => q.InvestigationId == i.Id),
                Attempts = db.AccusationAttempts.Count(a => a.InvestigationId == i.Id),
                VerdictId = db.AccusationAttempts.Where(a => a.InvestigationId == i.Id && a.VerdictCode == "Solved")
                    .Select(a => (Guid?)a.Id).FirstOrDefault()
            }).ToListAsync(token);

        var completed = runs.Where(r => r.Status == InvestigationStatus.Completed && cases.ContainsKey(r.CaseId))
            .Select(r =>
            {
                var file = cases[r.CaseId];
                var score = Score(r.Clues, file.Content!.Evidence.Length, r.Attempts);
                return new CompletedRun(file.Id, file.DisplayNumber, file.Title, r.CompletedUtc, r.VerdictId, score, false);
            }).ToList();
        var best = completed.GroupBy(r => r.CaseId).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Score.Total)!);
        var history = completed.Select(r => r with { PersonalBest = ReferenceEquals(r, best[r.CaseId]) }).ToList();
        var xp = best.Values.Sum(r => r.Score.Total);
        var ranks = DifficultyCatalog.All.OrderBy(d => d.DisplayOrder).ToArray();
        var index = Math.Min(xp / InvestigationScore.SolvedPoints, ranks.Length - 1);
        var next = ranks.ElementAtOrDefault(index + 1);
        var coverage = runs.Where(r => cases.ContainsKey(r.CaseId))
            .Select(r => (r.Clues, Total: cases[r.CaseId].Content!.Evidence.Length))
            .Where(r => r.Total > 0).Select(r => 100 * r.Clues / r.Total).DefaultIfEmpty().Max();
        var levels = best.Keys.Select(id => cases[id].Difficulty).Distinct().Count();
        var masterXp = Array.FindIndex(ranks, d => d.Level == InvestigationDifficulty.Hard) * InvestigationScore.SolvedPoints;
        Achievement[] achievements =
        [
            new("First Case Solved", "Close your first investigation.", Math.Min(best.Count, 1), 1),
            new("Evidence Collector", "Find 100% of the clues in a single investigation.", coverage, 100),
            new("Perfect Deduction", "Earn 100 points in one investigation.", completed.Select(r => r.Score.Total).DefaultIfEmpty().Max(), 100),
            new("Master Detective", $"Reach {masterXp} career XP.", Math.Min(xp, masterXp), masterXp),
            new("Across the Ranks", "Solve a case at each difficulty.", levels, ranks.Length),
            new("Second Look", "Solve the same case twice.", Math.Min(completed.GroupBy(r => r.CaseId).Select(g => g.Count()).DefaultIfEmpty().Max(), 2), 2)
        ];
        return new(name, ranks[index].DetectiveRank, xp, next?.DetectiveRank,
            next == null ? null : (index + 1) * InvestigationScore.SolvedPoints, best.Count,
            runs.Count(r => r.Status == InvestigationStatus.Active), runs.Sum(r => r.Clues), runs.Sum(r => r.Queries),
            runs.Sum(r => r.Attempts), runs.Count(r => r.VerdictId.HasValue), history, achievements,
            (await game.GetSettingsAsync(token)).ReducedMotion);
    }
}
