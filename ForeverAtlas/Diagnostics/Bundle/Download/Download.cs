using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Cratis.Arc.Commands;
using ForeverAtlas.Diagnostics.Bundle.Recording;
using ForeverAtlas.Diagnostics.Crashes;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Exporting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Diagnostics.Bundle.Download;

/// <summary>
/// Builds a ZIP for local preview and download. If recording fails, the archive is still returned and marked
/// unrecorded, because the bundle is most needed when Chronicle is unhealthy.
/// </summary>
[ApiController]
[Route("api/diagnostics/bundle")]
[ExportAudienceAttribute(ExportAudience.Shareable)]
public class DiagnosticsBundleController(ICommandPipeline commands, CrashReportStore crashes) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken, [FromQuery] Guid[]? crashReport)
    {
        // The app-wide boundary already requires the local transport, origin and CSRF credential.
        if (!LocalRequest.IsSameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
        if (crashReport is { Length: > CrashReportStore.MaxReports }) return BadRequest();

        var files = await HttpContext.RequestServices.GetRequiredService<BundleContents>().Read(cancellationToken);
        // Attach only explicitly selected, already redacted reports.
        if (crashReport is { Length: > 0 })
        {
            try
            {
                var selected = CrashReportExport.Selected(crashes.Read().Reports, crashReport);
                if (selected.Count > 0) files["crash-reports.json"] = selected.ToJsonString();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        }

        var payload = await Zip(files, cancellationToken);
        var recorded = await Record(payload.Length, cancellationToken);
        Response.Headers["X-Support-Bundle-Files"] = string.Join(',', files.Keys);
        Response.Headers["X-Redaction-Ruleset-Version"] = DiagnosticsRedaction.RulesetVersion;
        Response.Headers["X-Diagnostics-Recorded"] = recorded ? "true" : "false";
        return File(payload, "application/zip", "forever-atlas-support-bundle.zip");
    }

    async Task<bool> Record(int size, CancellationToken cancellationToken)
    {
        try
        {
            var result = await commands.Execute(new RecordDiagnosticsBundle(size, DiagnosticsRedaction.RulesetVersion),
                HttpContext.RequestServices, cancellationToken);
            return result.IsSuccess;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return false;
        }
    }

    static async Task<byte[]> Zip(Dictionary<string, string> files, CancellationToken cancellationToken)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in files)
            {
                using var entry = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
                await entry.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
            }
        }
        return output.ToArray();
    }
}
