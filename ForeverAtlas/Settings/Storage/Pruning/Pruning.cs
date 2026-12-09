using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Settings.Storage.Retention;
using Microsoft.Data.Sqlite;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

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
/// <see cref="Token"/> must be sent back with the prune, so a prune removes exactly what was shown. It is empty when
/// there is nothing to remove, and it stops being valid at the next UTC midnight and when the application restarts.
/// </summary>
[ReadModel]
public record MarketPrunePreview(bool IsAvailable, DateTimeOffset PlannedAt, long RowsToRemove, string Token, PruneSourcePreview[] Sources)
{
    public static async Task<MarketPrunePreview> PreviewMarketPrune(
        MarketAnalyticsStore store, MarketProviderRegistry registry, IReadModels rm, TimeProvider clock, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (!store.IsAvailable) return new(false, now, 0, string.Empty, []);

        var saved = await rm.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value);
        SourceCounts[] counts;
        try
        {
            counts = await store.Count(provider => MarketRetention.RuleFor(saved, provider).PlanAt(now), cancellationToken);
        }
        catch (SqliteException)
        {
            return new(false, now, 0, string.Empty, []);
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
        var removable = counts.Sum(source => source.Removable);
        return new(true, now, removable, removable > 0 ? PruneConfirmation.TokenFor(saved, now, counts) : string.Empty, sources);
    }

    static PruneAgeCount Age(StoredRange all, DateTimeOffset? before, StoredRange old) => new(all.Rows, all.Oldest, all.Newest, before, old.Rows);
}

/// <summary>
/// Binds a prune to the preview the user confirmed. The token is a keyed hash over, per source: the retention rule, the
/// three cutoffs, how far the last prune reached, and for each set of rows to delete its count, oldest and newest instant
/// and checksum. The prune computes the same from the rows it counts inside its own write transaction, so it deletes
/// only when those are the rows that were shown.
/// The key lives in this process only. A token therefore cannot be made up by a caller, and it is void after a restart.
/// The cutoffs are starts of UTC days, so it is also void after midnight UTC.
/// </summary>
internal static class PruneConfirmation
{
    const char Field = '\u001f';
    static readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public static string TokenFor(MarketRetention? saved, DateTimeOffset now, SourceCounts[] counts)
    {
        var text = new StringBuilder();
        foreach (var source in counts.OrderBy(source => source.ProviderId.Value, StringComparer.Ordinal))
        {
            var rule = MarketRetention.RuleFor(saved, source.ProviderId);
            var plan = rule.PlanAt(now);
            text.Append(source.ProviderId.Value).Append(Field)
                .Append(Number(rule.RawDays)).Append(Field).Append(Number(rule.HourlyDays)).Append(Field).Append(Number(rule.DailyDays)).Append(Field)
                .Append(Instant(plan.RawBefore)).Append(Field).Append(Instant(plan.HourlyBefore)).Append(Field).Append(Instant(plan.DailyBefore)).Append(Field)
                .Append(Instant(source.PrunedThrough));
            foreach (var range in new[] { source.RawOld, source.HourlyOld, source.DailyOld })
            {
                text.Append(Field).Append(Number(range.Rows)).Append(Field).Append(Instant(range.Oldest)).Append(Field).Append(Instant(range.Newest))
                    .Append(Field).Append(Number(range.Checksum));
            }

            text.Append('\n');
        }

        return Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(text.ToString())));
    }

    public static bool Matches(string? token, MarketRetention? saved, DateTimeOffset now, SourceCounts[] counts) =>
        token is { Length: > 0 } &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(TokenFor(saved, now, counts)));

    static string Number(long? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "-";

    static string Instant(DateTimeOffset? value) => Number(value?.ToUnixTimeMilliseconds());
}

/// <summary>
/// Prunes the analytical market store by the saved retention. Requires the exact confirmation PRUNE and the token of the
/// preview that was shown; the token is checked against the stored rows inside the transaction that deletes them.
/// It removes rows only from <c>market.db</c>: observations past the raw window, after writing their
/// hourly and daily buckets, and buckets past their own windows. It cannot reach Chronicle events or any read model,
/// so goals, ledger rows and every other player-entered record are out of its reach by construction.
/// </summary>
[Command]
public record PruneMarketAnalytics(string Confirmation, string PreviewToken)
{
    public const string RequiredConfirmation = "PRUNE";

    [Unprotected("The delete is bound to the confirmed retention rule and rows by the preview token, rechecked inside the SQLite transaction that deletes them; a Chronicle append conflict cannot roll back that delete.")]
    public async Task<Result<EventForEventSourceId, ValidationResult>> Handle(
        MarketAnalyticsStore store, IReadModels rm, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (!store.IsAvailable)
        {
            return ValidationResult.Error("The analytical market store is not available in this deployment. Nothing was pruned.");
        }

        var now = clock.GetUtcNow();
        var saved = await rm.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value);
        SourcePruned[]? pruned;
        try
        {
            pruned = await store.Prune(
                provider => MarketRetention.RuleFor(saved, provider).PlanAt(now),
                counts => PruneConfirmation.Matches(PreviewToken, saved, now, counts),
                cancellationToken);
        }
        catch (Exception error) when (error is SqliteException or InvalidOperationException)
        {
            // The transaction rolled back.
            return ValidationResult.Error("The analytical market store could not be pruned. Nothing was removed.");
        }

        // A preview with nothing to remove has no token, so an accepted token always has rows behind it.
        return pruned is null or { Length: 0 }
            ? ValidationResult.Error("The stored data or the retention changed since the preview. Preview again. Nothing was removed.", [nameof(PreviewToken)])
            : new EventForEventSourceId(MarketRetentionId.Installation, new MarketAnalyticsPruned(now, [.. pruned.Select(source =>
                new PrunedSource(source.ProviderId, source.RawRemoved, source.HourlyCreated, source.DailyCreated, source.HourlyRemoved, source.DailyRemoved))]));
    }
}

public class PruneMarketAnalyticsValidator : CommandValidator<PruneMarketAnalytics>
{
    public PruneMarketAnalyticsValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(command => command.Confirmation).Equal(PruneMarketAnalytics.RequiredConfirmation)
            .WithMessage("The exact confirmation PRUNE is required.");
        RuleFor(command => command.PreviewToken).NotEmpty()
            .WithMessage("Preview the prune first. There is nothing to prune.");
    }
}

/// <summary>Rows removed from and buckets written to the analytical store for one source.</summary>
public record PrunedSource(ProviderId ProviderId, long RawRemoved, long HourlyCreated, long DailyCreated, long HourlyRemoved, long DailyRemoved);

/// <summary>
/// The analytical market store was pruned. No Chronicle event and no read model was removed.
/// </summary>
[OwnedBy(EventOwnership.Global)]
[EventType("market-analytics-pruned")]
public record MarketAnalyticsPruned(DateTimeOffset PrunedAt, PrunedSource[] Sources);
