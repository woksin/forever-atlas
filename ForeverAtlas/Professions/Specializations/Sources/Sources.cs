using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Professions.Specializations.Sources;

public record RecipeTrainerLead(string Trainer, TrainerService Service, DateTimeOffset ObservedAt, string Observer, bool IsDemo);

public record RecipeMerchantLead(string Vendor, string Zone, RecipeVendorItem Item, DateTimeOffset ObservedAt, string Observer, bool IsDemo);

/// <summary>Named candidates from retained visits, not a verified recipe-to-source mapping or a current offer.</summary>
[ReadModel]
public record RecipeAcquisition(RecipeTrainerLead[] Trainers, RecipeMerchantLead[] Merchants)
{
    const int MaximumLeadsPerSource = 10;

    [NotAnExport("Reads partial trainer and merchant evidence matched to one recipe in the selected workspace.")]
    public static ISubject<IEnumerable<RecipeAcquisition>> SourcesForRecipe(WorkspaceId workspaceId, ProfessionKey professionKey, RecipeId recipeId, IReadModels models)
    {
        var key = ProfessionKeys.ForRecipeCatalog(professionKey?.Value ?? string.Empty);
        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null),
            models.Observe<KnownRecipeObservation>(row => row.WorkspaceId == workspaceId && row.ProfessionKey == key),
            models.Observe<CharacterTrainerVisits>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspaceId),
            (workspaces, characters, recipes, visits, merchants) => Match(recipeId?.Value ?? 0, workspaces.FirstOrDefault(), characters, recipes, visits, merchants)).AsLiveQuery();
    }

    static IEnumerable<RecipeAcquisition> Match(int recipeId, WorkspaceContents? workspace, IEnumerable<CharacterDetail> characters,
        IEnumerable<KnownRecipeObservation> recipes, IEnumerable<CharacterTrainerVisits> visits, IEnumerable<CharacterRecipeVendorSightings> merchants)
    {
        if (workspace is not { IsDeleted: false }) return [];
        var owned = workspace.CharacterIds.ToHashSet();
        var roster = characters.Where(character => owned.Contains(character.Id.Value)).ToDictionary(character => character.Id);
        var matches = recipes.Where(row => roster.ContainsKey(row.CharacterId) && ObservedRecipeIdentity.CatalogId(row.ProfessionKey, row.Recipe) == recipeId)
            .GroupBy(row => row.Recipe.Key).Take(2).ToArray();
        if (matches.Length != 1) return [];
        var latest = matches[0].Where(row => row.Recipe.Name is not null)
            .OrderByDescending(row => row.ObservedAt).ThenBy(row => row.CharacterId.Value).FirstOrDefault();
        return latest?.Recipe.Name is { } name ? [new(TrainerLeads(name, visits, roster), MerchantLeads(name, merchants, roster))] : [];
    }

    static RecipeTrainerLead[] TrainerLeads(string name, IEnumerable<CharacterTrainerVisits> visits,
        IReadOnlyDictionary<CharacterId, CharacterDetail> roster) =>
        [.. visits.Where(row => roster.ContainsKey(row.Id)).SelectMany(row => row.Evidence.Visits.SelectMany(visit => visit.Services
                .Where(service => SameName(name, service.Name))
                .Select(service => new RecipeTrainerLead(visit.Trainer, service, visit.At, roster[row.Id].Name.Value, roster[row.Id].IsDemo))))
            .OrderByDescending(lead => lead.ObservedAt).ThenBy(lead => lead.Trainer, StringComparer.Ordinal).ThenBy(lead => lead.Observer, StringComparer.Ordinal)
            .DistinctBy(lead => (lead.Trainer, lead.Service.Rank, lead.IsDemo)).Take(MaximumLeadsPerSource)];

    static RecipeMerchantLead[] MerchantLeads(string name, IEnumerable<CharacterRecipeVendorSightings> sightings,
        IReadOnlyDictionary<CharacterId, CharacterDetail> roster)
    {
        var active = sightings.Where(row => roster.ContainsKey(row.Id)).ToArray();
        // IDs of purchased patterns are not spell IDs or crafted output IDs. Match classified recipe items by name first.
        var matchedItems = active.SelectMany(row => row.Evidence.Vendors.SelectMany(vendor => vendor.Items
                .Where(item => IsNamedPattern(name, item.Name)).Select(item => (item.ItemId, roster[row.Id].IsDemo)))).ToHashSet();
        if (matchedItems.Count == 0) return [];

        return [.. active.SelectMany(row => row.Evidence.Vendors.Concat(row.Evidence.Merchants ?? []).SelectMany(vendor => vendor.Items
                .Where(item => matchedItems.Contains((item.ItemId, roster[row.Id].IsDemo)))
                .Select(item => new RecipeMerchantLead(vendor.Vendor, vendor.Zone, item, vendor.At, roster[row.Id].Name.Value, roster[row.Id].IsDemo))))
            .OrderByDescending(lead => lead.ObservedAt).ThenBy(lead => lead.Vendor, StringComparer.Ordinal).ThenBy(lead => lead.Zone, StringComparer.Ordinal)
            .ThenBy(lead => lead.Item.ItemId).ThenBy(lead => lead.Observer, StringComparer.Ordinal)
            .DistinctBy(lead => (lead.Vendor, lead.Zone, lead.Item.ItemId, lead.IsDemo)).Take(MaximumLeadsPerSource)];
    }

    static bool IsNamedPattern(string recipe, string? item)
    {
        if (item is null) return false;
        var separator = item.IndexOf(':');
        return SameName(recipe, item) || (separator >= 0 && SameName(recipe, item[(separator + 1)..]));
    }

    static bool SameName(string expected, string candidate) => string.Equals(expected.Trim(), candidate.Trim(), StringComparison.OrdinalIgnoreCase);
}
