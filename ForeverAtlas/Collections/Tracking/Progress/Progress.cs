using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Catalog.Coverage;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workshop.Crafting.VendorSightings;

namespace ForeverAtlas.Collections.Tracking.Progress;

[ReadModel]
public record CollectionProgress(
    CharacterId? CharacterId, CharacterName? Character, AccountAlias? AccountAlias, GameRuleset? Ruleset, bool IsDemo,
    CollectionSection[] Sections, ReputationNext[] Reputations, VendorNext[] Vendors)
{
    public CollectibleEvidence[] CollectibleEvidence { get; init; } = [];
    public KnownCollectible[] KnownCollectibles { get; init; } = [];

    public static ISubject<IEnumerable<CollectionProgress>> CollectionProgressInWorkspace(
        WorkspaceId workspaceId, IReadModels models, ICollectibleCatalogProvider catalog)
    {
        var characters = LinkedObservations.Observe(workspaceId, models);
        var recipes = models.Observe<KnownRecipeObservation>(row => row.WorkspaceId == workspaceId);
        var loot = models.Observe<CharacterOwnLoot>(row => row.WorkspaceId == workspaceId);
        var items = models.Observe<ItemInfo>(row => row.WorkspaceId == workspaceId);
        var vendors = RecipeVendorListing.RecipeVendorsInWorkspace(workspaceId, models);
        return models.Observe<WorkspaceContents>(row => row.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() is { IsDeleted: false } workspace
                ? characters.Select(roster =>
                {
                    var ids = roster.Select(character => character.Id).ToArray();
                    return Observable.CombineLatest(models.Observe<ReputationState>(row => ids.Contains(row.Id)), recipes, loot, items, vendors,
                        (reputations, knownRecipes, receipts, itemInfo, listings) => CollectionProgressRows.Build(roster, catalog.ForWorkspace(workspace.IsDemo), workspace.IsDemo,
                            new(reputations, knownRecipes, receipts, itemInfo, listings)));
                }).Switch()
                : Observable.Return(Enumerable.Empty<CollectionProgress>()))
            .Switch().AsLiveQuery();
    }
}

public record CollectibleEvidence(string Kind, int[] Ids, bool IsComplete, DateTimeOffset? ObservedAt);
public record KnownCollectible(string Kind, int Id, string Name);

public record CollectionSection(string Kind, string[] Observed, int? CatalogCount, int? CatalogObservedCount, string[] NotObserved);
public record ReputationNext(string Label, int Remaining);
public record VendorNext(int ItemId, string? Name, string Vendor, string Zone, long PriceCopper, DateTimeOffset ObservedAt);

record CollectionEvidence(IEnumerable<ReputationState> Reputations, IEnumerable<KnownRecipeObservation> Recipes,
    IEnumerable<CharacterOwnLoot> Loot, IEnumerable<ItemInfo> Items, IEnumerable<RecipeVendorListing> Vendors);

static class CollectionProgressRows
{
    internal static IEnumerable<CollectionProgress> Build(IEnumerable<CharacterDetail> roster, IEnumerable<CollectibleSource> catalog,
        bool demo, CollectionEvidence evidence)
    {
        var characters = roster.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ToArray();
        if (characters.Length == 0) yield break;
        var activeCharacters = characters.Select(character => character.Id).ToHashSet();
        var known = evidence.Recipes.Where(recipe => activeCharacters.Contains(recipe.CharacterId)).ToLookup(recipe => recipe.CharacterId);
        var reps = evidence.Reputations.ToDictionary(row => row.Id);
        var receipts = evidence.Loot.ToDictionary(row => row.Id);
        var rareItems = evidence.Items.Select(row => row.Observation).Where(item => item.Quality is >= 3 and <= 5).ToDictionary(item => item.ItemId);
        var listings = evidence.Vendors.ToLookup(vendor => vendor.CharacterId);
        var sources = catalog.Where(entry => entry.Provenance.IsFixture == demo).ToLookup(entry => entry.Kind);
        foreach (var character in characters)
            yield return ForCharacter(character, sources, reps.GetValueOrDefault(character.Id), known[character.Id],
                receipts.GetValueOrDefault(character.Id), rareItems, listings[character.Id], demo);

        yield return new(null, null, null, null, demo, [Observed("recipes", RecipeNames(known.SelectMany(group => group)))], [], [])
        {
            // Only the fixture declares compatible IDs. Live catalogs need an explicit ID mapping.
            KnownCollectibles = demo ? [.. KnownCatalogEntries(sources)] : []
        };
    }

    static CollectionProgress ForCharacter(CharacterDetail character, ILookup<CollectionKind, CollectibleSource> sources,
        ReputationState? rep, IEnumerable<KnownRecipeObservation> recipes, CharacterOwnLoot? loot, IReadOnlyDictionary<int, ItemInfoObservation> rareItems,
        IEnumerable<RecipeVendorListing> vendors, bool demo)
    {
        var sections = new List<CollectionSection>
        {
            CatalogSection("mounts", character.Mounts?.OwnedMountJournalIds ?? [], sources[CollectionKind.Mount]),
            CatalogSection("companions", character.Companions?.Ids ?? [], sources[CollectionKind.Pet]),
            Observed("titles", Numbered(character.Titles?.Ids ?? [])),
            ExaltedReputations(rep, demo),
            Observed("recipes", RecipeNames(recipes)),
            Observed("rareDrops", (loot?.Evidence.Rows ?? []).Select(row => row.ItemId).Distinct()
                .Where(rareItems.ContainsKey).Select(id => ItemLabel(id, rareItems[id].Name))),
        };
        if (character.Toys is { } toys) sections.Insert(2, Observed("toys", Numbered(toys.Ids)));
        return new(character.Id, character.Name, character.AccountAlias, character.Ruleset, demo,
            [.. sections], NearbyReputations(rep, demo), LowCostVendors(vendors))
        {
            CollectibleEvidence = [.. CollectiblesFor(character)]
        };
    }

    static IEnumerable<KnownCollectible> KnownCatalogEntries(ILookup<CollectionKind, CollectibleSource> sources)
    {
        foreach (var row in sources[CollectionKind.Mount].Where(row => row.Provenance.IsFixture))
            yield return new("mounts", row.CollectibleId.Value, row.Name?.Value ?? string.Empty);
        foreach (var row in sources[CollectionKind.Pet].Where(row => row.Provenance.IsFixture))
            yield return new("companions", row.CollectibleId.Value, row.Name?.Value ?? string.Empty);
        foreach (var row in sources[CollectionKind.Appearance].Where(row => row.Provenance.IsFixture))
            yield return new("appearances", row.CollectibleId.Value, row.Name?.Value ?? string.Empty);
    }

    static IEnumerable<CollectibleEvidence> CollectiblesFor(CharacterDetail character)
    {
        if (character.Mounts is { } mounts)
            yield return new("mounts", mounts.OwnedMountJournalIds, mounts.Completeness == SectionCompleteness.Complete, mounts.ObservedAt);
        if (character.Companions is { } pets)
            yield return new("companions", pets.Ids, pets.Completeness == SectionCompleteness.Complete, pets.ObservedAt);
    }

    // The current catalog explicitly uses the same IDs as its synthetic journal/companion rows. Do not join live IDs by number alone.
    static CollectionSection CatalogSection(string kind, int[] seen, IEnumerable<CollectibleSource> sources)
    {
        var catalog = sources.Where(row => row.Provenance.IsFixture).DistinctBy(row => row.CollectibleId).ToArray();
        if (catalog.Length == 0) return Observed(kind, Numbered(seen));
        var names = catalog.ToDictionary(row => row.CollectibleId.Value, row => row.Name?.Value);
        var missing = catalog.Where(row => !seen.Contains(row.CollectibleId.Value)).Select(row => row.Name?.Value ?? string.Empty).ToArray();
        return new(kind, [.. seen.Distinct().Order().Select(id => ItemLabel(id, names.GetValueOrDefault(id)))],
            catalog.Length, catalog.Length - missing.Length, missing);
    }

    static CollectionSection Observed(string kind, IEnumerable<string> values) => new(kind, [.. values], null, null, []);

    static IEnumerable<string> Numbered(IEnumerable<int> ids) => ids.Distinct().Order().Select(id => ItemLabel(id, null));

    static IEnumerable<string> RecipeNames(IEnumerable<KnownRecipeObservation> known) => ObservedRecipeCatalog.Union(known)
        .Select(row => row.Latest.Recipe.RecipeId is { } id ? ItemLabel(id, row.Latest.Recipe.Name) : row.Latest.Recipe.Name!)
        .Order(StringComparer.OrdinalIgnoreCase);

    static CollectionSection ExaltedReputations(ReputationState? state, bool demo)
    {
        var exalted = (state?.Factions ?? []).Where(faction => faction.Standing == ReputationStanding.Exalted)
            .Select(faction => faction.FactionId).ToHashSet();
        var names = exalted.Order().Select(id => FactionName(state, id, demo));
        if (!demo) return Observed("reputations", names);
        var notObserved = FixtureCatalog.Factions.Where(faction => !exalted.Contains(faction.Key.Value)).Select(faction => faction.Name).ToArray();
        return new("reputations", [.. names], FixtureCatalog.Factions.Count, FixtureCatalog.Factions.Count - notObserved.Length, notObserved);
    }

    static string FactionName(ReputationState? state, int id, bool demo) => ItemLabel(id,
        (demo ? FixtureCatalog.Factions.FirstOrDefault(faction => faction.Key.Value == id)?.Name : null) ??
        state?.Standings?.FirstOrDefault(faction => faction.FactionId == id && !string.IsNullOrWhiteSpace(faction.Name))?.Name);

    static ReputationNext[] NearbyReputations(ReputationState? state, bool demo) => [.. (state?.Factions ?? [])
        .Where(faction => faction.Standing == ReputationStanding.Revered && faction.Value is >= 0 && faction.Max is > 0 &&
            faction.Value < faction.Max && faction.Max - faction.Value <= 3_000)
        .DistinctBy(faction => faction.FactionId)
        .Select(faction => new ReputationNext(FactionName(state, faction.FactionId, demo), faction.Max!.Value - faction.Value!.Value))
        .OrderBy(row => row.Remaining).ThenBy(row => row.Label, StringComparer.Ordinal).Take(3)];

    // Merchant item IDs are not spell IDs. These are priced recipe leads, not claims that a recipe is unlearned.
    static VendorNext[] LowCostVendors(IEnumerable<RecipeVendorListing> vendors) => [.. vendors
        .OrderByDescending(row => row.At).DistinctBy(row => (row.Vendor, row.Zone, row.Item.ItemId))
        .Where(row => !row.Item.HasExtendedCost && row.Item.PriceCopper > 0 && row.Item.Stock is null or > 0)
        .OrderBy(row => row.Item.PriceCopper).ThenByDescending(row => row.At).DistinctBy(row => row.Item.ItemId).Take(3)
        .Select(row => new VendorNext(row.Item.ItemId, row.Item.Name, row.Vendor, row.Zone?.Value ?? string.Empty, row.Item.PriceCopper, row.At))];

    static string ItemLabel(int id, string? name) => name is null ? $"#{id.ToString(CultureInfo.InvariantCulture)}" : $"{name} (#{id.ToString(CultureInfo.InvariantCulture)})";
}
