namespace ForeverAtlas.Diagnostics.Crashes;

/// <summary>The app-scoped export schema. A local list key is deliberately not part of the payload.</summary>
public sealed record CrashReportPayload(DateTimeOffset CapturedAt, string Source, string Category, string[] Frames)
{
    public int SchemaVersion => 1;
}

internal sealed record StoredCrashReport(Guid Id, CrashReportPayload Payload);
