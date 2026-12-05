using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

public record ExportedQuests(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<int>? Completed,
    IEnumerable<int>? Active,
    ObservedQuestName[]? ActiveNames = null,
    DateTimeOffset? ActiveObservedAt = null,
    DateTimeOffset? CompletedObservedAt = null);

public record ObservedQuestName(int QuestId, string? Name);

public record ExportedReputation(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedFaction>? Factions,
    IEnumerable<ObservedFactionStanding>? Standings = null);

public record ExportedAttunements(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAttunement>? Attunements);

/// <summary>
/// A faction as observed. Value and Max are the progress inside the current standing; null when the addon could not read them.
/// </summary>
public record ObservedFaction(int FactionId, ReputationStanding Standing, int? Value, int? Max);

/// <summary>
/// One visible reputation row, with raw bar coordinates and no inferred faction identity.
/// </summary>
public record ObservedFactionStanding(string? Name, int? StandingId, int? BarMin, int? BarMax, int? BarValue, bool? IsHeader, int? FactionId);

public record ObservedAttunement(string AttunementKey, AttunementState State);
