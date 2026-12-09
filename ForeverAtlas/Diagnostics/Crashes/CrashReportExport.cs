using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Crashes;

/// <summary>One export schema for standalone previews and intentionally selected bundle attachments.</summary>
internal static class CrashReportExport
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static string Preview(CrashReportPayload payload) => Redact(payload).ToJsonString(_json);

    public static JsonArray Selected(StoredCrashReport[] reports, IReadOnlyCollection<Guid> ids) => new(reports
        .Where(report => ids.Contains(report.Id))
        .Select(report => Redact(report.Payload))
        .ToArray());

    static JsonNode Redact(CrashReportPayload payload) => DiagnosticsRedaction.Redact(JsonSerializer.SerializeToNode(payload, _json), [])!;
}
