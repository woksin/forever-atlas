using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Resets.Upcoming;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Farming.Routes.Ranking;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix.Overview;
using ForeverAtlas.Today.Actions;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workshop.Comparison.Compare;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.Advice.Current;

/// <summary>
/// The context line of the Today page: which market the advice used and how fresh the inputs are.
/// </summary>
public record TodayStrip(
    string MarketKey,
    bool HasMarketData,
    bool MarketIsFixture,
    DateTimeOffset? MarketDataAt,
    bool MarketIsStale,
    DateTimeOffset? LatestCharacterObservationAt,
    string? NextResetLabel,
    DateTimeOffset? NextResetAt,
    bool NextResetIsVerified,
    string CatalogVersion);

/// <summary>
/// The scalar cards of the Today page. Every value is a sum of observed facts or a count; an unknown stays null.
/// </summary>
public record TodayMetrics(
    int CharacterCount,
    int StaleCharacters,
    long? ObservedLiquidCopper,
    int CharactersWithUnknownCurrency,
    int CharactersWithUnknownBank,
    int ReadyTimers,
    int UnknownTimers,
    long RealizedNetCopper,
    long? EstimatedUnsoldLootCopper,
    int EligibleActions,
    int VerifyFirstActions,
    int BlockedActions);

/// <summary>
/// The goals and constraints this advice was computed with: the saved ones, or the defaults when none are saved.
/// </summary>
public record AppliedPreferences(
    string Objective,
    int AvailableMinutes,
    long ReserveCopper,
    double MaxRisk,
    IEnumerable<string> AvoidedKinds,
    IEnumerable<string> PreferredKinds,
    double GoldWeight,
    double ProgressWeight,
    double RiskWeight,
    double PreferenceWeight,
    bool IsSaved,
    bool DemoteContentAffected);

/// <summary>
/// One step towards having enough data for advice, and whether it is already done.
/// </summary>
public record CollectionStep(string Title, string Detail, string Link, bool IsDone);

/// <summary>
/// The advice of the Today page: ranked activities, the next action and a session plan for the time budget,
/// computed at the moment it is asked for from the current read models. It is never stored, so it cannot go stale
/// unseen; asking again regenerates it.
/// </summary>
[ReadModel]
public record TodayAdvice(
    bool HasCharacters,
    bool IsDemo,
    DateTimeOffset EvaluatedAt,
    string ModelVersion,
    TodayStrip Strip,
    TodayMetrics Metrics,
    AppliedPreferences Preferences,
    ActivityKey? HeroKey,
    IEnumerable<string> HeroComparison,
    IEnumerable<RankedActivity> Activities,
    SessionPlan Plan,
    IEnumerable<HiddenActivity> Hidden,
    IEnumerable<CollectionStep> CollectionSteps,
    IEnumerable<string> KnownKinds,
    IEnumerable<string> KnownObjectives,
    IEnumerable<string> StatedDefaults)
{
    public string InputStamp => GenerateSessionPlan.Stamp(this);

    /// <summary>
    /// Computes the advice for a workspace.
    /// </summary>
    /// <param name="workspaceId">Workspace to advise.</param>
    /// <param name="marketKey">Market the prices are read from; empty reads the default price book.</param>
    /// <param name="rm">Chronicle read models.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="priceLookups">Registered price sources.</param>
    /// <param name="vendorPrices">Workspace-scoped observed vendor floors.</param>
    /// <param name="catalog">The content impact relations used to flag candidates touched by verified content facts.</param>
    /// <param name="snapshots">The shared screen snapshot cache.</param>
    /// <returns>The advice.</returns>
    public static Task<TodayAdvice> AdviceForWorkspace(WorkspaceId workspaceId, string marketKey, IReadModels rm, TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog, AccountSnapshots? snapshots = null) =>
        AdviceForWorkspace(workspaceId, marketKey, rm, clock, priceLookups, vendorPrices, catalog, allowSharedMarket: true, snapshots);

    internal static async Task<TodayAdvice> AdviceForWorkspace(
        WorkspaceId workspaceId,
        string marketKey,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups,
        IVendorPriceLookup vendorPrices,
        IContentImpactCatalog catalog,
        bool allowSharedMarket,
        AccountSnapshots? snapshots = null)
    {
        var snapshot = snapshots is null ? await AccountSnapshot.Load(workspaceId, rm, clock) : await snapshots.Read(workspaceId, rm);
        var now = snapshot.Now;
        var key = string.IsNullOrWhiteSpace(marketKey) ? PriceBook.DefaultMarketKey : marketKey.Trim();
        SourceHealth[] health = allowSharedMarket ? [.. await rm.Current<SourceHealth>()] : [];
        var outages = new SourceOutages(health);
        var market = MarketOf(key, health.Where(source => source.IsFixture || !outages.Affects(key, source.ProviderId)), now);
        IItemPriceLookup[] lookups = allowSharedMarket
            ? priceLookups.Select(lookup => outages.Failures.Length == 0 ? lookup : new AvailablePriceLookup(lookup, outages)).ToArray() : [];
        var comparison = await WorkshopComparison.Compare(workspaceId, key, rm, clock, lookups, vendorPrices, snapshot);
        var matrix = await ProfessionMatrix.Build(workspaceId, rm, snapshot);
        // Archived and linked-away characters are off the roster (ADR 0160): their timers and reminders are not advice.
        // A reminder for the whole workspace, and a timer of a character not observed yet, stay.
        var retired = (await rm.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt != null))
            .Select(character => character.Id).ToHashSet();
        var timerRows = (await rm.Current<CharacterTimer>(timer => timer.WorkspaceId == workspaceId))
            .Where(timer => !timer.IsRemoved && !retired.Contains(timer.CharacterId)).ToArray();
        var timers = TimerRules.ToAgenda(timerRows, now).ToArray();
        var reminders = (await rm.Current<Reminder>(reminder => reminder.WorkspaceId == workspaceId))
            .Where(reminder => reminder.CharacterId is null || !retired.Contains(reminder.CharacterId)).ToArray();
        var sessions = (await rm.Current<FarmSession>(session => session.WorkspaceId == workspaceId)).Select(FarmSessionMath.ToView).ToArray();
        var entries = await rm.Current<LedgerEntry>(entry => entry.WorkspaceId == workspaceId);
        var statement = LedgerMath.Build(workspaceId, entries, sessions);
        MarketKey typedKey = key;
        var watchlist = await rm.Current<WatchlistEntry>(entry => entry.WorkspaceId == workspaceId && entry.MarketKey == typedKey);
        var quotes = await QuotesOf(lookups, key, watchlist.Select(entry => entry.ItemId));
        var saved = (await rm.Current<PlanningPreferences>(preferences => preferences.Id == workspaceId)).FirstOrDefault();
        var states = await rm.Current<ActivityState>(state => state.WorkspaceId == workspaceId);
        var behindGoldGoalScopes = await GoldGoalOverview.BehindGoalScopes(workspaceId, rm, entries, sessions, now);

        var workspace = workspaceId is null ? null : await rm.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace?.Id != workspaceId) workspace = null;
        var isDemo = snapshot.IsDemo || workspace is { IsDemo: true };
        var newer = workspace is { IsDeleted: false } ? await WorkspaceAdvice.Load(workspace, key, snapshot, timerRows, rm, clock, allowSharedMarket, outages) : [];
        var characters = snapshot.Characters.ToDictionary(character => character.Id);
        ActivityCandidate[] candidates =
        [
            .. CandidateSources.Crafts(comparison, market, now, snapshot),
            .. isDemo ? CandidateSources.Disposals(comparison, market, now, snapshot) : [],
            .. CandidateSources.Cooldowns(matrix, now),
            .. newer,
            .. CandidateSources.Timers(timers, characters),
            .. CandidateSources.Reminders(reminders, characters, now),
            .. snapshot.Characters.Count == 0 ? Enumerable.Empty<ActivityCandidate>() : CandidateSources.Farms(FarmRouteLearning.Rank(sessions), snapshot.Characters, now),
            .. CandidateSources.DataGaps(snapshot.Characters, now),
            .. snapshot.Characters.Count == 0 ? Enumerable.Empty<ActivityCandidate>() : CandidateSources.MarketSignals(market, watchlist, quotes, now),
            .. CandidateSources.LedgerItems(statement)
        ];

        var applied = Apply(saved ?? PlanningPreferences.Default(workspaceId), saved is not null);
        var knownCurrency = snapshot.Characters
            .Where(character => character.Currency is { Completeness: SectionCompleteness.Complete, Copper: not null })
            .Select(character => character.Currency!.Copper!.Value)
            .ToArray();
        long? liquid = knownCurrency.Length == 0 ? null : knownCurrency.Sum();
        var context = new PlanningContext(
            now, applied.AvailableMinutes, liquid, applied.ReserveCopper, applied.Objective,
            Objectives.WeightsOf(applied.Objective, new(applied.GoldWeight, applied.ProgressWeight, applied.RiskWeight, applied.PreferenceWeight)),
            applied.MaxRisk, [.. applied.AvoidedKinds], [.. applied.PreferredKinds],
            states.GroupBy(state => state.ActivityKey?.Value ?? string.Empty, StringComparer.Ordinal).ToDictionary(
                group => group.Key,
                group => MarkFor(group.First()),
                StringComparer.Ordinal),
            applied.DemoteContentAffected)
        {
            BehindGoldGoalScopes = behindGoldGoalScopes
        };
        var durations = states.Where(state => state.DurationMinutes.HasValue).ToDictionary(state => state.ActivityKey?.Value ?? string.Empty, state => state.DurationMinutes!.Value);
        var flagged = ContentAwareCandidates.Annotate(
            candidates, await rm.GetInstances<ContentTimelineEntry>(), await rm.GetInstances<ContentAnnouncement>(), catalog, now);
        var adjusted = flagged.Select(candidate => durations.TryGetValue(candidate.Key, out var duration)
            ? candidate with { Minutes = duration, Assumptions = [.. candidate.Assumptions, $"Manual override: allow {duration} minutes for the same activity and outcome."] }
            : candidate);
        var result = PlanningEngine.Plan(adjusted, context);

        var plannable = result.Activities.Where(activity => activity.Eligibility == Eligibilities.Eligible && activity.SupersededByKey is null).ToArray();
        var hero = plannable.FirstOrDefault(activity => activity.OnFrontier) ?? plannable.FirstOrDefault();
        var reset = RegionalReset.UpcomingResets(clock)
            .Where(candidate => candidate.NextAt is not null && snapshot.Characters.Any(character => character.Region == candidate.Region))
            .OrderBy(candidate => candidate.NextAt)
            .ThenBy(candidate => candidate.Key, StringComparer.Ordinal)
            .FirstOrDefault();
        var staleBefore = now - CandidateSources.CharacterHorizon;
        string[] heroNotes = hero is null ? [] : [.. Compare(hero, plannable.Where(activity => activity.Key != hero.Key).Take(2))];
        CollectionStep[] steps =
        [
            new("Observe your characters", "Load the demo workspace, or import a SavedVariables export of the addon.", "/settings", snapshot.Characters.Count > 0),
            new("Get market data", "Refresh a market source so prices are known for your market.", "/market", market.HasData),
            new("Record professions and cooldowns", "Import professions with the addon or enter them, and record cooldowns.", "/professions", matrix.Characters.Any(character => character.Professions.Any())),
            new("Log a farm session", "A measured session replaces the catalog benchmark of a route with your own rate.", "/farming", sessions.Length > 0),
            new("Set timers and reminders", "Lockouts and cooldowns are only suggested once their ready time is recorded.", "/agenda", timers.Length > 0 || reminders.Length > 0)
        ];
        return new(
            snapshot.Characters.Count > 0,
            isDemo,
            now,
            Objectives.ModelVersion,
            new(key, market.HasData, market.IsFixture, market.DataAt, market.IsStale,
                snapshot.Characters.Count == 0 ? null : snapshot.Characters.Max(character => character.LastObservedAt),
                reset?.Label, reset?.NextAt, reset?.IsVerified ?? false, comparison.CatalogVersion),
            new(
                snapshot.Characters.Count,
                snapshot.Characters.Count(character => character.LastObservedAt < staleBefore),
                liquid,
                snapshot.Characters.Count - knownCurrency.Length,
                snapshot.Characters.Count(character => character.Bank is null || character.Bank.Completeness == SectionCompleteness.Unknown),
                timers.Count(timer => timer.Status is TimerStatus.Ready or TimerStatus.InferredReady),
                timers.Count(timer => timer.Status is TimerStatus.Unknown or TimerStatus.Stale),
                statement.Account.NetCopper,
                statement.Account.EstimatedUnsoldLootCopper,
                plannable.Length,
                result.Activities.Count(activity => activity.Eligibility == Eligibilities.VerifyFirst),
                result.Activities.Count(activity => activity.Eligibility == Eligibilities.Blocked)),
            applied,
            hero?.Key,
            heroNotes,
            result.Activities,
            result.Plan,
            result.Hidden,
            steps,
            ActivityKinds.All,
            Objectives.All,
            [.. StatedDefaultsOf(market.HasData, applied.IsSaved)]);
    }

    static ActivityMark MarkFor(ActivityState state) =>
        new(state.IsBookmarked, state.IsDismissed, state.SnoozedUntil, state.CompletedOccurrence?.Value, state.DismissalReason is not null);

    /// <summary>
    /// One sentence for each default that replaced an empty input in the headline, shown beside it.
    /// </summary>
    internal static IEnumerable<string> StatedDefaultsOf(bool hasMarketData, bool preferencesSaved)
    {
        if (!hasMarketData)
        {
            yield return "With no auction scan, auction prices stay unknown and crafts are compared against vendor prices only.";
        }

        if (!preferencesSaved)
        {
            yield return "With no saved planning preferences, the default goals and limits rank the actions.";
        }
    }

    static MarketState MarketOf(string key, IEnumerable<SourceHealth> health, DateTimeOffset now)
    {
        var sources = health.Where(source => source.MarketKey.Value == key && source.LastDataAt is not null).ToArray();
        if (sources.Length == 0)
        {
            return new(key, false, false, null, false);
        }

        var dataAt = sources.Max(source => source.LastDataAt);

        // A market counts as fixture only while no real source delivered it.
        return new(key, true, sources.All(source => source.IsFixture), dataAt, dataAt < now - CandidateSources.MarketHorizon);
    }

    static async Task<IReadOnlyDictionary<int, ItemPriceQuote>> QuotesOf(IItemPriceLookup[] lookups, string key, IEnumerable<int> itemIds)
    {
        var ids = itemIds.Distinct().ToArray();
        var quotes = new Dictionary<int, ItemPriceQuote>();
        if (ids.Length == 0)
        {
            return quotes;
        }

        foreach (var lookup in lookups)
        {
            foreach (var (itemId, quote) in await lookup.GetQuotes(key, ids))
            {
                quotes.TryAdd(itemId, quote);
            }
        }

        return quotes;
    }

    static AppliedPreferences Apply(PlanningPreferences preferences, bool isSaved) => new(
        Objectives.All.Contains(preferences.Objective) ? preferences.Objective : Objectives.Balanced,
        Math.Clamp(preferences.AvailableMinutes, PlanningPreferences.MinimumMinutes, PlanningPreferences.MaximumMinutes),
        preferences.ReserveCopper?.Value ?? 0,
        preferences.MaxRisk,
        preferences.AvoidedKinds,
        preferences.PreferredKinds,
        preferences.GoldWeight,
        preferences.ProgressWeight,
        preferences.RiskWeight,
        preferences.PreferenceWeight,
        isSaved,
        preferences.DemoteContentAffected);

    // Why the next action ranks above the two after it: the score term that differs most, in each direction.
    static IEnumerable<string> Compare(RankedActivity hero, IEnumerable<RankedActivity> others)
    {
        foreach (var other in others)
        {
            var differences = hero.Components
                .Join(other.Components, component => component.Name, component => component.Name, (mine, theirs) => (mine.Name, Difference: mine.Contribution - theirs.Contribution))
                .OrderByDescending(pair => pair.Difference)
                .ThenBy(pair => pair.Name, StringComparer.Ordinal)
                .ToArray();
            if (differences.Length == 0)
            {
                continue;
            }

            var lead = differences[0];
            yield return lead.Difference > 0
                ? string.Create(CultureInfo.InvariantCulture, $"Ahead of \"{other.Title}\" mainly on {lead.Name} (+{lead.Difference:0.00} of a score of {hero.Score:0.00} against {other.Score:0.00}).")
                : string.Create(CultureInfo.InvariantCulture, $"Scores the same as \"{other.Title}\" ({hero.Score:0.00}); the narrower range, the shorter time and then the key decide.");
        }
    }
}
