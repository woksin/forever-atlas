using System.Reactive.Linq;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Crafting.VendorSightings;

public record RecipeVendorItem(int ItemId, string? Name, long PriceCopper, int? Stock, bool HasExtendedCost)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BundleQuantity { get; init; }

    internal bool IsValid() => ItemId > 0 && (Name is null || RecipeVendorSnapshot.IsPlain(Name, 192)) &&
        PriceCopper is >= 0 and <= int.MaxValue && Stock is null or >= 0 && BundleQuantity is null or > 0;
}

public record MerchantPosition(int MapId, double X, double Y)
{
    internal bool IsValid() => MapId > 0 && X is >= 0 and <= 1 && Y is >= 0 and <= 1 && (X != 0 || Y != 0);
}

public record RecipeVendorSnapshot(string Vendor, string Zone, DateTimeOffset At, RecipeVendorItem[] Items)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MerchantPosition? Position { get; init; }

    internal (string, string) Key => (Vendor, Zone);

    internal bool IsValid(DateTimeOffset observedAt) => IsPlain(Vendor, 128) && IsPlain(Zone, 128) &&
        At > DateTimeOffset.UnixEpoch && At <= observedAt && (Position is null || Position.IsValid()) && Items is { Length: <= ExportedRecipeVendorSightings.MaximumItems } &&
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
    // Ordinary purchase offers have a separate cap so they cannot evict recipe history.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RecipeVendorSnapshot[]? Merchants { get; init; }

    public const int CurrentVersion = 1;
    public const int MaximumVendors = 16;
    public const int MaximumItems = 128;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && ValidVendors(Vendors) && (Merchants is null || ValidVendors(Merchants)) &&
        (Vendors.Length > 0 || Merchants is { Length: > 0 });

    bool ValidVendors(RecipeVendorSnapshot[] rows) => rows is { Length: <= MaximumVendors } &&
        rows.All(vendor => vendor is not null && vendor.IsValid(ObservedAt)) && rows.DistinctBy(vendor => vendor.Key).Count() == rows.Length;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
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
        return current with
        {
            Evidence = latest with
            {
                Vendors = Merge(latest.Vendors, older.Vendors),
                Merchants = latest.Merchants is null && older.Merchants is null ? null : Merge(latest.Merchants ?? [], older.Merchants ?? [])
            }
        };
    }

    static RecipeVendorSnapshot[] Merge(RecipeVendorSnapshot[] latest, RecipeVendorSnapshot[] older) =>
        [.. latest.Concat(older).OrderByDescending(vendor => vendor.At)
            .ThenBy(vendor => vendor.Vendor, StringComparer.Ordinal).ThenBy(vendor => vendor.Zone, StringComparer.Ordinal)
            .DistinctBy(vendor => vendor.Key).Take(ExportedRecipeVendorSightings.MaximumVendors)];

    public static CharacterRecipeVendorSightings? Reduce(WorkspaceItemRemoved removed, CharacterRecipeVendorSightings? current) => null;
    public static CharacterRecipeVendorSightings? Reduce(CharacterRemovedWithWorkspace removed, CharacterRecipeVendorSightings? current) => null;
}

[ReadModel]
public record RecipeVendorListing(CharacterId CharacterId, CharacterName CharacterName, bool IsDemo, string Vendor, PlaceZone Zone, DateTimeOffset At, RecipeVendorItem Item)
{
    public static ISubject<IEnumerable<RecipeVendorListing>> RecipeVendorsInWorkspace(WorkspaceId workspaceId, IReadModels models) => models
        .Observe<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspaceId)
        .CombineLatest(models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null), Listings)
        .AsLiveQuery();

    static IEnumerable<RecipeVendorListing> Listings(IEnumerable<CharacterRecipeVendorSightings> sightings, IEnumerable<CharacterDetail> characters) =>
        sightings.Join(characters, row => row.Id, character => character.Id, (row, character) => (row.Evidence.Vendors, Character: character))
            .SelectMany(row => row.Vendors.SelectMany(vendor => vendor.Items.Select(item =>
                new RecipeVendorListing(row.Character.Id, row.Character.Name, row.Character.IsDemo, vendor.Vendor, vendor.Zone, vendor.At, item))))
            .OrderByDescending(row => row.At).ThenBy(row => row.Item.Name, StringComparer.Ordinal).ThenBy(row => row.Item.ItemId);
}
