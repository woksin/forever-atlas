using System.Text.Json;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Connector;

/// <summary>Boundary for Connector status and guidance, not for explicitly requested private data exports.</summary>
internal static class ConnectorLog
{
    internal static void Write(string message) => Console.WriteLine(DiagnosticsRedaction.RedactText(message, []));

    internal static void Error(string message) => Console.Error.WriteLine(DiagnosticsRedaction.RedactText(message, []));

    internal static void Report(object report) => Console.WriteLine(
        DiagnosticsRedaction.Redact(JsonSerializer.SerializeToNode(report, ConnectorSettings.Json), [])!.ToJsonString(ConnectorSettings.Json));
}
