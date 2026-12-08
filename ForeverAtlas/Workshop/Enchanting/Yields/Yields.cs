using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Enchanting.Yields;

public record DisenchantMaterial(int ItemId, int Quantity);

public record DisenchantReceipt(string Id, int ItemId, DateTimeOffset At, DisenchantMaterial[] Materials)
{
    internal bool IsValid(DateTimeOffset observationTime) => Id is not null && ExportedTalents.IsPlainText(Id, 128) && ItemId > 0 &&
        At > DateTimeOffset.UnixEpoch && At <= observationTime &&
        Materials is { Length: > 0 and <= ExportedDisenchantYields.MaximumMaterials } &&
        Materials.All(material => material is { ItemId: > 0, Quantity: > 0 and <= 1000000 }) &&
        Materials.DistinctBy(material => material.ItemId).Count() == Materials.Length;
}

public record ExportedDisenchantYields(int Version, DateTimeOffset ObservedAt, DisenchantReceipt[] Rows)
{
    public const int MaximumRows = 64;
    public const int MaximumMaterials = 16;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid(ObservedAt)) && Rows.DistinctBy(row => row.Id, StringComparer.Ordinal).Count() == Rows.Length;

    internal ExportedDisenchantYields Merge(ExportedDisenchantYields? prior) => prior is null ? this : new(1,
        ObservedAt > prior.ObservedAt ? ObservedAt : prior.ObservedAt,
        [.. prior.Rows.Concat(Rows).DistinctBy(row => row.Id, StringComparer.Ordinal)
            .OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal).Take(MaximumRows)]);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("disenchant-yields-observed")]
public record DisenchantYieldsObserved(ImportBatchId ImportBatchId, ExportedDisenchantYields Evidence);

[ReadModel]
public record ObservedDisenchantYield(CharacterId CharacterId, CharacterName CharacterName, ItemKey ItemId, int Observations, DateTimeOffset LastObservedAt,
    DisenchantMaterial[] Materials)
{
    public static ISubject<IEnumerable<ObservedDisenchantYield>> DisenchantYieldsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && row.DisenchantYields != null)
            .Select(characters => characters.SelectMany(ForCharacter).OrderByDescending(row => row.LastObservedAt).AsEnumerable()).AsLiveQuery();

    static IEnumerable<ObservedDisenchantYield> ForCharacter(CharacterDetail character) => (character.DisenchantYields?.Rows ?? [])
        .GroupBy(receipt => receipt.ItemId).Select(item => new ObservedDisenchantYield(character.Id, character.Name,
            item.Key, item.Count(), item.Max(receipt => receipt.At),
            [.. item.SelectMany(receipt => receipt.Materials).GroupBy(material => material.ItemId)
                .OrderBy(material => material.Key).Select(material => new DisenchantMaterial(material.Key, material.Sum(row => row.Quantity)))]));
}
