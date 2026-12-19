using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;

namespace NullEvidence.Controllers;

public sealed class EvidenceController(InvestigationService investigations, EvidenceService evidence) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var save = await investigations.LoadAsync(token);
        if (save is null) return RedirectToAction("Index", "Case");
        return View(await evidence.BoardAsync(save, token));
    }
}
