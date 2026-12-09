using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// One event per observed section, like inventory. Quest ids are the game's own ids.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-state-observed")]
public record QuestStateObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<int> CompletedQuestIds,
    IEnumerable<int> ActiveQuestIds,
    string? Source = null,
    ObservedQuestName[]? ActiveNames = null,
    DateTimeOffset? ActiveObservedAt = null,
    DateTimeOffset? CompletedObservedAt = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reputation-observed")]
public record ReputationObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedFaction> Factions,
    IEnumerable<ObservedFactionStanding>? Standings = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("talents-observed")]
public record TalentsObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedTalentTab[] Tabs,
    int? UnspentPoints);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("attunement-state-observed")]
public record AttunementStateObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAttunement> Attunements);
