using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Recap.Chapter;

internal static class ChapterActivity
{
    internal static ChapterRecap Build(ChapterSpan span, IEnumerable<LedgerLine> ledger, FarmSessionView[] farms,
        ChapterProgress progress, GoalHistory? history, GoalReachedEntry[] reached)
    {
        var cash = ledger.Where(line => LedgerMath.IsCounted(line) && span.Includes(line.At)).ToArray();
        // Imported sessions carry observed purse movement separately. Their ledger cash (including addon-entered costs) is typed.
        var cashBySource = cash.ToLookup(line => line.Origin is LedgerOrigin.AuctionMail or LedgerOrigin.Journalator);
        var cashByFarm = cash.Where(line => line.Origin == LedgerOrigin.FarmSession).ToLookup(line => line.OriginId);
        var farmsBySource = farms.Where(farm => !farm.IsSample).ToLookup(IsObserved);
        var (levelCoverage, levels) = progress.Levels();
        var (professionCoverage, professions) = progress.Professions();
        var (instanceCoverage, instances) = progress.Instances();
        var (reputationCoverage, reputation) = progress.Reputation();
        var typedGoals = TypedGoals(span, history?.Entries ?? [], reached);
        var observedGoals = ObservedGoals(span, history, reached);
        return new(Cash(span, cashBySource[true]), Cash(span, cashBySource[false]),
            Farming(span, farmsBySource[true], cashByFarm), Farming(span, farmsBySource[false], cashByFarm),
            levelCoverage, levels, professionCoverage, professions, instanceCoverage, instances, reputationCoverage, reputation,
            GoalSection(span, observedGoals), GoalSection(span, typedGoals.Where(row => row.Done).Select(row => row.Goal)),
            GoalSection(span, typedGoals.Where(row => !row.Done).Select(row => row.Goal)));
    }

    static ChapterCash Cash(ChapterSpan span, IEnumerable<LedgerLine> lines) =>
        new(span.Coverage(lines.Select(line => line.At)), [.. LedgerMath.ByCategory(lines)]);

    static bool IsObserved(FarmSessionView farm) => farm.Source != FarmSessionSource.Manual;

    static ChapterFarming Farming(ChapterSpan span, IEnumerable<FarmSessionView> farms, ILookup<Guid, LedgerLine> cashByFarm)
    {
        var records = farms.Where(farm => span.DayOf(farm.StartedAt) <= span.End &&
            (farm.EndedAt is { } end ? span.DayOf(end) >= span.Start : span.Includes(farm.StartedAt))).ToArray();
        // Pauses are stored as total inactive seconds, not a timestamped history. Do not prorate time at the boundary.
        var complete = records.Where(farm => farm.ActiveSeconds is not null && span.Includes(farm.StartedAt) &&
            farm.EndedAt is { } end && span.Includes(end > farm.StartedAt ? end.AddTicks(-1) : end)).ToArray();
        var dates = records.SelectMany(farm => farm.EndedAt is { } end ? new[] { farm.StartedAt, end } : [farm.StartedAt]);
        return new(span.Coverage(dates), complete.Length == 0 ? null : complete.Sum(farm => farm.ActiveSeconds!.Value),
            BestRoutes(complete, cashByFarm), BestLootSources(complete), records.Length != complete.Length);
    }

    static ChapterFarmRoute[] BestRoutes(IEnumerable<FarmSessionView> farms, ILookup<Guid, LedgerLine> cashByFarm) =>
        farms.Where(farm => !string.IsNullOrEmpty(farm.RouteName))
            .SelectMany(farm => cashByFarm[farm.Id.Value].Select(line => (Name: farm.RouteName!, line.SignedCopper)))
            .GroupBy(line => line.Name, StringComparer.Ordinal)
            .Select(group => new ChapterFarmRoute(group.Key, group.Sum(line => line.SignedCopper)))
            .OrderByDescending(route => route.NetCopper).ThenBy(route => route.Name, StringComparer.Ordinal).Take(3).ToArray();

    // Loot-window coin is separate evidence, not realized ledger cash or a valuation of unsold drops.
    static ChapterLootSource[] BestLootSources(IEnumerable<FarmSessionView> complete) =>
        complete.SelectMany(farm => farm.CoinMovement?.Rows ?? [])
            .Where(window => window.Kind == CoinWindowKind.Loot).SelectMany(window => window.LootSources ?? [])
            .Where(source => source.InCopper > 0)
            .GroupBy(source => LootSourceKind.Normalize(source.SourceKind)).Where(group => group.Key != "unknown")
            .Select(group => new ChapterLootSource(group.Key, group.Sum(source => source.InCopper)))
            .OrderByDescending(source => source.LootedCopper).ThenBy(source => source.Kind, StringComparer.Ordinal).Take(3).ToArray();

    static ChapterGoalSection GoalSection(ChapterSpan span, IEnumerable<ChapterGoal> goals)
    {
        var rows = goals.ToArray();
        return new(span.Coverage(rows.Select(goal => goal.At)), rows);
    }

    static ChapterGoal[] ObservedGoals(ChapterSpan span, GoalHistory? history, GoalReachedEntry[] reached)
    {
        var changes = history?.Entries ?? [];
        var account = (history?.Goals ?? [])
            .Concat(changes.SelectMany(change => change.PriorGoals)).ToLookup(goal => goal.Id.Value);
        var gold = (history?.GoldGoals?.Goals ?? [])
            .Concat(changes.Select(change => change.Gold?.Before).OfType<GoldGoal>()).ToLookup(goal => goal.Id.Value);
        return [.. reached.Where(entry => span.Includes(entry.ObservedAt)).OrderByDescending(entry => entry.ObservedAt)
            .Select(entry => new ChapterGoal(entry.Kind == GoalKind.Account ? account[entry.GoalId].FirstOrDefault()?.Name
                : gold[entry.GoalId].FirstOrDefault()?.Name, null, entry.ObservedAt))];
    }

    static (ChapterGoal Goal, bool Done)[] TypedGoals(ChapterSpan span, GoalHistoryEntry[] history, GoalReachedEntry[] reached)
    {
        var milestones = reached.ToLookup(entry => (entry.Kind, entry.GoalId));
        bool ReachedBy(GoalKind kind, Guid id, DateTimeOffset at) => milestones[(kind, id)].Any(entry => entry.ObservedAt <= at);
        return [.. history.Where(entry => !entry.Undone && entry.UndoOf is null && span.Includes(entry.At))
            .SelectMany(entry => entry switch
            {
                { Kind: GoalChangeKind.MarkedDone, GoalName: { } name } => [(new ChapterGoal(name, null, entry.At), true)],
                { Kind: GoalChangeKind.Archived } => entry.PriorGoals
                    .Where(goal => goal.MarkedDoneAt is null && !ReachedBy(GoalKind.Account, goal.Id.Value, entry.At))
                    .Select(goal => (new ChapterGoal(goal.Name, null, entry.At), false)),
                { Gold: { Before: { } before, After: null } gold } when !ReachedBy(GoalKind.Gold, gold.Id.Value, entry.At) =>
                    [(new ChapterGoal(before.Name, null, entry.At), false)],
                { Collection: { Before: { ManuallyAcquiredAt: null }, After: { ManuallyAcquiredAt: not null } } collection } =>
                    [(new ChapterGoal(null, collection.Id.Value, entry.At), true)],
                { Collection: { Before: { ManuallyAcquiredAt: null }, After: null } collection } =>
                    [(new ChapterGoal(null, collection.Id.Value, entry.At), false)],
                _ => Enumerable.Empty<(ChapterGoal Goal, bool Done)>()
            }).OrderByDescending(row => row.Item1.At)];
    }
}
