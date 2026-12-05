using System.Reactive.Linq;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workshop.Crafting.VendorSightings;

public record RecipeVendorItem(int ItemId, string? Name, long PriceCopper, int? Stock, bool HasExtendedCost)
{
    internal bool IsValid() => ItemId > 0 && (Name is null || RecipeVendorSnapshot.IsPlain(Name, 192)) &&
        PriceCopper is >= 0 and <= int.MaxValue && Stock is null or >= 0;
}

public record RecipeVendorSnapshot(string Vendor, string Zone, DateTimeOffset At, RecipeVendorItem[] Items)
{
    internal (string, string) Key => (Vendor, Zone);

    internal bool IsValid(DateTimeOffset observedAt) => IsPlain(Vendor, 128) && IsPlain(Zone, 128) &&
        At > DateTimeOffset.UnixEpoch && At <= observedAt && Items is { Length: <= ExportedRecipeVendorSightings.MaximumItems } &&
        Items.All(item => item is not null && item.IsValid()) && Items.DistinctBy(item => item.ItemId).Count() == Items.Length;

    internal static bool IsPlain(string? text, int limit) => !string.IsNullOrWhiteSpace(text) && text.Length <= limit &&
        !text.Any(character => char.IsControl(character) || character == '|');
}

public record ExportedRecipeVendorSightings(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    RecipeVendorSnapshot[] Vendors)
{
    public const int CurrentVersion = 1;
    public const int MaximumVendors = 16;
    public const int MaximumItems = 128;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Vendors is { Length: > 0 and <= MaximumVendors } &&
        Vendors.All(vendor => vendor is not null && vendor.IsValid(ObservedAt)) && Vendors.DistinctBy(vendor => vendor.Key).Count() == Vendors.Length;
}

[EventType("recipe-vendor-sightings-observed")]
public record RecipeVendorSightingsObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedRecipeVendorSightings Evidence);

[ReadModel]
public record CharacterRecipeVendorSightings(CharacterId Id, WorkspaceId WorkspaceId, ExportedRecipeVendorSightings Evidence)
{
    public static CharacterRecipeVendorSightings Reduce(RecipeVendorSightingsObserved observed, CharacterRecipeVendorSightings? current, EventContext context)
    {
        var incoming = observed.Evidence;
        if (current is null) return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, incoming);

        var previous = current.Evidence;
        var (latest, older) = incoming.ObservedAt >= previous.ObservedAt ? (incoming, previous) : (previous, incoming);
        var vendors = latest.Vendors.Concat(older.Vendors).OrderByDescending(vendor => vendor.At)
            .ThenBy(vendor => vendor.Vendor, StringComparer.Ordinal).ThenBy(vendor => vendor.Zone, StringComparer.Ordinal)
            .DistinctBy(vendor => vendor.Key).Take(ExportedRecipeVendorSightings.MaximumVendors);
        return current with { Evidence = latest with { Vendors = [.. vendors] } };
    }

    public static CharacterRecipeVendorSightings? Reduce(WorkspaceItemRemoved removed, CharacterRecipeVendorSightings? current) => null;
}

[ReadModel]
public record RecipeVendorListing(CharacterId CharacterId, string CharacterName, bool IsDemo, string Vendor, string Zone, DateTimeOffset At, RecipeVendorItem Item)
{
    public static ISubject<IEnumerable<RecipeVendorListing>> RecipeVendorsInWorkspace(WorkspaceId workspaceId, IReadModels models) => models
        .Observe<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspaceId)
        .CombineLatest(models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null), Listings)
        .AsLiveQuery();

    static IEnumerable<RecipeVendorListing> Listings(IEnumerable<CharacterRecipeVendorSightings> sightings, IEnumerable<CharacterDetail> characters) =>
        sightings.Join(characters, row => row.Id, character => character.Id, (row, character) => (row.Evidence.Vendors, Character: character))
            .SelectMany(row => row.Vendors.SelectMany(vendor => vendor.Items.Select(item =>
                new RecipeVendorListing(row.Character.Id, row.Character.Name.Value, row.Character.IsDemo, vendor.Vendor, vendor.Zone, vendor.At, item))))
            .OrderByDescending(row => row.At).ThenBy(row => row.Item.Name, StringComparer.Ordinal).ThenBy(row => row.Item.ItemId);
}
