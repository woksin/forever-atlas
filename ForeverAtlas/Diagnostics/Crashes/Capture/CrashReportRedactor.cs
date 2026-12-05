using System.Diagnostics;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Crashes.Capture;

/// <summary>
/// Builds reports from allowlisted facts rather than trying to find every name or credential in arbitrary text.
/// </summary>
public static class CrashReportRedactor
{
    const int MaxFrames = 8;

    /// <summary>Captures a fixed exception category and first-party code locations, without exception or request data.</summary>
    public static CrashReportPayload Server(Exception error, DateTimeOffset capturedAt) =>
        new(capturedAt, "server", ServerCategory(error), ApplicationFrames(error));

    /// <summary>Accepts only known capture sources and emits a fixed browser category, never client text or URLs.</summary>
    public static CrashReportPayload? Browser(string? source, string? category, DateTimeOffset capturedAt) => source switch
    {
        "react" => new(capturedAt, "react", BrowserCategory(category), []),
        "window-error" => new(capturedAt, "window-error", BrowserCategory(category), []),
        "unhandled-rejection" => new(capturedAt, "unhandled-rejection", BrowserCategory(category), []),
        _ => null
    };

    static string[] ApplicationFrames(Exception error)
    {
        var trace = new StackTrace(error, fNeedFileInfo: false);
        var frames = new List<string>();
        for (var index = 0; index < trace.FrameCount && frames.Count < MaxFrames; index++)
        {
            var method = trace.GetFrame(index)?.GetMethod();
            var type = method?.DeclaringType;
            if (method is not null && type is not null && type.Assembly == typeof(CrashReportRedactor).Assembly)
            {
                // Name (not FullName) omits constructed generic arguments. No frame is rendered with ToString().
                frames.Add(DiagnosticsRedaction.RedactText($"{type.Namespace}.{type.Name}.{method.Name}", []));
            }
        }
        return frames.ToArray();
    }

    static string ServerCategory(Exception error) => error switch
    {
        OperationCanceledException => "OperationCanceledException",
        TimeoutException => "TimeoutException",
        UnauthorizedAccessException => "UnauthorizedAccessException",
        IOException => "IOException",
        InvalidOperationException => "InvalidOperationException",
        ArgumentException => "ArgumentException",
        _ => "Exception"
    };

    static string BrowserCategory(string? category) => category switch
    {
        "TypeError" => "TypeError",
        "RangeError" => "RangeError",
        "ReferenceError" => "ReferenceError",
        "SyntaxError" => "SyntaxError",
        "URIError" => "URIError",
        "EvalError" => "EvalError",
        "AggregateError" => "AggregateError",
        _ => "Error"
    };
}
