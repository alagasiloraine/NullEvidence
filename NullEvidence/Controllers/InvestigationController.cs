using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;

namespace NullEvidence.Controllers;

public sealed class InvestigationController(InvestigationService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Workstation(CancellationToken token)
    {
        var model = await service.LoadAsync(token);
        if (model is null) return RedirectToAction("Index", "Case");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(Guid id, string? body, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(body) || body.Length > 2000) return BadRequest();
        if (!await service.AddNoteAsync(id, body, token)) return NotFound();
        return NoContent();
    }
}
