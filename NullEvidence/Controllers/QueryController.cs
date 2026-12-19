using Microsoft.AspNetCore.Mvc;
using NullEvidence.Services;

namespace NullEvidence.Controllers;

public sealed class QueryController(QueryExecutionService service) : Controller
{
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(131072)]
    public async Task<IActionResult> Execute(Guid id, [FromForm] string? sql, CancellationToken token)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(sql) || sql.Length > 10000 || sql.Contains('\0'))
            return BadRequest();
        var result = await service.ExecuteAsync(id, sql, token);
        if (result is null) return NotFound();
        return Json(result);
    }
}
