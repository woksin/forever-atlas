using Cratis.Arc.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using ForeverAtlas.Market.Sources.Health;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>
/// Loads or refreshes market data from one registered provider. Loading the offline fixture is this command with the fixture's provider id.
/// </summary>
[Command]
public record RefreshMarketData(ProviderId ProviderId)
{
    [Unprotected("Provider health across all markets is a cooldown snapshot; the refresh allowance independently gates external calls.")]
    public Task<(MarketRefreshOutcome, IEnumerable<EventForEventSourceId>)> Handle(MarketProviderRegistry registry, TimeProvider clock, IReadModels? models = null) =>
        Refresh(registry, clock, [], models, CancellationToken.None);

    internal async Task<(MarketRefreshOutcome, IEnumerable<EventForEventSourceId>)> Refresh(MarketProviderRegistry registry, TimeProvider clock,
        SourceHealth[] pending, IReadModels? models, CancellationToken token)
    {
        var provider = registry.Find(ProviderId);
        if (provider is null)
        {
            return (MarketRefreshOutcome.Refused(FailureClasses.UnknownProvider), []);
        }

        // A disabled source is never called, and refusing it is not a fact about the source worth recording.
        if (!provider.Descriptor.Policy.Enabled)
        {
            return (MarketRefreshOutcome.Refused(FailureClasses.Disabled), []);
        }

        if (provider is not IMarketDiscovery discovery || provider is not IMarketSnapshots snapshots)
        {
            return (MarketRefreshOutcome.Refused(FailureClasses.NotSupported), []);
        }

        var allowance = ProviderId.Value == AuctionHouseTkProvider.Id ? registry.Allowance : null;
        if (allowance is not null && await TooSoon(models, clock, token)) return (MarketRefreshOutcome.Refused(FailureClasses.RefreshCooldown), []);
        using var attempt = allowance?.TryStart();
        if (allowance is not null && attempt is null) return (MarketRefreshOutcome.Refused(FailureClasses.RefreshCooldown), []);

        var now = clock.GetUtcNow();
        var markets = await discovery.DiscoverMarkets(now, token);
        token.ThrowIfCancellationRequested();
        if (!markets.IsSuccess)
        {
            return (MarketRefreshOutcome.Refused(markets.FailureClass!),
                [Failed(MarketKey.NotSet, string.Empty, markets.FailureClass!, markets.Reason!, clock.GetUtcNow())]);
        }

        var targets = RefreshTargets.Select(provider.Descriptor, markets.Value!, pending);
        return await Fetch(snapshots, targets, (clock, now), token);
    }

    async Task<bool> TooSoon(IReadModels? models, TimeProvider clock, CancellationToken token)
    {
        if (models is null) return false;
        var health = await models.Current<SourceHealth>(row => row.ProviderId == ProviderId).WaitAsync(token);
        return RefreshRetry.ManualRetryAtFor(health) > clock.GetUtcNow();
    }

    async Task<(MarketRefreshOutcome, IEnumerable<EventForEventSourceId>)> Fetch(IMarketSnapshots snapshots, RefreshTargets targets,
        (TimeProvider Clock, DateTimeOffset StartedAt) timing, CancellationToken token)
    {
        var (descriptor, markets, missing) = targets;
        var (clock, now) = timing;
        var outcome = new MarketRefreshOutcome(missing.Length == 0, 0, 0, 0, 0, missing.Length == 0 ? null : FailureClasses.NoData);
        var events = missing.Select(row => Failed(row.MarketKey, row.ProviderMarketKey, FailureClasses.NoData,
            "The market is no longer in the provider's configured discovery results.", now)).ToList();
        foreach (var market in markets)
        {
            var fetched = await snapshots.FetchSnapshots(market, now, token);
            token.ThrowIfCancellationRequested();
            if (!fetched.IsSuccess)
            {
                events.Add(Failed(market.Scope.Key, market.ProviderMarketKey, fetched.FailureClass!, fetched.Reason!, clock.GetUtcNow()));
                outcome = outcome with { Succeeded = false, FailureClass = fetched.FailureClass };
                continue;
            }

            var batch = MarketBatchValidation.Validate(fetched.Value!, clock.GetUtcNow());
            events.AddRange(MarketBatchTranslation.Translate(descriptor, batch));
            outcome = outcome with
            {
                Markets = outcome.Markets + 1,
                Items = outcome.Items + batch.Batch.Items.Count,
                Snapshots = outcome.Snapshots + batch.Batch.Items.Sum(item => item.Snapshots.Count),
                RejectedRows = outcome.RejectedRows + batch.RejectedRows
            };
        }

        return (outcome, events);
    }

    EventForEventSourceId Failed(MarketKey marketKey, string providerMarketKey, string failureClass, string reason, DateTimeOffset now) =>
        new(MarketSourceId.For(ProviderId, marketKey), new MarketRefreshFailed(ProviderId, marketKey, providerMarketKey, failureClass, reason, now));
}

public class RefreshMarketDataValidator : CommandValidator<RefreshMarketData>
{
    public RefreshMarketDataValidator()
    {
        RuleFor(command => command.ProviderId).NotNull().NotEqual(ProviderId.NotSet);
    }
}

/// <summary>
/// What a refresh did. A refresh that was refused or failed says why by failure class; it never reports partial numbers as complete.
/// </summary>
public record MarketRefreshOutcome(bool Succeeded, int Markets, int Items, int Snapshots, int RejectedRows, string? FailureClass)
{
    public static MarketRefreshOutcome Refused(string failureClass) => new(false, 0, 0, 0, 0, failureClass);
}
