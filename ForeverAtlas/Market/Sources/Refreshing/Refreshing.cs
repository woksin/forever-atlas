using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>
/// Loads or refreshes market data from one registered provider. Loading the offline fixture is this command with the fixture's provider id.
/// </summary>
[Command]
public record RefreshMarketData(ProviderId ProviderId)
{
    public async Task<(MarketRefreshOutcome, IEnumerable<EventForEventSourceId>)> Handle(MarketProviderRegistry registry, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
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

        var events = new List<EventForEventSourceId>();
        var markets = await discovery.DiscoverMarkets(now, CancellationToken.None);
        if (!markets.IsSuccess)
        {
            events.Add(Failed(MarketKey.NotSet, string.Empty, markets.FailureClass!, markets.Reason!, now));
            return (MarketRefreshOutcome.Refused(markets.FailureClass!), events);
        }

        var outcome = new MarketRefreshOutcome(true, 0, 0, 0, 0, null);
        foreach (var market in markets.Value!)
        {
            var fetched = await snapshots.FetchSnapshots(market, now, CancellationToken.None);
            if (!fetched.IsSuccess)
            {
                events.Add(Failed(market.Scope.Key, market.ProviderMarketKey, fetched.FailureClass!, fetched.Reason!, now));
                outcome = outcome with { Succeeded = false, FailureClass = fetched.FailureClass };
                continue;
            }

            var batch = MarketBatchValidation.Validate(fetched.Value!, clock.GetUtcNow());
            events.AddRange(MarketBatchTranslation.Translate(provider.Descriptor, batch));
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
