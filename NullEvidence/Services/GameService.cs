using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.ViewModels;

namespace NullEvidence.Services;

public sealed class GameService(GameDbContext db, CaseProgressionService progression)
{
    internal const int LocalPlayerId = 1;

    public async Task<MainMenuViewModel> GetMenuAsync(CancellationToken token)
    {
        var progress = await progression.GetAsync(token);
        var playable = CaseCatalog.All.Where(progress.CanPlay).Select(c => c.Id).ToArray();
        var activeCase = await db.Investigations.AsNoTracking()
            .Where(i => i.PlayerId == LocalPlayerId && i.Status == InvestigationStatus.Active && playable.Contains(i.CaseId))
            .OrderByDescending(i => i.LastSavedUtc)
            .Select(i => i.CaseId).FirstOrDefaultAsync(token);
        var displayNumber = CaseCatalog.DisplayNumberFor(activeCase);
        return new(activeCase, displayNumber, await GetSettingsAsync(token));
    }

    private SettingsViewModel? preferences;

    public async Task<SettingsViewModel> GetSettingsAsync(CancellationToken token)
    {
        if (preferences != null) return preferences;
        var player = await db.Players.AsNoTracking().Include(p => p.Settings)
            .SingleOrDefaultAsync(p => p.Id == LocalPlayerId, token);
        var settings = player?.Settings ?? new PlayerSettings();
        return preferences = new SettingsViewModel
        {
            DisplayName = player?.DisplayName ?? "Detective", Accent = settings.Accent,
            ReducedMotion = settings.ReducedMotion, EditorFontSize = settings.EditorFontSize,
            HideLineNumbers = settings.HideLineNumbers, DisableWrap = settings.DisableWrap,
            AmbientRain = settings.AmbientRain, SoundEffects = settings.SoundEffects, Volume = settings.Volume
        };
    }

    public async Task SaveSettingsAsync(SettingsViewModel input, CancellationToken token)
    {
        var player = await db.Players.Include(p => p.Settings)
            .SingleOrDefaultAsync(p => p.Id == LocalPlayerId, token);
        if (player is null)
        {
            player = new Player { Id = LocalPlayerId, DisplayName = "Detective" };
            db.Players.Add(player);
        }
        player.Settings ??= new PlayerSettings();
        player.DisplayName = input.DisplayName.Trim();
        player.Settings.Accent = input.Accent;
        player.Settings.AmbientRain = input.AmbientRain;
        player.Settings.SoundEffects = input.SoundEffects;
        player.Settings.Volume = input.Volume;
        player.Settings.HideLineNumbers = input.HideLineNumbers;
        player.Settings.DisableWrap = input.DisableWrap;
        player.Settings.ReducedMotion = input.ReducedMotion;
        player.Settings.EditorFontSize = input.EditorFontSize;
        await db.SaveChangesAsync(token);
        preferences = null;
    }
}
