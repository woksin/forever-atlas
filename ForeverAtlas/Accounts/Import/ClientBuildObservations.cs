using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Client-reported details at the time a character was observed, not inferred identity context.
/// </summary>
public record ExportedClientBuild(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    string? Version,
    string? Build,
    string? Date,
    int? TocVersion,
    string? Realm,
    bool? HardcoreActive,
    string? NormalizedRealm = null,
    string? Portal = null,
    int? ProjectId = null,
    bool? SeasonActive = null,
    int? ActiveSeasonId = null);

[EventType("client-build-observed")]
public record ClientBuildObserved(ImportBatchId ImportBatchId, ExportedClientBuild Snapshot);
