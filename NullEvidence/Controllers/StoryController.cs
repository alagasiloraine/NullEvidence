using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;

namespace NullEvidence.Controllers;

[ValidateAntiForgeryToken]
public sealed class StoryController(StoryEventService story) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Sync(Guid id, string? suspect, CancellationToken token)
    {
        var messages = await story.SyncAsync(id, suspect, token);
        if (messages is null) return NotFound();
        return Json(messages);
    }

    [HttpPost]
    public async Task<IActionResult> Read(Guid id, string eventId, CancellationToken token)
    {
        if (!await story.ReadAsync(id, eventId, token)) return NotFound();
        return NoContent();
    }
}
