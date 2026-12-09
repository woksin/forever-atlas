using System.Reactive.Linq;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Valuation.CostBasis;

/// <summary>A weighted history of recorded acquisitions, not a cost assigned to a particular held stack.</summary>
[ReadModel]
public record ItemCostBasis(WorkspaceId WorkspaceId, int ItemId, string MarketKey, long? AverageUnitCopper,
    AcquisitionSourceSummary[] Sources, CostBasisAsk? Ask, long? LowMarginUnitCopper, long? HighMarginUnitCopper)
{
    public static ISubject<ItemCostBasis> CostBasisForItem(WorkspaceId workspaceId, ItemKey itemId, MarketKey marketKey,
        IReadModels models, TimeProvider clock)
    {
        var key = marketKey ?? Market.MarketKey.NotSet;
        var empty = new ItemCostBasis(workspaceId, itemId?.Value ?? 0, key.Value, null, [], null, null, null);
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId is null or { Value: <= 0 })
        {
            return Observable.Return(empty).AsLiveQuery();
        }

        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.FirstOrDefault(workspace => !workspace.IsDeleted)?.IsDemo)
            .DistinctUntilChanged()
            .Select(isDemo => isDemo is { } sample
                ? ObserveActive(empty, key, sample, models, clock)
                : Observable.Return(empty))
            .Switch().AsLiveQuery();
    }

    static IObservable<ItemCostBasis> ObserveActive(ItemCostBasis empty, MarketKey key, bool sample, IReadModels models, TimeProvider clock)
    {
        var workspaceId = empty.WorkspaceId;
        var costs = sample ? Observable.Return(empty) : LedgerStatement.ObserveWorkspace(workspaceId, models,
                (entries, sessions, trades, reconciliation, mail, journalator) =>
                {
                    var farmed = sessions.ToArray();
                    return (Lines: LedgerMath.Lines(entries, farmed, trades, reconciliation, mail, journalator), Sessions: farmed);
                })
            .CombineLatest(models.Observe<SavedPlan>(plan => plan.WorkspaceId == workspaceId), (ledger, plans) =>
                AcquisitionCosts.ForItem(empty, ledger.Lines, ledger.Sessions, plans));

        return key.Value.Length == 0 ? costs : costs.CombineLatest(ObserveAsk(empty, key, sample, models, clock), Mark);
    }

    static IObservable<CostBasisAsk?> ObserveAsk(ItemCostBasis item, MarketKey key, bool sample, IReadModels models, TimeProvider clock)
    {
        var id = MarketItemId.For(key, item.ItemId);
        var preferenceId = PriceSourcePreferenceId.For(item.WorkspaceId);
        return Observable.CombineLatest(
            models.Observe<ItemSourceObservations>(row => row.Id == id && row.MarketKey == key),
            models.Observe<PriceSourcePreference>(row => row.Id == preferenceId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (rows, preferences, _) => LatestAsk(rows.SelectMany(row => row.Sources), preferences.FirstOrDefault(), sample, clock.GetUtcNow()))
            .DistinctUntilChanged();
    }

    static CostBasisAsk? LatestAsk(IEnumerable<AuctionSourceObservation> sources, PriceSourcePreference? preference, bool sample, DateTimeOffset now)
    {
        var candidates = sources.Where(source => (!source.IsFixture || sample) && source.ObservedAt <= now &&
            source.FactType != FactTypes.Inferred && source.MinAskCopper is > 0 and <= AcquisitionCosts.MaxExactCopper &&
            source.Quantity is null or > 0).OrderBy(source => source.IsFixture).ThenByDescending(source => source.ObservedAt)
            .ThenBy(source => source.ProviderId.Value, StringComparer.Ordinal).ToArray();
        var selected = preference is null
            ? candidates.FirstOrDefault()
            : preference.Sources.Select(rule => candidates.FirstOrDefault(source => source.ProviderId == rule.ProviderId &&
                now - source.ObservedAt <= TimeSpan.FromHours(rule.MaxAgeHours))).FirstOrDefault(source => source is not null);

        if (selected?.MinAskCopper is not { } minimum) return null;
        var median = selected.MedianAskCopper is { } value && value >= minimum && value <= AcquisitionCosts.MaxExactCopper ? value : (long?)null;
        return new(minimum, median, selected.ProviderId.Value, selected.FactType, selected.ObservedAt,
            selected.IsFixture, now - selected.ObservedAt <= StalenessLimits.MarketFresh);
    }

    static ItemCostBasis Mark(ItemCostBasis basis, CostBasisAsk? ask) => basis with
    {
        Ask = ask,
        LowMarginUnitCopper = basis.AverageUnitCopper is { } cost && ask is { IsFresh: true, IsFixture: false }
            ? ask.MinimumUnitCopper - cost : null,
        HighMarginUnitCopper = basis.AverageUnitCopper is { } average && ask is { IsFresh: true, IsFixture: false, MedianUnitCopper: { } median }
            ? median - average : null
    };
}

public record AcquisitionSourceSummary(string Source, int Records, int UnpricedRecords, long? AverageUnitCopper);

public record CostBasisAsk(long MinimumUnitCopper, long? MedianUnitCopper, string Source, string FactType,
    DateTimeOffset ObservedAt, bool IsFixture, bool IsFresh);
