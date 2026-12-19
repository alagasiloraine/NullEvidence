using Microsoft.EntityFrameworkCore;
using NullEvidence.Models.Game;
using NullEvidence.Services;

namespace NullEvidence.Data;

public sealed class GameDatabaseInitializer(GameDbContext db, DatabasePaths paths)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(paths.GameSystem)!);
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToHashSet();
        var legacy = applied.Count > 0 && !applied.Contains("20261215052050_AddCaseUnlocks");
        await db.Database.MigrateAsync(cancellationToken);

        // Older installations could open Moderate before a player profile was created.
        if (!legacy && CaseCatalog.BeginnerReleased) return;
        const int playerId = GameService.LocalPlayerId;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.PlayerCaseUnlocks.AnyAsync(u => u.PlayerId == playerId && u.CaseId == CaseCatalog.First, cancellationToken))
        {
            if (!await db.Players.AnyAsync(p => p.Id == playerId, cancellationToken))
                db.Players.Add(new Player { Id = playerId, DisplayName = "Detective" });
            db.PlayerCaseUnlocks.Add(new PlayerCaseUnlock
            {
                PlayerId = playerId, CaseId = CaseCatalog.First, UnlockSource = "Legacy"
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
