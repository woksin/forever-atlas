using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Sessions.ImportingAddon;

public sealed record AddonFarmSessionReport(
    string SourceSessionKey,
    CharacterId? CharacterId,
    string CharacterName,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    long ActiveSeconds,
    long? PurseDeltaCopper,
    long? ManualCostCopper,
    IReadOnlyList<LoggedLoot> Loot,
    string? Note,
    IReadOnlyList<string> ObservationNotes,
    FarmSessionSource Source = FarmSessionSource.AddonTelemetry)
{
    public ObservedCoinMovement? CoinMovement { get; init; }
    public FarmLootCapture? LootCapture { get; init; }

    internal FarmSessionId IdIn(WorkspaceId workspaceId) => FarmSessionId.For(workspaceId, Source, SourceSessionKey);

    internal bool HasCharacterIn(WorkspaceContents workspace) => CharacterId is { } character && workspace.CharacterIds.Contains(character.Value);

    internal LoggedFarmSession ToLoggedSession() => new(
        CharacterId,
        null,
        StartedAt,
        EndedAt,
        (long)(EndedAt - StartedAt).TotalSeconds - ActiveSeconds,
        null, // Neither source reports reliable gross raw gold.
        Loot,
        ManualCostCopper is long cost && cost > 0 ? [new(FarmCostCategory.Other, cost, "Addon manual cost")] : [],
        string.Join(" ", ObservationNotes.Append(Note).Where(line => !string.IsNullOrWhiteSpace(line))));
}
