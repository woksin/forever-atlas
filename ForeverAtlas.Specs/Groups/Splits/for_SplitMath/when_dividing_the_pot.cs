using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Costs;
using ForeverAtlas.Groups.Splits.Rules;

namespace ForeverAtlas.Specs.Groups.Splits.for_SplitMath;

public class when_dividing_the_pot : Specification
{
    [Theory]
    [InlineData(SplitWeighting.Equal, 33_335L, 33_334L, 1L)]
    [InlineData(SplitWeighting.TimePresent, 50_003L, 25_000L, 2L)]
    public void should_floor_each_share_and_give_the_remainder_to_the_banker(SplitWeighting weighting, long banker, long other, long remainder)
    {
        var split = SplitScenario.Create();
        var amounts = SplitMath.Calculate(split with { Rule = split.Rule with { Weighting = weighting } });
        amounts.Shares.ShouldEqual([banker, other, other]);
        amounts.RemainderCopper.ShouldEqual(remainder);
        amounts.UnsoldEstimateCopper.ShouldEqual(60);
    }

    [Theory]
    [InlineData(true, 835L, 83L)]
    [InlineData(false, 985L, 98L)]
    public void should_only_deduct_auction_charges_when_selected(bool deduct, long net, long cut)
    {
        var split = SplitScenario.Create(1000);
        var amounts = SplitMath.Calculate(split with
        {
            Rule = split.Rule with { DeductAuctionCharges = deduct, BankerCutPercent = 10 },
            Sales = [split.Sales[0] with { FeeCopper = 100, ReturnedDepositCopper = 75 }],
            Costs = [new(Guid.NewGuid(), SplitCostKind.LostDeposit, 50), new(Guid.NewGuid(), SplitCostKind.Repairs, 15)]
        });
        amounts.ReturnedDepositsCopper.ShouldEqual(75);
        amounts.NetCopper.ShouldEqual(net);
        amounts.BankerCutCopper.ShouldEqual(cut);
        (amounts.Shares.Sum() + amounts.BankerCutCopper + amounts.DeductionsCopper).ShouldEqual(1000L);
    }
}
