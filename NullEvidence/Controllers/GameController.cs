using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;
using NullEvidence.ViewModels;

namespace NullEvidence.Controllers;

public sealed class GameController(GameService game, InvestigatorProfileService profile) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken token) => View(await profile.LoadAsync(token));

    [HttpGet]
    public async Task<IActionResult> Settings([FromRoute] string? id, CancellationToken token)
    {
        ViewData["CaseNumber"] = CaseCatalog.DisplayNumberFor(id);
        return View(await game.GetSettingsAsync(token));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(SettingsViewModel input, [FromRoute] string? id, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            ViewData["CaseNumber"] = CaseCatalog.DisplayNumberFor(id);
            return View(input);
        }

        await game.SaveSettingsAsync(input, token);
        if (id is not null)
            return RedirectToAction("Workstation", "Investigation", new { caseId = id });

        TempData["Notice"] = "Settings saved.";
        return RedirectToAction("Index", "Home");
    }
}
