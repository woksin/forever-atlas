using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Diagnostics.Redaction;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Diagnostics.Bundle.Download;

/// <summary>
/// Builds the support bundle. The response body is the exact payload: the screen previews these bytes and saves these bytes.
/// </summary>
[ApiController]
[Route("api/diagnostics/bundle")]
public class DiagnosticsBundleController(DiagnosticsSnapshot snapshot, TimeProvider clock) : ControllerBase
{
    static readonly JsonSerializerOptions _indented = new() { WriteIndented = true };

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!LocalRequest.IsLoopback(HttpContext)) return NotFound();
        var bundle = new JsonObject
        {
            ["redactionRulesetVersion"] = DiagnosticsRedaction.RulesetVersion,
            ["generatedAt"] = clock.GetUtcNow(),
            ["health"] = await snapshot.Build(cancellationToken),
            ["recentErrors"] = "omitted: the app has no structured error source"
        };
        Response.Headers["X-Redaction-Ruleset-Version"] = DiagnosticsRedaction.RulesetVersion;
        return File(Encoding.UTF8.GetBytes(bundle.ToJsonString(_indented)), "application/json", "forever-atlas-support-bundle.json");
    }
}
