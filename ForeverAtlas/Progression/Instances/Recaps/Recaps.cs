using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Instances.Recaps;

public record ExportedInstanceRecaps(int Version, DateTimeOffset ObservedAt, InstanceRecap[] Rows)
{
    public const int MaximumRows = 32;
    public const int MaximumLoot = 32;
    public const int MaximumEncounters = 24;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch &&
        Rows is { Length: > 0 and <= MaximumRows } && Rows.All(row => row is not null && row.IsValid(ObservedAt)) &&
        Rows.DistinctBy(row => row.Id, StringComparer.Ordinal).Count() == Rows.Length;

    internal ExportedInstanceRecaps Merge(ExportedInstanceRecaps? prior) => prior is null ? this : new(1,
        ObservedAt > prior.ObservedAt ? ObservedAt : prior.ObservedAt,
        [.. prior.Rows.Concat(Rows).GroupBy(row => row.Id, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(row => row.ExitedAt.HasValue).First())
            .OrderByDescending(row => row.EnteredAt).ThenBy(row => row.Id, StringComparer.Ordinal).Take(MaximumRows)]);
}

public record InstanceRecap(string Id, string? Name, DateTimeOffset EnteredAt, DateTimeOffset? ExitedAt,
    long? GoldCopper, RunLootReceipt[] Loot, RunEncounterObservation[] Encounters)
{
    internal bool IsValid(DateTimeOffset at) => Id is not null && ExportedTalents.IsPlainText(Id, 128) &&
        (Name is null || ExportedTalents.IsPlainText(Name, 96)) && EnteredAt > DateTimeOffset.UnixEpoch && EnteredAt <= at &&
        (ExitedAt is null || ExitedAt >= EnteredAt && ExitedAt <= at) &&
        GoldCopper is null or (> 0 and <= ExportedRepairQuote.MaxClientCopper) &&
        Loot is { Length: <= ExportedInstanceRecaps.MaximumLoot } &&
        Loot.All(item => item is { ItemId: > 0, Quantity: > 0 and <= 1000000 }) && Loot.DistinctBy(item => item.ItemId).Count() == Loot.Length &&
        Encounters is { Length: <= ExportedInstanceRecaps.MaximumEncounters } && Encounters.All(encounter => encounter is not null &&
            encounter.EncounterId > 0 && encounter.Name is not null && ExportedTalents.IsPlainText(encounter.Name, 128) && encounter.Phase is ("start" or "end") &&
            encounter.At >= EnteredAt && encounter.At <= (ExitedAt ?? at)) &&
        (ExitedAt is not null || GoldCopper is null && Loot.Length == 0 && Encounters.Length == 0);
}

public record RunLootReceipt(int ItemId, int Quantity);
public record RunEncounterObservation(int EncounterId, string Name, string Phase, DateTimeOffset At);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("instance-recaps-observed")]
public record InstanceRecapsObserved(ImportBatchId ImportBatchId, ExportedInstanceRecaps Evidence);

[ReadModel]
public record InstanceRecapCard(CharacterId CharacterId, CharacterName CharacterName, InstanceRecap Run,
    int? ObservedDeaths, ExportedRepairQuote? RepairQuote)
{
    public static ISubject<IEnumerable<InstanceRecapCard>> InstanceRecapsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.Observe(workspaceId, rm)
            .CombineLatest(rm.Observe<CharacterDeaths>(row => row.WorkspaceId == workspaceId), Cards).AsLiveQuery();

    static IEnumerable<InstanceRecapCard> Cards(IEnumerable<CharacterDetail> characters, IEnumerable<CharacterDeaths> deaths)
    {
        var byCharacter = deaths.ToDictionary(row => row.Id, row => row.Records);
        return characters.SelectMany(character => (character.InstanceRecaps?.Rows ?? [])
            .Select(run => Card(character, run, byCharacter.GetValueOrDefault(character.Id))))
            .OrderByDescending(card => card.Run.EnteredAt);
    }

    static InstanceRecapCard Card(CharacterDetail character, InstanceRecap run, ObservedDeath[]? deaths)
    {
        // Whole-second timestamps cannot disambiguate events on a transition boundary.
        bool During(DateTimeOffset at) => run.ExitedAt is { } exit && at > run.EnteredAt && at < exit;
        var count = deaths?.Count(death => During(death.At));
        var quote = character.RepairQuote is { } seen && During(seen.ObservedAt) ? seen : null;
        return new(character.Id, character.Name, run, count > 0 ? count : null, quote);
    }
}
