using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Sightings.Observing;

public record RareSighting(string Name, string Classification, string Zone, DateTimeOffset At)
{
    internal (string, string, string) Key => (Name, Classification, Zone);

    internal bool IsValid(DateTimeOffset at) => Name is not null && ExportedTalents.IsPlainText(Name, 96) &&
        Zone is not null && ExportedTalents.IsPlainText(Zone, 96) && Classification is "rare" or "rareelite" or "elite" or "worldboss" &&
        At > DateTimeOffset.UnixEpoch && At <= at;
}

public record ExportedRareSightings(int Version, DateTimeOffset ObservedAt, RareSighting[] Rows)
{
    public const int MaximumRows = 64;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid(ObservedAt)) && Rows.DistinctBy(row => row.Key).Count() == Rows.Length;

    internal ExportedRareSightings Merge(ExportedRareSightings? prior) => prior is null ? this : new(1,
        ObservedAt > prior.ObservedAt ? ObservedAt : prior.ObservedAt,
        [.. Rows.Concat(prior.Rows).OrderByDescending(row => row.At).DistinctBy(row => row.Key).Take(MaximumRows)]);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("rare-sightings-observed")]
public record RareSightingsObserved(ImportBatchId ImportBatchId, ExportedRareSightings Evidence);

[ReadModel]
public record CharacterRareSighting(CharacterId CharacterId, CharacterName CharacterName, RareSighting Sighting)
{
    public static ISubject<IEnumerable<CharacterRareSighting>> RareSightingsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.Observe(workspaceId, rm)
            .Select(rows => rows.SelectMany(character => (character.RareSightings?.Rows ?? [])
                .Select(sighting => new CharacterRareSighting(character.Id, character.Name, sighting)))
                .OrderByDescending(row => row.Sighting.At).AsEnumerable()).AsLiveQuery();
}
