using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

public record ExportedQuests(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<int>? Completed,
    IEnumerable<int>? Active);

public record ExportedReputation(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedFaction>? Factions);

public record ExportedAttunements(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAttunement>? Attunements);

/// <summary>
/// A faction as observed. Value and Max are the progress inside the current standing; null when the addon could not read them.
/// </summary>
public record ObservedFaction(int FactionId, ReputationStanding Standing, int? Value, int? Max);

public record ObservedAttunement(string AttunementKey, AttunementState State);
