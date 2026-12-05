using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Demand;

/// <summary>Loads the current event context once per market refresh. Not a historical as-of replay source.</summary>
internal sealed class DemandFeatures(IReadModels models, IContentImpactCatalog catalog)
{
    const int MaximumRelationshipsPerItem = 8;
    readonly ReleaseDemand _releaseDemand = new(catalog);
    static readonly TimeSpan _horizon = TimeSpan.FromDays(7);

    internal async Task<ILookup<MarketItemId, DemandWindow>> InMarket(WorkspaceId workspace, MarketKey market, DateTimeOffset asOf,
        CancellationToken cancellationToken)
    {
        if (market == FixtureMarketProvider.HordeMarketKey || market == FixtureMarketProvider.AllianceMarketKey)
            return Array.Empty<DemandWindow>().ToLookup(_ => MarketItemId.NotSet);

        var inputs = await Task.WhenAll(
            Optional(() => Releases(market, asOf, cancellationToken)),
            Optional(() => Preparation(workspace, market, asOf, cancellationToken)));
        return ItemWindows(inputs.SelectMany(links => links), market);
    }

    static ILookup<MarketItemId, DemandWindow> ItemWindows(IEnumerable<ItemDemand> inputs, MarketKey market) =>
        inputs.Where(link => link.ItemId > 0).GroupBy(link => link.ItemId)
            .SelectMany(item => item.Select(link => link.Window).OrderByDescending(window => window.KnownAt)
                .DistinctBy(window => (window.EventAt, window.Kind, window.EventId)).OrderBy(window => window.EventAt)
                .ThenBy(window => window.Kind, StringComparer.Ordinal).ThenBy(window => window.EventId, StringComparer.Ordinal)
                .Take(MaximumRelationshipsPerItem).Select(window => (ItemId: item.Key, Window: window)))
            .ToLookup(link => MarketItemId.For(market, link.ItemId), link => link.Window);

    static async Task<IEnumerable<ItemDemand>> Optional(Func<Task<IEnumerable<ItemDemand>>> read)
    {
        try { return await read(); }
        // Calendar/prep is advisory; a read-model timeout must not hide current market evidence.
        catch (TimeoutException) { return []; }
    }

    internal static bool IsUpcoming(DateTimeOffset anchor, DateTimeOffset asOf) => anchor > asOf && anchor - asOf <= _horizon;

    async Task<IEnumerable<ItemDemand>> Releases(MarketKey market, DateTimeOffset asOf, CancellationToken token)
    {
        var facts = await models.Current<ContentTimelineEntry>(fact => !fact.IsFixture && fact.Kind == ContentFactKind.Release).WaitAsync(token);
        if (facts.Count == 0) return [];
        var announcements = await models.Current<ContentAnnouncement>(announcement => !announcement.IsFixture).WaitAsync(token);
        return from announcement in announcements
               join fact in facts on announcement.Id equals fact.AnnouncementId
               from link in _releaseDemand.For(fact, announcement, market, asOf)
               select link;
    }

    async Task<IEnumerable<ItemDemand>> Preparation(WorkspaceId workspace, MarketKey market, DateTimeOffset asOf, CancellationToken token)
    {
        var roster = await models.Current<CharacterDirectoryEntry>(row => row.WorkspaceId == workspace && !row.IsDemo && row.RetiredAt == null)
            .WaitAsync(token);
        var characters = roster.Where(row => InMarket(row, market)).Select(row => row.Id).ToHashSet();
        if (characters.Count == 0) return [];

        var raids = await Raids(workspace, characters, asOf, token);
        // Event prep has workspace scope only. Do not project it across multiple or unresolved character markets.
        if (characters.Count != roster.Count) return raids;
        var events = await models.GetInstanceById<PrepWindowBook>(workspace.Value).WaitAsync(token);
        return events is null ? raids : raids.Concat(events.Windows.SelectMany(window => PrepDemand.ForWorldEvent(window, asOf)));
    }

    async Task<IEnumerable<ItemDemand>> Raids(WorkspaceId workspace, HashSet<CharacterId> characters, DateTimeOffset asOf, CancellationToken token)
    {
        var book = await models.GetInstanceById<RaidPrepBook>(workspace.Value).WaitAsync(token);
        if (book is not { IsDeleted: false }) return [];
        var assignments = book.Assignments.Where(prep => prep.RaidPlanId is not null && characters.Contains(prep.CharacterId)).ToArray();
        if (assignments.Length == 0) return [];

        var plans = await models.Current<RaidPlan>(plan => plan.WorkspaceId == workspace && !plan.Cancelled).WaitAsync(token);
        var lockouts = await models.Current<CharacterObservedLockouts>(row => row.WorkspaceId == workspace).WaitAsync(token);
        var byCharacter = lockouts.ToDictionary(row => row.Id);
        return from prep in assignments
               join plan in plans on prep.RaidPlanId equals plan.Id
               from link in PrepDemand.ForRaid(prep, plan, byCharacter.GetValueOrDefault(prep.CharacterId), asOf)
               select link;
    }

    static bool InMarket(CharacterDirectoryEntry character, MarketKey market) =>
        character.Region != GameRegion.Unknown && character.Ruleset != GameRuleset.Unknown &&
        !string.IsNullOrWhiteSpace(character.Faction) && MarketKey.For(character.Region.Value, character.Ruleset.Value, character.Faction) == market;
}
