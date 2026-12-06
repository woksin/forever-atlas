using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Restock.VendorRun;

public record VendorRunItem(int ItemId, string? Name, long RestockQuantity, long WorkshopQuantity, long PurchaseQuantity, long? CostCopper);

public record VendorRunStop(string Vendor, string Zone, MerchantPosition? Position, DateTimeOffset ObservedAt, VendorRunItem[] Items);

[ReadModel]
public record VendorRun(CharacterId CharacterId, bool IsDemo, VendorRunStop[] Stops, long? TotalCopper, int UnroutedItemCount)
{
    public static ISubject<IEnumerable<VendorRun>> VendorRunForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && (row.Id == characterId || row.LinkedInto == characterId)),
            models.Observe<RestockProfile>(row => row.WorkspaceId == workspaceId && row.CharacterId == characterId),
            RestockTemplateBook.Observe(workspaceId, models),
            models.Observe<SavedPlan>(row => row.WorkspaceId == workspaceId && !row.IsArchived),
            models.Observe<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspaceId),
            (workspaces, roster, profiles, templates, plans, sightings) => Build(workspaces.FirstOrDefault(), roster, profiles,
                templates, plans, sightings, characterId, clock.GetUtcNow())).AsLiveQuery();

    static IEnumerable<VendorRun> Build(WorkspaceContents? workspace, IEnumerable<CharacterDetail> roster,
        IEnumerable<RestockProfile> profiles, RestockTemplate[] templates, IEnumerable<SavedPlan> plans,
        IEnumerable<CharacterRecipeVendorSightings> sightings, CharacterId shopper, DateTimeOffset now)
    {
        if (workspace is null || !WorkspaceContents.OwnsCharacter(workspace, shopper)) return [];
        var members = roster.ToArray();
        if (members.FirstOrDefault(row => row.Id == shopper && row.RetiredAt is null) is not { } primary) return [];
        var character = LinkedObservations.Combine(primary, members.Where(row => row.LinkedInto == shopper));
        var aliases = LinkedObservations.Members(shopper, members).ToHashSet();
        var profile = EffectiveRestock.ForCharacter(templates, character, profiles.FirstOrDefault());
        var needs = VendorRunNeeds.For(character, profile, plans, aliases, now);
        var evidence = sightings.Where(row => aliases.Contains(row.Id)).OrderBy(row => row.Id != shopper)
            .ThenBy(row => row.Id.Value).Select(row => row.Evidence).ToArray();
        // A recipe-only scan cannot replace a broader merchant listing, even when it is more recent.
        var merchants = evidence.SelectMany(row => row.Merchants ?? []).OrderByDescending(vendor => vendor.At)
            .Concat(evidence.SelectMany(row => row.Vendors).OrderByDescending(vendor => vendor.At))
            .DistinctBy(vendor => vendor.Key);
        var (stops, unrouted) = VendorRunRouting.MakeStops(needs, merchants);
        return [new(shopper, workspace.IsDemo || primary.IsDemo, VendorRunRouting.Order(stops, primary.Faction), Total(stops), unrouted)];
    }

    static long? Total(IEnumerable<VendorRunStop> stops)
    {
        long total = 0;
        foreach (var item in stops.SelectMany(stop => stop.Items))
        {
            if (item.CostCopper is not { } cost || cost > VendorFloorQuote.MaxSafeCopper - total) return null;
            total += cost;
        }
        return total;
    }
}
