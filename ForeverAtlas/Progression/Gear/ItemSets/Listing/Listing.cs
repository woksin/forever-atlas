using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.ItemSets.Listing;

/// <summary>The latest tooltip for each set, retaining previously confirmed item identities for inventory matching.</summary>
[ReadModel]
public record CharacterItemSets(Guid Id, WorkspaceId WorkspaceId, CharacterId CharacterId, ObservedItemSet[] Readings)
{
    public static CharacterItemSets? Reduce(WorkspaceItemRemoved removed, CharacterItemSets? current) => null;
    public static CharacterItemSets? Reduce(ItemSetsRemovedWithWorkspace removed, CharacterItemSets? current) => null;

    public static CharacterItemSets Reduce(ItemSetProgressObserved observed, CharacterItemSets? current, EventContext context)
    {
        var readings = (current?.Readings ?? []).Concat(observed.Section.Sets);
        return new(Guid.Parse(context.EventSourceId.Value), observed.WorkspaceId, observed.CharacterId, Merge(readings));
    }

    internal static ObservedItemSet[] Merge(IEnumerable<ObservedItemSet> readings) =>
    [
        .. readings.OrderByDescending(reading => reading.ObservedAt)
            .GroupBy(reading => (reading.Name, reading.Total))
            .Take(ExportedItemSetProgress.MaximumSets)
            .Select(MergePieces)
    ];

    public ExportedItemSetProgress ToExport() =>
        new(ExportedItemSetProgress.CurrentVersion, SectionCompleteness.Partial, Readings.Max(set => set.ObservedAt), Readings);

    static ObservedItemSet MergePieces(IEnumerable<ObservedItemSet> readings)
    {
        var latest = readings.First();
        var pieces = readings.Where(reading => reading.Members.SequenceEqual(latest.Members))
            .SelectMany(reading => reading.Pieces).GroupBy(piece => piece.ItemId);
        return latest with { Pieces = [.. pieces.Select(LatestPiece).Take(ObservedItemSet.MaximumMembers)] };
    }

    static ObservedItemSetPiece LatestPiece(IEnumerable<ObservedItemSetPiece> pieces)
    {
        var latest = pieces.First();
        return latest with
        {
            EquippedSlot = pieces.Select(piece => piece.EquippedSlot).FirstOrDefault(slot => slot.HasValue),
            EquipType = pieces.Select(piece => piece.EquipType).FirstOrDefault(type => type is not null)
        };
    }
}

[ReadModel]
public record CharacterItemSetProgress(CharacterId CharacterId, CharacterName Name, bool IsDemo, ItemSetProgressView[] Sets)
{
    public static ISubject<IEnumerable<CharacterItemSetProgress>> ItemSetProgressInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            models.Observe<CharacterItemSets>(sets => sets.WorkspaceId == workspaceId),
            models.Observe<GearTargetList>(list => list.Id == workspaceId),
            Compose).AsLiveQuery();

    static IEnumerable<CharacterItemSetProgress> Compose(IEnumerable<CharacterDetail> roster, IEnumerable<CharacterItemSets> observations, IEnumerable<GearTargetList> lists)
    {
        var characters = roster.ToArray();
        var byCharacter = observations.ToLookup(row => row.CharacterId);
        var targets = lists.SelectMany(list => list.Targets).ToLookup(target => target.CharacterId);
        foreach (var character in LinkedObservations.Active(characters).OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase))
        {
            var sources = LinkedObservations.Members(character.Id, characters);
            var sets = CharacterItemSets.Merge(sources.SelectMany(source => byCharacter[source]).SelectMany(row => row.Readings));
            if (sets.Length == 0) continue;
            var tracked = targets[character.Id].Select(target => target.ItemId).ToHashSet();
            yield return new(character.Id, character.Name, character.IsDemo,
                [.. sets.OrderBy(set => set.Name, StringComparer.Ordinal).Select(set => View(set, character, tracked))]);
        }
    }

    static ItemSetProgressView View(ObservedItemSet set, CharacterDetail character, HashSet<int> tracked)
    {
        var pieces = set.Pieces.Select(piece => Piece(piece, character, tracked)).ToArray();
        var unknown = set.Members.ToList();
        foreach (var piece in pieces) unknown.Remove(piece.Name);
        return new(set.Name, set.Equipped, set.Total, set.ObservedAt, set.Bonuses, pieces, [.. unknown]);
    }

    static ItemSetPieceView Piece(ObservedItemSetPiece piece, CharacterDetail character, HashSet<int> tracked)
    {
        var places = new List<ItemSetPieceLocation>();
        if (character.Equipment is { Completeness: not SectionCompleteness.Unknown } equipment && equipment.Slots.Any(slot => slot.ItemId == piece.ItemId))
            places.Add(new(ItemSetPiecePlace.Equipped, equipment.ObservedAt));
        AddPlace(places, ItemSetPiecePlace.Bags, character.Bags, piece.ItemId);
        AddPlace(places, ItemSetPiecePlace.Bank, character.Bank, piece.ItemId);
        AddPlace(places, ItemSetPiecePlace.Mail, character.Mail, piece.ItemId);
        return new(piece.ItemId, piece.Name, [.. places], tracked.Contains(piece.ItemId), TargetSlot(piece));
    }

    static void AddPlace(List<ItemSetPieceLocation> locations, ItemSetPiecePlace place, InventorySection? section, int itemId)
    {
        if (section is not { Completeness: not SectionCompleteness.Unknown, Items: { } items }) return;
        if (items.Any(item => item.ItemId == itemId && item.Quantity > 0))
            locations.Add(new(place, section.ObservedAt));
    }

    static int? TargetSlot(ObservedItemSetPiece piece) =>
        piece.EquippedSlot ?? (GearSlots.For(piece.EquipType ?? string.Empty) is [var slot] ? slot : null);
}

public record ItemSetProgressView(string Name, int Equipped, int Total, DateTimeOffset ObservedAt, string[] Bonuses, ItemSetPieceView[] Pieces, string[] UnknownMembers);

public record ItemSetPieceView(int ItemId, string Name, ItemSetPieceLocation[] Locations, bool IsTarget, int? TargetSlot);

public record ItemSetPieceLocation(ItemSetPiecePlace Place, DateTimeOffset? ObservedAt);

public enum ItemSetPiecePlace
{
    Equipped,
    Bags,
    Bank,
    Mail
}
