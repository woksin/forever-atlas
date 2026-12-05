using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Arc.Commands;
using ForeverAtlas.Diagnostics.Bundle.Recording;
using ForeverAtlas.Diagnostics.Crashes;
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
public class DiagnosticsBundleController(
    DiagnosticsSnapshot snapshot, TimeProvider clock, ICommandPipeline commands, CrashReportStore crashes) : ControllerBase
{
    static readonly JsonSerializerOptions _indented = new() { WriteIndented = true };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken, [FromQuery] Guid[]? crashReport)
    {
        if (!LocalRequest.IsDirectLoopback(HttpContext)) return NotFound();
        if (!LocalRequest.IsSameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
        if (crashReport is { Length: > CrashReportStore.MaxReports }) return BadRequest();
        var (checks, terms) = await snapshot.BuildWithTerms(cancellationToken);
        var bundle = new JsonObject
        {
            ["redactionRulesetVersion"] = DiagnosticsRedaction.RulesetVersion,
            ["generatedAt"] = clock.GetUtcNow(),
            ["health"] = checks,
            ["recentErrors"] = "omitted: no crash reports selected"
        };
        var payload = DiagnosticsRedaction.RedactSerialized(bundle.ToJsonString(_indented), terms, _indented);
        // Attach only explicitly selected, already redacted reports. Do not transform the report fields again.
        if (crashReport is { Length: > 0 })
        {
            JsonArray selected;
            try { selected = CrashReportExport.Selected(crashes.Read().Reports, crashReport); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            var redacted = JsonNode.Parse(payload)!.AsObject();
            redacted["recentErrors"] = selected;
            payload = redacted.ToJsonString(_indented);
        }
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
}
