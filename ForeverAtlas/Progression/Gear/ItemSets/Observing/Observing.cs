using System.Text;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.ItemSets.Observing;

public record ObservedItemSetPiece([property: JsonRequired] int ItemId, string Name, int? EquippedSlot, string? EquipType)
{
    internal bool IsValid() => ItemId > 0 && ObservedItemSet.IsPlain(Name, 128) &&
        (EquippedSlot is null or >= 1 and <= 19) && (EquipType is null || ObservedItemSet.IsPlain(EquipType, 64));
}

/// <summary>A set header and its lines from the client, plus the items whose tooltips were actually read.</summary>
public record ObservedItemSet(string Name, [property: JsonRequired] int Equipped, int Total, DateTimeOffset ObservedAt, string[] Members, string[] Bonuses, ObservedItemSetPiece[] Pieces)
{
    internal const int MaximumMembers = 20;
    internal const int MaximumBonuses = 12;

    internal bool IsValid(DateTimeOffset sectionAt) => ObservedAt > DateTimeOffset.UnixEpoch && ObservedAt <= sectionAt && IsPlain(Name, 128) && Total is > 0 and <= MaximumMembers && Equipped >= 0 && Equipped <= Total &&
        Members is not null && Members.Length == Total && Members.All(member => IsPlain(member, 128)) &&
        Bonuses is { Length: <= MaximumBonuses } && Bonuses.All(bonus => IsPlain(bonus, 512)) &&
        Pieces is { Length: > 0 and <= MaximumMembers } && Pieces.All(piece => piece is not null && piece.IsValid() && Members.Contains(piece.Name)) &&
        Pieces.DistinctBy(piece => piece.ItemId).Count() == Pieces.Length;

    internal static bool IsPlain(string? text, int maximumBytes) => !string.IsNullOrWhiteSpace(text) &&
        Encoding.UTF8.GetByteCount(text) <= maximumBytes && !text.Any(character => char.IsControl(character) || character == '|');
}

public record ExportedItemSetProgress(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ObservedItemSet[] Sets)
{
    public const int CurrentVersion = 1;
    public const int MaximumSets = 16;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Sets is { Length: > 0 and <= MaximumSets } &&
        Sets.All(set => set is not null && set.IsValid(ObservedAt)) && Sets.DistinctBy(set => (set.Name, set.Total)).Count() == Sets.Length;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("item-set-progress-observed")]
public record ItemSetProgressObserved(WorkspaceId WorkspaceId, CharacterId CharacterId, ImportBatchId ImportBatchId, ExportedItemSetProgress Section)
{
    internal static EventSourceId Stream(WorkspaceId workspaceId, CharacterId characterId) =>
        new(ObservationIdentifier.For("item-set-progress", workspaceId, characterId.Value.ToString("N")).ToString());
}
