using System.Text.Json;
using ForeverAtlas.Diagnostics.Crashes.Capture;
using ForeverAtlas.Exporting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ForeverAtlas.Diagnostics.Crashes.Reports;

/// <summary>Settings and local lifecycle of already redacted crash reports.</summary>
[ApiController]
[Route("api/diagnostics/crashes")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(1024)]
[CrashReportBoundary]
public sealed class CrashReportsController(CrashReportStore store) : ControllerBase
{
    [HttpGet]
    [Cratis.Arc.AspNetResult]
    [ExportAudienceAttribute(ExportAudience.Private)]
    public IActionResult Read()
    {
        var (enabled, reports) = store.Read();
        return Ok(new
        {
            enabled,
            reports = reports.Select(report => new
            {
                report.Id,
                report.Payload.Source,
                report.Payload.CapturedAt,
                text = CrashReportExport.Preview(report.Payload)
            })
        });
    }

    [HttpGet("preference")]
    [NotAnExport("Reads only the local crash capture preference.")]
    public IActionResult ReadPreference() => Ok(new CrashReportPreference(store.Enabled));

    [HttpPut("preference")]
    [NotAnExport("Changes the local crash capture preference.")]
    public IActionResult SetPreference(CrashReportPreference preference)
    {
        store.SetEnabled(preference.Enabled);
        return NoContent();
    }

    [HttpPost]
    [NotAnExport("Captures a crash report in local storage.")]
    public IActionResult Capture(BrowserCrash crash)
    {
        store.Capture(capturedAt => CrashReportRedactor.Browser(crash.Source, crash.Category, capturedAt));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [NotAnExport("Deletes a local crash report.")]
    public IActionResult Delete(Guid id)
    {
        store.Delete(id);
        return NoContent();
    }

    [HttpDelete]
    [NotAnExport("Clears local crash reports.")]
    public IActionResult Clear()
    {
        store.Delete();
        return NoContent();
    }
}

public sealed record CrashReportPreference(bool Enabled);
public sealed record BrowserCrash(string? Source, string? Category);

/// <summary>Apply Host and browser CSRF checks before MVC interprets a report body.</summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class CrashReportBoundaryAttribute : Attribute, IResourceFilter, IExceptionFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";
        if (!LocalRequest.IsDirectLoopback(http)) context.Result = new NotFoundResult();
        else if (!LocalRequest.IsSameOrigin(http.Request, requireOrigin: !HttpMethods.IsGet(http.Request.Method)))
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is IOException or UnauthorizedAccessException or JsonException)
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
    }
}
