using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class AccusationService(GameDbContext db, CaseService cases, EvidenceService evidence,
    StoryEventService story, CaseScope scope, CaseProgressionService progression)
{
    private const string Solved = "Solved", Incomplete = "Incomplete", Unsupported = "Unsupported";
    private sealed record ProofGroup(string[][] Alternatives);
    private sealed record Solution(string CaseId, string CulpritId, ProofGroup[] ProofGroups, string Motive,
        string Method, string TimelineDate, Dictionary<string, string> TimelineLocal, string[] Misdirection,
        string? ClosingMessage = null);
    private Solution LoadSolution()
    {
        using var stream = typeof(AccusationService).Assembly.GetManifestResourceStream(
            $"NullEvidence.GameContent.Cases.Case{scope.Id}.Solution.json")
            ?? throw new InvalidOperationException("Missing case resolution.");
        var solution = JsonSerializer.Deserialize<Solution>(stream, JsonSerializerOptions.Web);
        var sources = scope.Content.Evidence.Select(r => $"{r.Table}:{r.Key}").ToHashSet();
        if (solution?.CaseId != scope.Id || solution.ProofGroups.Length == 0 ||
            solution.ProofGroups.Any(g => g.Alternatives.Length == 0 ||
                g.Alternatives.Any(a => a.Length == 0 || !a.All(sources.Contains))))
            throw new InvalidOperationException("Case proof definitions do not match the evidence catalog.");
        return solution;
    }

    private IQueryable<Investigation> Saves => db.Investigations.Where(i =>
        i.PlayerId == GameService.LocalPlayerId && i.CaseId == scope.Id);

    private static AttemptSummary Summary(AccusationAttempt attempt, CaseIntroductionViewModel briefing) =>
        new(attempt.Id, attempt.SubmittedUtc, briefing.Suspects.Single(s => s.Id == attempt.SuspectId).Name,
            attempt.VerdictCode switch
            {
                Solved => "Case closed",
                Incomplete => "Insufficient evidence",
                _ => "Accusation not sustained"
            });

    public async Task<AccusationViewModel?> FormAsync(CancellationToken token)
    {
        var save = await Saves.AsNoTracking().Where(i => i.Status == InvestigationStatus.Active)
            .OrderByDescending(i => i.LastSavedUtc).FirstOrDefaultAsync(token);
        if (save is null) return null;
        var briefing = await cases.GetIntroductionAsync(token);
        var attempts = await db.AccusationAttempts.AsNoTracking().Where(a => a.InvestigationId == save.Id)
            .OrderByDescending(a => a.SubmittedUtc).ToListAsync(token);
        return new(save.Id, briefing, await evidence.ListAsync(save.Id, token),
            attempts.Select(a => Summary(a, briefing)).ToList());
    }

    public async Task<Guid?> SubmitAsync(AccusationInput input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var save = await Saves.SingleOrDefaultAsync(i => i.Id == input.InvestigationId &&
            i.Status == InvestigationStatus.Active, token);
        if (save is null || input.EvidenceIds.Length == 0) return null;
        var briefing = await cases.GetIntroductionAsync(token);
        var suspect = briefing.Suspects.SingleOrDefault(s => s.Id == input.SuspectId);
        if (suspect is null) return null;

        var selected = input.EvidenceIds.ToHashSet(StringComparer.Ordinal);
        var owned = await evidence.ListAsync(save.Id, token);
        if (selected.Count != input.EvidenceIds.Length || !selected.IsSubsetOf(owned.Select(e => e.Id))) return null;
        var sources = scope.Content.Evidence.Where(r => selected.Contains(r.Id)).Select(r => $"{r.Table}:{r.Key}").ToHashSet();
        var solution = LoadSolution();
        var sufficient = solution.ProofGroups.All(g => g.Alternatives.Any(a => a.All(sources.Contains)));
        var code = !sufficient ? Incomplete : suspect.Id == solution.CulpritId ? Solved : Unsupported;
        var attempt = new AccusationAttempt { InvestigationId = save.Id, SuspectId = suspect.Id, VerdictCode = code };
        db.AccusationAttempts.Add(attempt);
        foreach (var key in selected)
            db.AccusationEvidence.Add(new() { InvestigationId = save.Id, AttemptId = attempt.Id, EvidenceId = key });
        save.LastSavedUtc = attempt.SubmittedUtc;
        if (code == Solved)
        {
            save.Status = InvestigationStatus.Completed;
            save.CompletedUtc = attempt.SubmittedUtc;
            await progression.GrantAfterCompletionAsync(save, token);
        }
        await db.SaveChangesAsync(token);
        if (code != Solved)
        {
            await story.EvaluateAsync(save.Id, token);
            await db.SaveChangesAsync(token);
        }
        await transaction.CommitAsync(token);
        return attempt.Id;
    }

    public async Task<VerdictViewModel?> VerdictAsync(Guid? id, CancellationToken token)
    {
        var attempts = from record in db.AccusationAttempts
                       join save in Saves on record.InvestigationId equals save.Id
                       select new { Attempt = record, save.Status };
        var row = await (id.HasValue ? attempts.Where(x => x.Attempt.Id == id.Value)
            : attempts.Where(x => x.Status == InvestigationStatus.Completed && x.Attempt.VerdictCode == Solved))
            .OrderByDescending(x => x.Attempt.SubmittedUtc).FirstOrDefaultAsync(token);
        if (row is null) return null;
        var attempt = row.Attempt;
        var briefing = await cases.GetIntroductionAsync(token);
        var submitted = await db.AccusationEvidence.Where(e => e.InvestigationId == attempt.InvestigationId && e.AttemptId == attempt.Id)
            .Select(e => e.EvidenceId).ToListAsync(token);
        var cards = await evidence.ListAsync(attempt.InvestigationId, token);
        Reconstruction? resolution = null;
        InvestigationScore? score = null;
        if (attempt.VerdictCode == Solved && row.Status == InvestigationStatus.Completed)
        {
            var attemptsCount = await db.AccusationAttempts.CountAsync(a => a.InvestigationId == attempt.InvestigationId, token);
            score = InvestigatorProfileService.Score(cards.Count, scope.Content.Evidence.Length, attemptsCount);
            var solution = LoadSolution();
            resolution = new(solution.Motive, solution.Method, solution.TimelineDate, solution.TimelineLocal,
                solution.Misdirection, solution.ClosingMessage);
        }
        var feedback = attempt.VerdictCode switch
        {
            Solved => "Your reconstruction has been accepted. The record has been corrected.",
            Incomplete => $"The file is incomplete. {briefing.ProofPrompt}",
            _ => "The submitted records do not support this accusation. Compare the named suspect with the independent observations."
        };
        return new(scope.Id, scope.Definition.DisplayNumber, Summary(attempt, briefing), feedback, cards.Where(e => submitted.Contains(e.Id)).ToList(),
            briefing.Settings.ReducedMotion, row.Status == InvestigationStatus.Active, resolution, score);
    }
}
