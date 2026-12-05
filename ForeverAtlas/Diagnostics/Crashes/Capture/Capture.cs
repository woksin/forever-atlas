using System.Text.Json;

namespace ForeverAtlas.Diagnostics.Crashes.Capture;

/// <summary>Observes exceptions that escape request processing. The existing error response and logging are unchanged.</summary>
internal sealed class CrashCaptureMiddleware(RequestDelegate next, CrashReportStore store)
{
    public async Task InvokeAsync(HttpContext http)
    {
        try
        {
            await next(http);
        }
        catch (Exception error) when (error is not OperationCanceledException || !http.RequestAborted.IsCancellationRequested)
        {
            try { store.Capture(capturedAt => CrashReportRedactor.Server(error, capturedAt)); }
            catch (Exception) { /* Best effort: never replace the original exception or log capture input. */ }
            throw;
        }
    }
}

/// <summary>Enforces retention even when Diagnostics stays closed.</summary>
internal sealed class CrashReportRetention(CrashReportStore store, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try { store.Read(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                // A later sweep can retry. Diagnostics also exposes storage failures without logging report content.
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
