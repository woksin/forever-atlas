using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Settings.Storage.Pruning;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Storage.Retention;

/// <summary>
/// The one stream that holds the retention of analytical market data. Market observations belong to a market scope,
/// not to a workspace, so their retention is set once for the installation.
/// </summary>
public record MarketRetentionId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly MarketRetentionId Installation = new(Guid.Parse("5b0f3d1e-0a52-8f4c-9c1b-6d2e7a3f9b10"));
}

/// <summary>
/// How long one source's analytical data is kept at each resolution, counted in whole UTC days before today.
/// </summary>
/// <param name="ProviderId">The source.</param>
/// <param name="RawDays">Single observations are kept this long.</param>
/// <param name="HourlyDays">Hourly minimum/median/maximum/count buckets are kept this long.</param>
/// <param name="DailyDays">Daily buckets are kept this long, or null to keep them.</param>
public record MarketRetentionRule(ProviderId ProviderId, int RawDays, int HourlyDays, int? DailyDays)
{
    public const int MinimumRawDays = 7;
    public const int MaximumDays = 3650;
    public const int DefaultRawDays = 90;
    public const int DefaultHourlyDays = 365;

    /// <summary>
    /// The default keeps single observations for the whole forecast data window, so a forecast changes only when the user shortens it.
    /// </summary>
    /// <param name="providerId">The source.</param>
    /// <returns>The default rule: 90 days raw, 365 days hourly, daily kept.</returns>
    public static MarketRetentionRule Default(ProviderId providerId) => new(providerId, DefaultRawDays, DefaultHourlyDays, null);

    public bool IsValid() =>
        RawDays is >= MinimumRawDays and <= MaximumDays &&
        HourlyDays >= RawDays && HourlyDays <= MaximumDays &&
        (DailyDays is null || (DailyDays >= HourlyDays && DailyDays <= MaximumDays));

    /// <summary>The cutoffs at an instant. All are starts of UTC days, so a day is aggregated as a whole.</summary>
    /// <param name="now">The instant of planning.</param>
    /// <returns>The plan.</returns>
    public PrunePlan PlanAt(DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        return new(ProviderId, today.AddDays(-RawDays), today.AddDays(-HourlyDays), DailyDays is { } days ? today.AddDays(-days) : null);
    }
}

/// <summary>
/// Sets the retention of analytical market data per source for this installation, or restores the default.
/// Saving does not remove data immediately. The next scheduled or confirmed manual prune applies the rule.
/// </summary>
[Command]
public record SetMarketRetention(bool UseDefault, MarketRetentionRule[] Sources)
{
    public Result<MarketRetentionId, ValidationResult> Provide(MarketProviderRegistry registry)
    {
        if (UseDefault) return MarketRetentionId.Installation;

        var known = registry.Descriptors.Select(source => source.Id).ToHashSet();
        var valid = Sources.All(rule => known.Contains(rule.ProviderId));
        return valid
            ? MarketRetentionId.Installation
            : ValidationResult.Error(InvalidSources, [nameof(Sources)]);
    }

    public EventForEventSourceId Handle(MarketRetentionId id) => new(id, new MarketRetentionChanged(UseDefault, UseDefault ? [] : Sources));

    internal static string InvalidSources =>
        $"Give each known source once: raw {MarketRetentionRule.MinimumRawDays} to {MarketRetentionRule.MaximumDays} days, hourly at least as long as raw, and daily at least as long as hourly or kept.";
}

public class SetMarketRetentionValidator : CommandValidator<SetMarketRetention>
{
    public SetMarketRetentionValidator()
    {
        RuleFor(command => command.Sources).Must(sources => sources is { Length: > 0 } &&
            sources.All(rule => rule is not null && rule.IsValid()) && sources.DistinctBy(rule => rule.ProviderId).Count() == sources.Length)
            .WithMessage(SetMarketRetention.InvalidSources)
            .When(command => !command.UseDefault);
    }
}

[OwnedBy(EventOwnership.Global)]
[EventType("market-retention-changed")]
public record MarketRetentionChanged(bool UseDefault, MarketRetentionRule[] Sources);

/// <summary>
/// The saved retention and the last confirmed manual prune. No row means the default applies.
/// </summary>
[ReadModel]
public record MarketRetention(MarketRetentionId Id, MarketRetentionRule[] Sources, DateTimeOffset? LastPrunedAt, long LastPrunedRows)
{
    public static ISubject<IEnumerable<MarketRetention>> MarketRetentionForInstallation(IReadModels rm) =>
        rm.Observe<MarketRetention>(retention => retention.Id == MarketRetentionId.Installation);

    public static MarketRetention Reduce(MarketRetentionChanged changed, MarketRetention? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), changed.UseDefault ? [] : changed.Sources, current?.LastPrunedAt, current?.LastPrunedRows ?? 0);

    public static MarketRetention Reduce(MarketAnalyticsPruned pruned, MarketRetention? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), current?.Sources ?? [], pruned.PrunedAt,
            pruned.Sources.Sum(source => source.RawRemoved + source.HourlyRemoved + source.DailyRemoved));

    /// <summary>The rule of one source: the saved one, otherwise the default.</summary>
    /// <param name="saved">The saved retention, if any.</param>
    /// <param name="providerId">The source.</param>
    /// <returns>The rule that applies.</returns>
    internal static MarketRetentionRule RuleFor(MarketRetention? saved, ProviderId providerId) =>
        saved?.Sources?.FirstOrDefault(rule => rule.ProviderId == providerId) ?? MarketRetentionRule.Default(providerId);
}

/// <summary>One source whose retention can be set, with the rule that currently applies.</summary>
[ReadModel]
public record MarketRetentionOption(ProviderId ProviderId, MarketProviderName Name, bool IsFixture, MarketRetentionRule Rule, bool IsDefault)
{
    public static async Task<IEnumerable<MarketRetentionOption>> MarketRetentionOptions(MarketProviderRegistry registry, IReadModels rm)
    {
        var saved = await rm.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value);
        return [.. registry.Descriptors
            .OrderBy(source => source.IsFixture).ThenBy(source => source.Name, StringComparer.Ordinal)
            .Select(source => new MarketRetentionOption(
                source.Id, new(source.Name), source.IsFixture, MarketRetention.RuleFor(saved, source.Id),
                saved?.Sources?.Any(rule => rule.ProviderId == source.Id) != true))];
    }
}
