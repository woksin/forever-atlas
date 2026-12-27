using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

internal static class SalesAdvice
{
    const long SellThresholdCopper = 10_000;

    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, string marketKey, AccountSnapshot snapshot,
        IReadModels models, TimeProvider clock, bool isDemo, SourceOutages outages)
    {
        if (snapshot.Holdings.Count == 0) return [];
        var rows = await SellAdvice.Calculate(workspaceId, null, models, clock, allowFixture: isDemo);
        var available = rows.Select(row => WithoutFailedAuction(row, marketKey, outages)).OfType<SellAdvice>();
        return [.. SellingCandidates(available, marketKey, isDemo)];
    }

    static SellAdvice? WithoutFailedAuction(SellAdvice row, string marketKey, SourceOutages outages)
    {
        if (row.Auction is not { IsFixture: false } quote || !outages.Affects(marketKey, quote.Provider)) return row;

        // A vendor row can carry an auction comparison, but its proceeds use only the recorded vendor price.
        if (row.Decision == SellDecision.Vendor) return row with
        {
            Auction = null, AuctionUnitCopper = null, AfterCutCopper = null, SellThroughValue = null,
            Reasons = [SellReasons.VendorProceedsOnly()]
        };

        return row.Decision == SellDecision.Post || row.AuctionUnitCopper is not null || row.SellThroughValue is not null ? null : row;
    }

    static IEnumerable<ActivityCandidate> SellingCandidates(IEnumerable<SellAdvice> rows, string marketKey, bool demo) => rows
        .Where(row => row.Market == marketKey && (row.Decision is SellDecision.Post or SellDecision.Vendor) && row.ProceedsCopper > 0)
        .GroupBy(row => (row.CharacterId, row.ItemId, row.Decision, Fixture: row.Auction?.IsFixture == true || demo))
        .Select(group => SellingCandidate(group.OrderBy(row => row.StackNumber).ToArray(), group.Key.Fixture))
        .OfType<ActivityCandidate>()
        .OrderByDescending(candidate => candidate.Gold!.MidCopper)
        .ThenBy(candidate => candidate.Key, StringComparer.Ordinal)
        .Take(WorkspaceAdvice.MaxPerSource);

    static ActivityCandidate? SellingCandidate(SellAdvice[] stacks, bool fixture)
    {
        var total = stacks.Sum(row => (decimal)row.ProceedsCopper!.Value);
        if (total is <= SellThresholdCopper or > SellValuation.MaxSafeCopper) return null;

        var row = stacks[0];
        var post = row.Decision == SellDecision.Post;
        var proceeds = (long)total;
        var deposit = DepositFor(row, stacks.Length);
        if (deposit > SellValuation.MaxSafeCopper) return null;
        var outlet = post ? "post" : "vendor";
        return new(
            $"sell:{row.CharacterId.Value:N}:{row.ItemId}:{outlet}", ActivityKinds.Sell, "Sell or keep",
            $"{(post ? "Post" : "Vendor")} {stacks.Length} {(stacks.Length == 1 ? "stack" : "stacks")} of {row.ItemName}: {proceeds}c in known estimates",
            post ? "SELL_STACKS_POST" : "SELL_STACKS_VENDOR", string.Join(" ", stacks.SelectMany(stack => stack.Reasons).Select(reason => reason.Text).Distinct()),
            FormattableString.Invariant($"{stacks.Length}:{proceeds}:{row.Auction?.ObservedAt.UtcTicks}:{stacks.Max(stack => stack.StockObservedAt)?.UtcTicks}"),
            5, post ? AdvisorConfidence.Estimated : AdvisorConfidence.Manual)
        {
            CharacterId = row.CharacterId,
            CharacterName = row.CharacterName,
            Gold = SaleRange(post, (long)deposit, proceeds),
            CostCopper = (long)deposit,
            Risk = post ? 0.1 : 0.05,
            RiskReason = post ? "A listing may not sell; its deposit can be lost." : "Vendor and stock evidence should be checked in game.",
            Evidence = SaleEvidence(stacks, fixture),
            Assumptions = ["Only stack decisions with known net proceeds are counted; keep and unknown rows are excluded. The total must exceed 1 gold.", WorkspaceAdvice.TimeAssumption],
            ClaimKeys = [$"item:{row.ItemId}:disposition", $"reagent:{row.ItemId}"],
            ItemId = row.ItemId,
            HasPlayerText = true,
            Link = "/market?tab=sell"
        };
    }

    static decimal DepositFor(SellAdvice row, int stackCount) =>
        row.Decision == SellDecision.Post ? (decimal)(row.Fees?.DepositCopper ?? 0) * stackCount : 0;

    static GoldRange SaleRange(bool post, long deposit, long proceeds) => new(-deposit, proceeds, proceeds, post
        ? "Low: no sale and the recorded deposits are lost. Middle and high: after-cut proceeds less recorded deposits. None are realized proceeds."
        : "Low: no sale. Middle and high: proceeds at the recorded vendor price. None are realized proceeds.");

    static EvidenceRef[] SaleEvidence(SellAdvice[] stacks, bool fixture)
    {
        var first = stacks[0];
        var facts = stacks.GroupBy(stack => (stack.Location, stack.StockSource, stack.StockObservedAt))
            .Select(group => new EvidenceRef(group.Key.StockSource ?? "Inventory", fixture ? FactTypes.Fixture : FactTypes.Observed,
                $"{group.Count()} eligible stack(s), {group.Sum(row => (long)row.Quantity)} units in {group.Key.Location}.", group.Key.StockObservedAt, fixture)).ToList();
        if (first.Auction is { } quote)
            facts.Add(new(quote.Provider, quote.IsFixture ? FactTypes.Fixture : quote.FactType,
                $"{first.Market}: {quote.Confidence} confidence, ask {quote.AskCopper?.ToString() ?? "unknown"}c; reference {quote.ReferenceCopper?.ToString() ?? "unknown"}c ({quote.ReferenceMethod}).", quote.ObservedAt, quote.IsFixture));
        if (first.Fees is { } fees)
            facts.Add(new(fees.Source, FactTypes.Manual, $"Recorded cut: {fees.CutBasisPoints} bps; deposit loss: {fees.DepositCopper?.ToString() ?? "unknown"}c per stack.", fees.RecordedAt, false));
        if (first.Vendor is { } vendor)
            facts.Add(new(vendor.Source, FactTypes.Manual, $"Recorded vendor price: {vendor.UnitCopper}c per unit.", vendor.RecordedAt, false));
        return [.. facts];
    }
}
