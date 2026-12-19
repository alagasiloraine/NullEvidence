using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Models.Game;
using NullEvidence.Models.Queries;
using NullEvidence.Services.Query;

namespace NullEvidence.Services;

public sealed class QueryExecutionService(GameDbContext db, CaseQueryReader reader, EvidenceService evidence,
    StoryEventService story, CaseScope scope, ILogger<QueryExecutionService> logger)
{
    // Limit simultaneous queries across the local player's investigations.
    private static readonly SemaphoreSlim Slot = new(1, 1);

    public async Task<QueryResult?> ExecuteAsync(Guid id, string sql, CancellationToken aborted)
    {
        if (!await Slot.WaitAsync(0, aborted)) return QueryResult.Failure("Another query is still running.");
        try
        {
            var save = await db.Investigations.SingleOrDefaultAsync(i => i.Id == id &&
                i.PlayerId == GameService.LocalPlayerId && i.CaseId == scope.Id &&
                i.Status == InvestigationStatus.Active, aborted);
            if (save is null) return null;

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(aborted);
            deadline.CancelAfter(TimeSpan.FromSeconds(3));
            var timer = Stopwatch.StartNew();
            QueryResult result;
            try
            {
                result = await Task.Run(() => reader.Execute(sql, deadline.Token), deadline.Token);
            }
            catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
            {
                result = QueryResult.Failure("Query stopped after 3 seconds. Narrow your search.");
            }
            catch (SqliteException ex)
            {
                logger.LogWarning(ex, "Case database unavailable");
                result = QueryResult.Failure("The case archive is temporarily unavailable.");
            }
            result = result with { DurationMs = timer.ElapsedMilliseconds };
            await using var transaction = await db.Database.BeginTransactionAsync(aborted);
            // Another tab may have closed this investigation while SQLite was running.
            if (!await db.Investigations.AnyAsync(i => i.Id == id && i.Status == InvestigationStatus.Active, aborted))
                return null;
            save.LastSavedUtc = DateTime.UtcNow;
            db.QueryHistory.Add(new QueryHistory
            {
                InvestigationId = id, SqlText = sql, DurationMs = result.DurationMs,
                RowCount = result.RowCount, Truncated = result.Truncated, Succeeded = result.Error is null
            });
            await evidence.CollectAsync(id, result, aborted);
            await db.SaveChangesAsync(aborted);
            if (result.Discoveries.Count > 0)
            {
                result.Dispatches.AddRange(await story.EvaluateAsync(id, aborted));
                await db.SaveChangesAsync(aborted);
            }
            await transaction.CommitAsync(aborted);
            return result with { Recorded = true };
        }
        finally { Slot.Release(); }
    }
}
