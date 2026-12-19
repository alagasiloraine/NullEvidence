using Microsoft.AspNetCore.Mvc;
using NullEvidence.Models.Game;
using NullEvidence.Services;

namespace NullEvidence.Controllers;

public sealed class CaseController(CaseService cases) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Difficulty(CancellationToken token) => View(await cases.GetDifficultiesAsync(token));

    [HttpGet]
    public async Task<IActionResult> Index(InvestigationDifficulty? difficulty, CancellationToken token)
    {
        if (!ModelState.IsValid) return NotFound();
        var files = await cases.GetFilesAsync(token);
        if (difficulty is null) return View(files);
        return View(files with
        {
            SelectedDifficulty = difficulty,
            Cases = files.Cases.Where(c => c.Difficulty == difficulty).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Introduction(string id, CancellationToken token)
    {
        if (!await cases.SelectAsync(id, token)) return NotFound();
        return View(await cases.GetIntroductionAsync(token));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(string id, CancellationToken token)
    {
        if (!await cases.StartAsync(id, token)) return NotFound();
        return RedirectToAction("Workstation", "Investigation", new { caseId = id });
    }
}
