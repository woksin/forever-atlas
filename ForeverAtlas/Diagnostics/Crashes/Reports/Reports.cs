using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Exceptions;
using Cratis.Arc.Queries.ModelBound;
using ForeverAtlas.Diagnostics.Crashes.Capture;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ForeverAtlas.Diagnostics.Crashes.Reports;

/// <summary>Local crash capture preference and already redacted report previews.</summary>
[ReadModel]
[LocalOperation(LocalAccess.PrivateRead)]
public record CrashReports(bool Enabled, IEnumerable<CrashReportPreview> Reports)
{
    [NotAnExport("Lists redacted in-app previews; downloading a report or bundle is separate.")]
    public static CrashReports Local(CrashReportStore store) => CrashReportAvailability.Read(() =>
    {
        var (enabled, reports) = store.Read();
        return new CrashReports(enabled, reports.Select(report => new CrashReportPreview(
            report.Id, report.Payload.Source, report.Payload.CapturedAt, CrashReportExport.Preview(report.Payload))).ToArray());
    });
}

public record CrashReportPreview(Guid Id, string Source, DateTimeOffset CapturedAt, string Text);

public record CrashReportId(Guid Value) : ConceptAs<Guid>(Value);

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record SetCrashReporting(bool Enabled)
{
    public void Handle(CrashReportStore store) => CrashReportAvailability.Write(() => store.SetEnabled(Enabled));
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record DeleteCrashReport(CrashReportId Id)
{
    public void Handle(CrashReportStore store) => CrashReportAvailability.Write(() => store.Delete(Id?.Value ?? Guid.Empty));
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ClearCrashReports
{
    public void Handle(CrashReportStore store) => CrashReportAvailability.Write(() => store.Delete());
}

/// <summary>Captures browser crashes even when the Arc component tree is not functioning.</summary>
[ApiController]
[Route("api/diagnostics/crashes")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(1024)]
[CrashReportBoundary]
public sealed class CrashReportsController(CrashReportStore store) : ControllerBase
{
    [HttpPost]
    [NotAnExport("Captures a crash report in local storage.")]
    public IActionResult Capture(BrowserCrash crash)
    {
        store.Capture(capturedAt => CrashReportRedactor.Browser(crash.Source, crash.Category, capturedAt));
        return NoContent();
    }
}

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
        if (CrashReportAvailability.IsStorageFailure(context.Exception))
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
    }
}

internal static class CrashReportAvailability
{
    internal static bool IsStorageFailure(Exception exception) => exception is IOException or UnauthorizedAccessException or JsonException;

    internal static T Read<T>(Func<T> read)
    {
        try { return read(); }
        catch (Exception exception) when (IsStorageFailure(exception)) { throw new CrashReportStoreUnavailable(); }
    }

    internal static void Write(Action write)
    {
        try { write(); }
        catch (Exception exception) when (IsStorageFailure(exception)) { throw new CrashReportStoreUnavailable(); }
    }
}

internal sealed class CrashReportStoreUnavailable() : Exception("The local crash report store is unavailable.");

/// <summary>Preserves the local store's unavailable response without disclosing filesystem or JSON details.</summary>
public sealed class CrashReportStoreResponses : IExceptionResponseMapper
{
    public bool TryMap(Exception exception, [NotNullWhen(true)] out ExceptionResponse? response)
    {
        response = exception is CrashReportStoreUnavailable
            ? new ExceptionResponse(HttpStatusCode.ServiceUnavailable, "crash_report_store_unavailable")
            : null;
        return response is not null;
    }
}
