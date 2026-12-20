using ForeverAtlas.Groups.Splits.Rules;

namespace ForeverAtlas.Groups.Splits;

internal record SplitAmounts(long GrossCopper, long FeesCopper, long ReturnedDepositsCopper, long LostDepositsCopper,
    long CostsCopper, long DeductionsCopper, long NetCopper, long BankerCutCopper, long RemainderCopper, long UnsoldEstimateCopper,
    bool Ready, long[] Shares);

internal static class SplitMath
{
    internal static SplitAmounts Calculate(GroupSplit split)
    {
        var gross = split.Sales.Sum(sale => sale.GrossCopper);
        var fees = split.Sales.Sum(sale => sale.FeeCopper);
        var returnedDeposits = split.Sales.Sum(sale => sale.ReturnedDepositCopper);
        var lostDeposits = split.Costs.Where(cost => cost.IsLostDeposit).Sum(cost => cost.Copper);
        var costs = split.Costs.Where(cost => !cost.IsLostDeposit).Sum(cost => cost.Copper);
        var deductions = costs + (split.Rule.DeductAuctionCharges ? fees + lostDeposits : 0);
        var net = gross - deductions;
        var available = Math.Max(0, net);
        var weights = split.Seats.Select(seat => split.Rule.Weighting == SplitWeighting.Equal ? 1L : seat.Minutes).ToArray();
        var totalWeight = weights.Sum();
        var ready = totalWeight > 0;
        var cut = ready ? available * split.Rule.BankerCutPercent / 100 : 0;
        var pool = available - cut;
        var shares = ready ? weights.Select(weight => pool * weight / totalWeight).ToArray() : new long[weights.Length];
        var remainder = ready ? pool - shares.Sum() : 0;
        if (ready) shares[0] += remainder;
        var sold = split.Sales.GroupBy(sale => sale.ItemId).ToDictionary(group => group.Key, group => group.Sum(sale => sale.Quantity));
        var estimate = split.Items.Sum(item => item.EstimateUnitCopper * (item.Quantity - sold.GetValueOrDefault(item.ItemId)));
        return new(gross, fees, returnedDeposits, lostDeposits, costs, deductions, net, cut, remainder, estimate, ready, shares);
    }
}
