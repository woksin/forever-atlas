using System.Linq.Expressions;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Settings.CatalogCoverage.Report;

internal record WorkspaceCatalogReferences(
    int[] ItemIds, int[] QuestIds, int[] FactionIds, int[] CataloguedItemIds,
    int ObservedRecipeCount, (CollectionKind Kind, int Id)[] CollectionKeys, IReadOnlyList<RaidPlan> RaidPlans,
    IReadOnlyList<SavedPlan> WorkshopPlans, FarmRouteId[] FarmRoutes, string? Build)
{
    public static async Task<WorkspaceCatalogReferences> Read(WorkspaceContents workspace, IReadModels models)
    {
        var id = workspace.Id;
        var isDemo = workspace.IsDemo;
        var roster = models.Current<CharacterDetail>(row => row.WorkspaceId == id && row.IsDemo == isDemo &&
            row.RetiredAt == null && row.ArchivedAt == null && row.LinkedInto == null);
        var items = models.Current<ItemInfo>(row => row.WorkspaceId == id);
        var plans = models.Current<RaidPlan>(row => row.WorkspaceId == id && !row.Cancelled);
        var workshop = models.Current<SavedPlan>(row => row.WorkspaceId == id && !row.IsArchived);
        var routes = models.Current<FarmSession>(row => row.WorkspaceId == id && (isDemo || !row.IsSample) && row.RouteId != null);
        var goals = models.GetInstanceById<CollectionGoalBook>(id.Value);
        var characters = await roster;
        var activeIds = characters.Select(character => character.Id).ToHashSet();
        var quests = ReadForActiveCharacters<QuestJournal>(activeIds.Count, models, row => activeIds.Contains(row.Id));
        var factions = ReadForActiveCharacters<ReputationState>(activeIds.Count, models, row => activeIds.Contains(row.Id));
        var recipes = ReadForActiveCharacters<KnownRecipeObservation>(activeIds.Count, models,
            row => row.WorkspaceId == id && activeIds.Contains(row.CharacterId));
        await Task.WhenAll(quests, factions, recipes, items, plans, workshop, routes, goals);

        var learned = await recipes;
        var recipeItems = Ids(learned.SelectMany(row => (row.Recipe.Reagents ?? []).Select(reagent => reagent.ItemId)
            .Append(row.Recipe.OutputItemId)).OfType<int>());
        var goalBook = await goals;
        return new(
            Ids(characters.SelectMany(InventoryIds).Concat(recipeItems)),
            Ids((await quests).SelectMany(journal => journal.ObservedActive.Concat(journal.ObservedCompleted)
                .Concat(journal.Manual.Select(entry => entry.Quest.Value)))),
            Ids((await factions).SelectMany(FactionIdsFor)),
            Ids((await items).Select(row => row.Observation.ItemId)),
            learned.Select(row => (row.ProfessionKey, row.Recipe.Key)).Distinct().Count(),
            goalBook is { IsDeleted: false } && goalBook.Id == id
                ? [.. goalBook.Targets.Where(target => target.CollectibleId.Value > 0).Select(target => (target.Kind, target.CollectibleId.Value))]
                : [],
            await plans,
            await workshop,
            [.. (await routes).Select(row => row.RouteId).OfType<FarmRouteId>().Distinct()],
            NewestBuild(characters));
    }

    static Task<IReadOnlyList<T>> ReadForActiveCharacters<T>(int characterCount, IReadModels models,
        Expression<Func<T, bool>> filter) =>
        characterCount == 0 ? Task.FromResult<IReadOnlyList<T>>([]) : models.Current(filter);

    static IEnumerable<int> InventoryIds(CharacterDetail character) =>
        (character.Bags?.Items ?? []).Concat(character.Bank?.Items ?? []).Concat(character.Mail?.Items ?? []).Select(item => item.ItemId)
            .Concat(character.Equipment?.Slots.Select(slot => slot.ItemId) ?? [])
            .Concat(character.Auctions?.Listings?.Select(listing => listing.ItemId) ?? []);

    static IEnumerable<int> FactionIdsFor(ReputationState state) =>
        state.Factions.Select(faction => faction.FactionId).Concat(state.Goals.Select(goal => goal.Faction.Value))
            .Concat(state.Standings?.Where(row => row.IsHeader is not true).Select(row => row.FactionId).OfType<int>() ?? []);

    static int[] Ids(IEnumerable<int> ids) => ids.Where(id => id > 0).Distinct().ToArray();

    static string? NewestBuild(IEnumerable<CharacterDetail> characters)
    {
        var probes = characters.Select(character => character.ClientBuild)
            .OfType<ExportedClientBuild>()
            .Where(probe => probe.ObservedAt.HasValue && probe.Completeness != SectionCompleteness.Unknown &&
                probe.Build is { Length: > 0 and <= 20 } build && build.All(char.IsAsciiDigit))
            .ToArray();
        var newest = probes.Max(probe => probe.ObservedAt);
        var builds = probes.Where(probe => probe.ObservedAt == newest).Select(probe => probe.Build).Distinct().Take(2).ToArray();
        return builds.Length == 1 ? builds[0] : null;
    }
}
