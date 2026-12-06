using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Logging;

/// <summary>Reports process-level failures before the host logger exists or when a failure escapes it.</summary>
internal static class ProcessFailure
{
    internal const int ExitCode = 1;

    internal static void RegisterHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += static (_, args) =>
        {
            Write(args.ExceptionObject as Exception);
            // Returning from a terminating notification lets the runtime print the raw exception.
            if (args.IsTerminating) Environment.Exit(ExitCode);
        };
        TaskScheduler.UnobservedTaskException += static (_, args) =>
        {
            args.SetObserved();
            Write(args.Exception);
        };
    }

    internal static void Write(Exception? error)
    {
        try
        {
            var name = error?.GetType().Name ?? nameof(Exception);
            if (!name.All(static value => char.IsAsciiLetterOrDigit(value) || value is '_' or '`')) name = nameof(Exception);
            Console.Error.WriteLine($"Exception: {name} ({DiagnosticsRedaction.WithholdUntrustedText()})");
        }
        catch (Exception)
        {
            // Reporting is best effort: a failed stderr write must not reach the runtime's exception output.
        }
    }
}
