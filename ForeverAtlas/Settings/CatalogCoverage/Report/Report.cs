using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Collections.Catalog.Coverage;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Fixture;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Secondary;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using MarketFixture = ForeverAtlas.Market.Providers.Fixture.FixtureCatalog;
using ProgressionFixture = ForeverAtlas.Progression.Catalog.FixtureCatalog;

namespace ForeverAtlas.Settings.CatalogCoverage.Report;

/// <summary>A local snapshot of catalog entries and distinct missing catalog keys, without workspace or character identities.</summary>
[ReadModel]
public record CatalogCoverageReport(GameBuild? ObservedBuild, CatalogCoverageArea[] Areas)
{
    public static async Task<CatalogCoverageReport?> CatalogCoverageForWorkspace(
        WorkspaceId workspaceId, IReadModels models, ICollectibleCatalogProvider collectibles, IHttpContextAccessor requests)
    {
        if (!CanRead(requests.HttpContext) || workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace is not { IsDeleted: false } || workspace.Id != workspaceId) return null;

        var evidence = WorkspaceCatalogReferences.Read(workspace, models);
        var facts = models.Current<ContentTimelineEntry>();
        var announcements = models.Current<ContentAnnouncement>();
        await Task.WhenAll(evidence, facts, announcements);
        var references = await evidence;
        return new(references.Build is { } build ? new GameBuild(build) : null,
        [
            .. Progression(references, workspace.IsDemo),
            .. Professions(references),
            Observed("observedItems", references.CataloguedItemIds.Length,
                MissingIds(references.ItemIds, references.CataloguedItemIds)),
            Observed("observedRecipes", references.ObservedRecipeCount),
            Fixture("contentImpact", ContentFixture.Names.Count + ContentFixture.Relations.Count),
            Timeline(await facts, await announcements),
            Collections(references, collectibles.ForWorkspace(isDemo: true), workspace.IsDemo),
            Fixture("farmRoutes", FarmRouteCatalog.Routes.Count, FarmRouteCatalog.Version,
                gaps: new(references.FarmRoutes.Count(route => FarmRouteCatalog.Find(route) is null), [])),
            Fixture("marketItems", MarketFixture.Items.Count, FixtureMarketProvider.SchemaVersion)
        ]);
    }

    // Match the local Settings diagnostics boundary, including host-loopback Compose access.
    static bool CanRead(HttpContext? context) => context?.Request is { } request &&
        ProviderDestination.IsLoopbackHost(request.Host.Host.ToLowerInvariant()) &&
        LocalRequest.IsSameOrigin(request, requireOrigin: false);

    static CatalogCoverageArea[] Progression(WorkspaceCatalogReferences references, bool isDemo)
    {
        var version = ProgressionFixture.Version;
        return
        [
            Fixture("progressionItems", ProgressionFixture.Items.Count, version.Version, version.GameBuild.Value,
                MissingIds(references.ItemIds, isDemo ? ProgressionFixture.Items.Select(item => item.Key.Value) : [])),
            Fixture("progressionQuests", ProgressionFixture.Quests.Count, version.Version, version.GameBuild.Value,
                MissingIds(references.QuestIds, isDemo ? ProgressionFixture.Quests.Select(quest => quest.Key.Value) : [])),
            Fixture("progressionFactions", ProgressionFixture.Factions.Count, version.Version, version.GameBuild.Value,
                MissingIds(references.FactionIds, isDemo ? ProgressionFixture.Factions.Select(faction => faction.Key.Value) : [])),
            Fixture("progressionActivities", ProgressionFixture.Content.Count, version.Version, version.GameBuild.Value,
                ActivityGaps(references), VersionMismatches(references.RaidPlans.Select(plan => plan.CatalogVersion), version.Version)),
            Fixture("progressionReference", ProgressionReferenceCount, version.Version, version.GameBuild.Value)
        ];
    }

    static CatalogCoverageArea[] Professions(WorkspaceCatalogReferences references) =>
        [
            Fixture("professionItems", SyntheticCatalog.Items.Count, SyntheticCatalog.Version, gaps:
                MissingIds(WorkshopItemIds(references), SyntheticCatalog.Items.Select(item => item.ItemId))),
            Fixture("professionRecipes", SyntheticCatalog.Recipes.Count, SyntheticCatalog.Version, gaps:
                MissingIds(references.WorkshopPlans.Select(plan => plan.Snapshot.Inputs.RecipeId),
                    SyntheticCatalog.Recipes.Select(recipe => recipe.RecipeId)),
                mismatchedVersionReferences: VersionMismatches(references.WorkshopPlans.Select(plan => plan.Snapshot.CatalogVersion), SyntheticCatalog.Version)),
            new("secondaryRankRules", SecondarySkillRules.Ranks.Count, 0, SecondarySkillRules.Ranks.Count, 0,
                null, null, "unknown", null)
        ];

    static CatalogCoverageArea Collections(WorkspaceCatalogReferences references, IEnumerable<CollectibleSource> catalog, bool isDemo)
    {
        var sources = catalog.ToArray();
        IEnumerable<(CollectionKind Kind, int Id)> catalogued = isDemo
            ? sources.Select(entry => (entry.Kind, entry.CollectibleId.Value))
            : [];
        var gaps = references.CollectionKeys.Except(catalogued).OrderBy(key => key.Kind).ThenBy(key => key.Id)
            .Select(key => $"{key.Kind.ToString().ToLowerInvariant()}:{Number(key.Id)}");
        return Fixture("collections", sources.Length, CommonValue(sources.Select(entry => entry.Version)),
            CommonValue(sources.Select(entry => entry.Provenance.GameBuild.Value)), GapKeys(gaps));
    }

    static int ProgressionReferenceCount => ProgressionFixture.Sources.Count + ProgressionFixture.WeightSets.Count +
        ProgressionFixture.Stats.Count + ProgressionFixture.PrepTemplates.Count + ProgressionFixture.Attunements.Count +
        ProgressionFixture.Training.Count + ProgressionFixture.ReputationSources.Count + ProgressionFixture.StandingSpans.Count;

    static CatalogCoverageArea Fixture(string key, int count, string? version = null, string? build = null,
        CatalogCoverageGaps? gaps = null, int? mismatchedVersionReferences = null) =>
        new(key, count, 0, count, 0, version, build, "fixture", gaps, mismatchedVersionReferences);

    static CatalogCoverageArea Observed(string key, int count, CatalogCoverageGaps? gaps = null) =>
        new(key, count, 0, 0, count, null, null, "unknown", gaps);

    static CatalogCoverageArea Timeline(IReadOnlyList<ContentTimelineEntry> facts, IEnumerable<ContentAnnouncement> announcements)
    {
        var sources = announcements.ToDictionary(announcement => announcement.Id);
        var reviewed = facts.Where(fact => !fact.IsFixture && fact.Status.DrivesPlans() &&
            sources.GetValueOrDefault(fact.AnnouncementId)?.IsFixture != true).ToArray();
        var verified = reviewed.Count(fact => IsForever(sources.GetValueOrDefault(fact.AnnouncementId)?.Ruleset.Value));
        return new("contentFacts", facts.Count, verified, facts.Count - reviewed.Length, reviewed.Length - verified,
            null, null, "unknown", null);
    }

    static bool IsForever(string? ruleset) => string.Equals(ruleset, "Forever", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(ruleset, "WoW Forever", StringComparison.OrdinalIgnoreCase);

    static IEnumerable<int> WorkshopItemIds(WorkspaceCatalogReferences references) => references.WorkshopPlans
        .SelectMany(plan => plan.Snapshot.Reagents.Select(reagent => reagent.ItemId).Concat(
            plan.Snapshot.OutputItemId is { } itemId ? [itemId] : []));

    static int VersionMismatches(IEnumerable<string> versions, string current) => versions.Count(version =>
        !string.IsNullOrWhiteSpace(version) && !string.Equals(version, current, StringComparison.Ordinal));

    static CatalogCoverageGaps ActivityGaps(WorkspaceCatalogReferences references)
    {
        // Count retired keys, but don't return text from saved plans.
        var missing = references.RaidPlans.Select(plan => plan.Content.Value)
            .Except(ProgressionFixture.Content.Select(content => content.Key.Value), StringComparer.Ordinal).Count();
        return new(missing, []);
    }

    static CatalogCoverageGaps MissingIds(IEnumerable<int> referenced, IEnumerable<int> catalogued) =>
        GapKeys(referenced.Where(id => id > 0).Except(catalogued).Order().Select(Number));

    static CatalogCoverageGaps GapKeys(IEnumerable<string> orderedDistinctKeys)
    {
        const int sampleLimit = 20;
        var keys = orderedDistinctKeys.ToArray();
        return new(keys.Length, keys[..Math.Min(keys.Length, sampleLimit)]);
    }

    static string Number(int id) => id.ToString(CultureInfo.InvariantCulture);

    static string? CommonValue(IEnumerable<string> values)
    {
        var known = values.Distinct(StringComparer.Ordinal).Take(2).ToArray();
        return known.Length == 1 ? known[0] : null;
    }
}

public record CatalogCoverageArea(
    string Key, int Entries, int Verified, int Unverified, int ForeverUnknown, string? Version, string? Build, string Freshness,
    CatalogCoverageGaps? Gaps, int? MismatchedVersionReferences = null);

public record CatalogCoverageGaps(int Count, string[] Sample);
