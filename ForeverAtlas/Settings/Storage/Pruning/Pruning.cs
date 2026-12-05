using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Settings.Storage.Retention;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Settings.Storage.Pruning;

/// <summary>Stored rows of one kind, and those older than the retention cutoff.</summary>
/// <param name="Rows">All stored rows.</param>
/// <param name="Oldest">Oldest stored instant.</param>
/// <param name="Newest">Newest stored instant.</param>
/// <param name="Before">The cutoff: rows before it are past retention. Null when this kind is kept.</param>
/// <param name="PastRetention">Rows before the cutoff, which a prune would remove.</param>
public record PruneAgeCount(long Rows, DateTimeOffset? Oldest, DateTimeOffset? Newest, DateTimeOffset? Before, long PastRetention);

/// <summary>What one source has in the analytical store and what a prune would remove from it.</summary>
public record PruneSourcePreview(
    ProviderId ProviderId, string Name, bool IsFixture, MarketRetentionRule Rule, PruneAgeCount Raw, PruneAgeCount Hourly, PruneAgeCount Daily);

/// <summary>
/// A dry run of pruning the analytical market store: row counts by source and age. Reading it changes nothing.
/// <see cref="RowsToRemove"/> must be sent back with the prune, so a prune removes exactly what was shown.
/// </summary>
[ReadModel]
public record MarketPrunePreview(bool IsAvailable, DateTimeOffset PlannedAt, long RowsToRemove, PruneSourcePreview[] Sources)
{
    public static async Task<MarketPrunePreview> PreviewMarketPrune(
        MarketAnalyticsStore store, MarketProviderRegistry registry, IReadModels rm, TimeProvider clock, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (!store.IsAvailable) return new(false, now, 0, []);

        var saved = await rm.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value);
        SourceCounts[] counts;
        try
        {
            counts = await store.Count(provider => MarketRetention.RuleFor(saved, provider).PlanAt(now), cancellationToken);
        }
        catch (SqliteException)
        {
            return new(false, now, 0, []);
        }

        var sources = counts.Select(source =>
        {
            var rule = MarketRetention.RuleFor(saved, source.ProviderId);
            var plan = rule.PlanAt(now);
            var descriptor = registry.Descriptors.FirstOrDefault(candidate => candidate.Id == source.ProviderId);
            return new PruneSourcePreview(
                source.ProviderId, descriptor?.Name ?? source.ProviderId.Value, descriptor?.IsFixture ?? false, rule,
                Age(source.Raw, plan.RawBefore, source.RawOld), Age(source.Hourly, plan.HourlyBefore, source.HourlyOld), Age(source.Daily, plan.DailyBefore, source.DailyOld));
        }).ToArray();
        return new(true, now, counts.Sum(source => source.Removable), sources);
    }

    static PruneAgeCount Age(StoredRange all, DateTimeOffset? before, StoredRange old) => new(all.Rows, all.Oldest, all.Newest, before, old.Rows);
}

/// <summary>
/// Prunes the analytical market store by the saved retention. Requires the exact confirmation PRUNE and the row count
/// the preview showed. It removes rows only from <c>market.db</c>: observations past the raw window, after writing their
/// hourly and daily buckets, and buckets past their own windows. It cannot reach Chronicle events or any read model,
/// so goals, ledger rows and every other player-entered record are out of its reach by construction.
/// </summary>
[Command]
public record PruneMarketAnalytics(string Confirmation, long ExpectedRows)
{
    public const string RequiredConfirmation = "PRUNE";

    public async Task<Result<EventForEventSourceId, ValidationResult>> Handle(
        MarketAnalyticsStore store, IReadModels rm, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (Confirmation != RequiredConfirmation)
        {
            return ValidationResult.Error("The exact confirmation PRUNE is required.", [nameof(Confirmation)]);
        }

        if (!store.IsAvailable)
        {
            return ValidationResult.Error("The analytical market store is not available in this deployment. Nothing was pruned.");
        }

        if (ExpectedRows <= 0)
        {
            return ValidationResult.Error("Preview the prune first. There is nothing to prune.", [nameof(ExpectedRows)]);
        }

        var now = clock.GetUtcNow();
        var saved = await rm.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value);
        SourcePruned[]? pruned;
        try
        {
            pruned = await store.Prune(provider => MarketRetention.RuleFor(saved, provider).PlanAt(now), ExpectedRows, cancellationToken);
        }
        catch (Exception error) when (error is SqliteException or InvalidOperationException)
        {
            // The transaction rolled back.
            return ValidationResult.Error("The analytical market store could not be pruned. Nothing was removed.");
        }

        return pruned is null
            ? ValidationResult.Error("The stored data or the retention changed since the preview. Preview again. Nothing was removed.", [nameof(ExpectedRows)])
            : new EventForEventSourceId(MarketRetentionId.Installation, new MarketAnalyticsPruned(now, [.. pruned.Select(source =>
                new PrunedSource(source.ProviderId, source.RawRemoved, source.HourlyCreated, source.DailyCreated, source.HourlyRemoved, source.DailyRemoved))]));
    }
}

/// <summary>Rows removed from and buckets written to the analytical store for one source.</summary>
public record PrunedSource(ProviderId ProviderId, long RawRemoved, long HourlyCreated, long DailyCreated, long HourlyRemoved, long DailyRemoved);

/// <summary>
/// The analytical market store was pruned. No Chronicle event and no read model was removed.
/// </summary>
[EventType("market-analytics-pruned")]
public record MarketAnalyticsPruned(DateTimeOffset PrunedAt, PrunedSource[] Sources);
