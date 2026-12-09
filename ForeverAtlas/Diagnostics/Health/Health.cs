using Cratis.Arc;
using ForeverAtlas.Exporting;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Diagnostics.Health;

/// <summary>
/// The redacted health checks shown on /settings/diagnostics.
/// </summary>
[ApiController]
[Route("api/diagnostics/health")]
[NotAnExport("Redacted health checks for the in-app view; the separate bundle endpoint produces the export.")]
public class DiagnosticsHealthController(DiagnosticsSnapshot snapshot) : ControllerBase
{
    [HttpGet]
    [AspNetResult]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Read(CancellationToken cancellationToken) =>
        LocalRequest.IsDirectLoopback(HttpContext) ? Ok(await snapshot.Build(cancellationToken)) : NotFound();
}
