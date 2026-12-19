using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;
using NullEvidence.ViewModels;

namespace NullEvidence.Controllers;

public sealed class AccusationController(AccusationService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var model = await service.FormAsync(token);
        if (model is null) return RedirectToAction("Index", "Case");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([FromForm] AccusationInput input, CancellationToken token)
    {
        if (ModelState.IsValid && Request.Form[nameof(input.SuspectId)].Count == 1)
        {
            var id = await service.SubmitAsync(input, token);
            if (id.HasValue) return RedirectToAction(nameof(Verdict), new { id = id.Value });
        }
        ModelState.AddModelError(string.Empty, "Select one suspect and distinct clues from this active investigation.");
        var model = await service.FormAsync(token);
        if (model is null || model.Id != input.InvestigationId) return NotFound();
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return View("Index", model with { Selection = input });
    }

    [HttpGet]
    public async Task<IActionResult> Verdict(Guid? id, CancellationToken token)
    {
        if (!ModelState.IsValid) return NotFound();
        var model = await service.VerdictAsync(id, token);
        if (model is null) return NotFound();
        return View(model);
    }
}
