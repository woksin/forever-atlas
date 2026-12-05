using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Arc.Commands;
using ForeverAtlas.Diagnostics.Bundle.Recording;
using ForeverAtlas.Diagnostics.Redaction;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Diagnostics.Bundle.Download;

/// <summary>
/// Builds the support bundle. The response body is the exact payload: the screen previews these bytes and saves these bytes.
/// </summary>
[ApiController]
[Route("api/diagnostics/bundle")]
public class DiagnosticsBundleController(DiagnosticsSnapshot snapshot, TimeProvider clock, ICommandPipeline commands) : ControllerBase
{
    static readonly JsonSerializerOptions _indented = new() { WriteIndented = true };

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!LocalRequest.IsDirectLoopback(HttpContext)) return NotFound();
        var (checks, terms) = await snapshot.BuildWithTerms(cancellationToken);
        var bundle = new JsonObject
        {
            ["redactionRulesetVersion"] = DiagnosticsRedaction.RulesetVersion,
            ["generatedAt"] = clock.GetUtcNow(),
            ["health"] = checks,
            ["recentErrors"] = "omitted: the app has no structured error source"
        };
        var payload = DiagnosticsRedaction.RedactSerialized(bundle.ToJsonString(_indented), terms, _indented);
        var bytes = Encoding.UTF8.GetBytes(payload);
        var result = await commands.Execute(new RecordDiagnosticsBundle(bytes.Length, DiagnosticsRedaction.RulesetVersion),
            HttpContext.RequestServices, cancellationToken);
        if (!result.IsSuccess) return StatusCode(StatusCodes.Status503ServiceUnavailable);

        Response.Headers["X-Redaction-Ruleset-Version"] = DiagnosticsRedaction.RulesetVersion;
        return File(bytes, "application/json", "forever-atlas-support-bundle.json");
    }
}
