using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Personal;

namespace ForeverAtlas.Market.Opportunities.Ranking;

internal sealed record RankingMetrics(long BaseGain, long ConservativeGain, long OptimisticGain, long BaseCashDelta,
    long Residual, decimal? CashRecoveryHours, decimal? ActiveHours, int EvidenceQuality)
{
    internal const decimal RiskAversion = 1.5m;
    internal decimal WorstLoss => Math.Max(0m, -(decimal)ConservativeGain);
    internal decimal Score => BaseGain - RiskAversion * WorstLoss;

    internal static RankingMetrics? From(PositionEvaluation? evaluation, int evidenceQuality)
    {
        if (evaluation?.Valuation is not { } valuation) return null;
        var downside = valuation.Outcomes.Single(outcome => outcome.Kind == ScenarioKind.Collapse);
        var basis = valuation.Outcomes.Single(outcome => outcome.Kind == ScenarioKind.Base);
        var upside = valuation.Outcomes.Single(outcome => outcome.Kind == ScenarioKind.Optimistic);
        return new(basis.EconomicGainCopper, downside.EconomicGainCopper, upside.EconomicGainCopper,
            basis.CashDeltaCopper, basis.ResidualCopper, null, null, evidenceQuality);
    }
}

// A null lot ID claims the entire modeled depth for an item (divisible or unidentified lots).
internal readonly record struct DepthUse(MarketItemId Item, string? LotId)
{
    internal bool Overlaps(DepthUse other) => Item == other.Item && (LotId is null || other.LotId is null || LotId == other.LotId);
}

internal sealed record PortfolioOffer(string Id, MarketItemId Item, CharacterId? Character, bool Speculative,
    long? CashCopper, RankingMetrics? Metrics, OpportunityStatus Eligibility, OwnedStockUse[] Stock, DepthUse[] Depth, string[] Cooldowns);

internal enum PortfolioExclusion
{
    None, UnknownCapital, GatesUnresolved, MetricsUnknown, NonPositive, Dominated, AlternativeSelected,
    SharedCapital, SharedLoss, SharedStock, SharedDepth, SharedCooldown, PortfolioGates
}

internal sealed record PortfolioDecision(PortfolioOffer Offer, int? Rank, int? Selection, PortfolioExclusion Exclusion);

/// <summary>Greedy V1: fixed, independently modeled sizes; shared resources can only shrink after a selection.</summary>
internal static class PortfolioSelection
{
    internal static PortfolioDecision[] Select(IReadOnlyList<PortfolioOffer> offers, decimal? spendable, decimal? lossCap,
        Func<CharacterId, int, long?> freeStock, Func<PortfolioOffer, PortfolioCash, bool> gatesStillPass)
    {
        var ordered = offers.Where(offer => InitialExclusion(offer) == PortfolioExclusion.None)
            .OrderByDescending(offer => offer.Metrics!.Score)
            .ThenByDescending(offer => offer.Metrics!.ConservativeGain)
            .ThenBy(offer => offer.Metrics!.CashRecoveryHours ?? decimal.MaxValue)
            .ThenByDescending(offer => offer.Metrics!.EvidenceQuality)
            .ThenBy(offer => offer.CashCopper)
            .ThenBy(offer => offer.Id, StringComparer.Ordinal).ToArray();
        var allocation = new Allocation(spendable, lossCap, freeStock, gatesStillPass);
        var decisions = new List<PortfolioDecision>(offers.Count);
        int rank = 0;
        foreach (var offer in ordered)
        {
            if (ordered.Any(other => Dominates(other, offer)))
                decisions.Add(new(offer, null, null, PortfolioExclusion.Dominated));
            else
                decisions.Add(allocation.Consider(offer, ++rank));
        }
        decisions.AddRange(offers.Where(offer => InitialExclusion(offer) != PortfolioExclusion.None)
            .OrderBy(offer => offer.Id, StringComparer.Ordinal).Select(offer => new PortfolioDecision(offer, null, null, InitialExclusion(offer))));
        return [.. decisions];
    }

    static PortfolioExclusion InitialExclusion(PortfolioOffer offer) => (offer.CashCopper, offer.Eligibility, offer.Metrics) switch
    {
        (not >= 0, _, _) => PortfolioExclusion.UnknownCapital,
        (_, not OpportunityStatus.Available, _) => PortfolioExclusion.GatesUnresolved,
        (_, _, null) => PortfolioExclusion.MetricsUnknown,
        (_, _, { Score: <= 0 }) => PortfolioExclusion.NonPositive,
        _ => PortfolioExclusion.None
    };

    // Never prune a route which may still fit after somebody else consumes the apparently better route's inputs.
    static bool Dominates(PortfolioOffer better, PortfolioOffer worse)
    {
        if (!SameResources(better, worse)) return false;
        if (better.Metrics is not { ActiveHours: decimal activeA, CashRecoveryHours: decimal recoveryA } a ||
            worse.Metrics is not { ActiveHours: decimal activeB, CashRecoveryHours: decimal recoveryB } b) return false;
        int[] comparison = [a.BaseGain.CompareTo(b.BaseGain), a.ConservativeGain.CompareTo(b.ConservativeGain),
            Nullable.Compare(worse.CashCopper, better.CashCopper), activeB.CompareTo(activeA), recoveryB.CompareTo(recoveryA)];
        return a.EvidenceQuality >= b.EvidenceQuality && comparison.All(value => value >= 0) && comparison.Any(value => value > 0);
    }

    static bool SameResources(PortfolioOffer a, PortfolioOffer b) => (a.Item, a.Character, a.Speculative) == (b.Item, b.Character, b.Speculative) &&
        a.Stock.SequenceEqual(b.Stock) && a.Depth.SequenceEqual(b.Depth) && a.Cooldowns.SequenceEqual(b.Cooldowns);

    sealed class Allocation(decimal? spendable, decimal? lossCap, Func<CharacterId, int, long?> freeStock,
        Func<PortfolioOffer, PortfolioCash, bool> gatesStillPass)
    {
        readonly HashSet<MarketItemId> _items = [];
        readonly Dictionary<(CharacterId Character, int Item), decimal> _stock = [];
        readonly List<DepthUse> _depth = [];
        readonly HashSet<(CharacterId Character, string Group)> _cooldowns = [];
        readonly Dictionary<CharacterId, long> _characterCash = [];
        long _cash;
        long _speculative;
        decimal _loss;

        internal PortfolioDecision Consider(PortfolioOffer offer, int rank)
        {
            var cash = offer.CashCopper!.Value;
            var loss = offer.Metrics!.WorstLoss;
            var character = offer.Character;
            var stock = offer.Stock.GroupBy(use => use.ItemId, use => (decimal)use.Units)
                .Select(group => (Item: group.Key, Units: group.Sum())).ToArray();
            var exclusion = Exclusion();
            if (exclusion != PortfolioExclusion.None) return new(offer, rank, null, exclusion);

            _cash += cash;
            if (offer.Speculative) _speculative += cash;
            _loss += loss;
            if (character is not null)
            {
                _characterCash[character] = _characterCash.GetValueOrDefault(character) + cash;
                foreach (var use in stock) _stock[(character, use.Item)] = _stock.GetValueOrDefault((character, use.Item)) + use.Units;
                foreach (var group in offer.Cooldowns) _cooldowns.Add((character, group));
            }
            _items.Add(offer.Item);
            _depth.AddRange(offer.Depth);
            return new(offer, rank, _items.Count, PortfolioExclusion.None);

            PortfolioExclusion Exclusion()
            {
                if (_items.Contains(offer.Item)) return PortfolioExclusion.AlternativeSelected;
                if (!Fits(cash, _cash, Math.Min(spendable ?? 0, long.MaxValue))) return PortfolioExclusion.SharedCapital;
                if (!Fits(loss, _loss, lossCap ?? 0)) return PortfolioExclusion.SharedLoss;
                if (character is null || stock.Any(use => !StockFits(character, use.Item, use.Units))) return PortfolioExclusion.SharedStock;
                if (offer.Depth.Any(use => _depth.Any(use.Overlaps))) return PortfolioExclusion.SharedDepth;
                if (offer.Cooldowns.Any(group => _cooldowns.Contains((character, group)))) return PortfolioExclusion.SharedCooldown;
                return gatesStillPass(offer, new(_cash, _speculative, _characterCash.GetValueOrDefault(character)))
                    ? PortfolioExclusion.None : PortfolioExclusion.PortfolioGates;
            }
        }

        bool StockFits(CharacterId character, int item, decimal units) => units > 0 &&
            Fits(units, _stock.GetValueOrDefault((character, item)), freeStock(character, item) ?? 0);

        static bool Fits(decimal increment, decimal committed, decimal cap) => increment == 0 || increment + committed <= cap;
    }
}
