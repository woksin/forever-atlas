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
/// Creation records an event, so it is a POST that must come from this app's own origin: a cross-site page cannot
/// trigger it with an image or link. If recording fails the bundle is still returned and marked unrecorded, because
/// the bundle is most needed when Chronicle is unhealthy.
/// </summary>
[ApiController]
[Route("api/diagnostics/bundle")]
public class DiagnosticsBundleController(DiagnosticsSnapshot snapshot, TimeProvider clock, ICommandPipeline commands) : ControllerBase
{
    static readonly JsonSerializerOptions _indented = new() { WriteIndented = true };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!LocalRequest.IsDirectLoopback(HttpContext)) return NotFound();
        if (!SameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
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
        bool recorded;
        try
        {
            var result = await commands.Execute(new RecordDiagnosticsBundle(bytes.Length, DiagnosticsRedaction.RulesetVersion),
                HttpContext.RequestServices, cancellationToken);
            recorded = result.IsSuccess;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            recorded = false;
        }

        Response.Headers["X-Redaction-Ruleset-Version"] = DiagnosticsRedaction.RulesetVersion;
        Response.Headers["X-Diagnostics-Recorded"] = recorded ? "true" : "false";
        return File(bytes, "application/json", "forever-atlas-support-bundle.json");
    }

    // Browsers always send Origin on a POST; require it to be this app, and reject any cross-site fetch metadata.
    static bool SameOrigin(HttpRequest request)
    {
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site.Length > 0 && site is not ("same-origin" or "none")) return false;
        return string.Equals(request.Headers.Origin.ToString(), $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
    }
}
