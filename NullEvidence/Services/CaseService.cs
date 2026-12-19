using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class CaseService(GameDbContext db, GameService game, CaseScope scope, CaseProgressionService progression)
{
    private IQueryable<Investigation> Saves => db.Investigations.Where(i =>
        i.PlayerId == GameService.LocalPlayerId && i.CaseId == scope.Id);

    public async Task<CaseSelectionViewModel> GetFilesAsync(CancellationToken token)
    {
        var progress = await progression.GetAsync(token);
        var cards = CaseCatalog.All.OrderBy(c => c.DisplayNumber, StringComparer.Ordinal)
            .Select(c => new CaseCard(c.Id, c.DisplayNumber, c.Title, c.Summary, c.Difficulty,
                progress.CanPlay(c), progress.Active.Contains(c.Id),
                progress.Completed.Contains(c.Id), CaseCatalog.DisplayNumberFor(c.Requires), c.Content != null,
                c.Content?.Preview == true)).ToList();
        return new(cards, (await game.GetSettingsAsync(token)).ReducedMotion, DifficultyCatalog.All);
    }

    public async Task<DifficultySelectionViewModel> GetDifficultiesAsync(CancellationToken token)
    {
        var files = await GetFilesAsync(token);
        var cases = files.Cases.ToLookup(c => c.Difficulty);
        var levels = DifficultyCatalog.All.OrderBy(d => d.DisplayOrder).Select(d =>
        {
            var group = cases[d.Level];
            return new DifficultyCard(d, group.Count(), group.Count(c => c.Available), group.Count(c => c.Completed));
        }).ToList();
        return new(levels, files.ReducedMotion);
    }

    public async Task<bool> SelectAsync(string id, CancellationToken token)
    {
        var definition = CaseCatalog.All.SingleOrDefault(c => c.Id == id);
        if (definition == null || !(await progression.GetAsync(token)).CanPlay(definition)) return false;
        scope.Definition = definition;
        return true;
    }

    public async Task<CaseIntroductionViewModel> GetIntroductionAsync(CancellationToken token) =>
        scope.Content.Briefing((await GetFilesAsync(token)).Cases.Single(c => c.Id == scope.Id), await game.GetSettingsAsync(token));

    internal static CaseIntroductionViewModel FirstBriefing(CaseCard card, SettingsViewModel settings) => new(
        card, settings,
        [
            new("EMP001", "Adrian Cruz", "IT", "Adrian built the inventory project now facing closure over missing equipment. He and Sophia both lost a deposit. He says they started the final count together and he stayed in the inventory room until midnight. He wanted to know what the board had said about his team."),
            new("EMP002", "Marcus Reyes", "Security", "After ten years on nights, Marcus is applying for the day supervisor post. A second paperwork complaint could cost him the promotion. He says he was at the west desk with Sophia when the last dispatch went out. He remembers signing a late collection slip for Daniel."),
            new("EMP003", "Elena Torres", "Finance", "Elena found a discrepancy in the supplier accounts just as her own travel reimbursement came under review. Victor wanted an urgent claim approved. She says she sent the board its copy with Daniel as witness and left before 23:30."),
            new("EMP004", "Victor Santos", "Operations", "Victor negotiated the berth contracts that kept Dispatch open last winter. Elena now disputes one of his claims. He says he was alone closing the dispatch book and his last delivery was a sealed envelope for Finance, not a digital file."),
            new("EMP005", "Sophia Lim", "IT", "Sophia took over the loan register after two tablets disappeared. Her probation review is tomorrow. She says she left Adrian counting equipment and went to the west lobby to ask Marcus about an overdue unit. She admits adding a note to the register."),
            new("EMP006", "Daniel Ramos", "Administration", "Daniel keeps the night book and is contesting several rejected overtime claims. He says he stayed in Records waiting for Marcus to confirm a cancellation. He insists he cancelled the courier before the night shift began and kept the original papers.")
        ],
        ["Establish when the dossier left the archive.", "Compare the recorded identity with device custody and shift records.",
         "Explain the contradictory entries and find independent support for a motive."],
        "15 October 2026 / Meridian Intelligence, North Annex",
        "At 23:47 the archive recorded a classified file opening. By midnight, a copy of the Northstar dossier had left Meridian. No release was scheduled.",
        "Northstar is an internal inquiry into supplier payments. Its findings were due before the board at 08:00. Six employees were still on site that evening.",
        "The night register lists the dossier as returned at 23:40. A second entry, in different ink, reads ‘still out.’ The digital receipt identifies an account, not the person at the desk.",
        "Establish the transfer, who held the device, how the record changed, and a motive.");

    public async Task<bool> StartAsync(string id, CancellationToken token)
    {
        if (!await SelectAsync(id, token)) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (!await Saves.AnyAsync(i => i.Status == InvestigationStatus.Active, token))
        {
            if (!await db.Players.AnyAsync(p => p.Id == GameService.LocalPlayerId, token))
                db.Players.Add(new Player { Id = GameService.LocalPlayerId, DisplayName = "Detective" });
            db.Investigations.Add(new Investigation { PlayerId = GameService.LocalPlayerId, CaseId = id,
                Status = InvestigationStatus.Active });
            await db.SaveChangesAsync(token);
        }
        await transaction.CommitAsync(token);
        return true;
    }
}
