using ForeverAtlas.Forecasting.Backtests;
using ForeverAtlas.Market.Opportunities.Backtesting;
using ForeverAtlas.Market.Opportunities.Fixture;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Opportunities.Backtesting;

public class when_replaying_the_calibration_fixture : Specification
{
    static readonly OpportunityFixtureSource _source = new(new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { [OpportunityFixtureSource.EnabledSetting] = "true" }).Build());

    [Fact]
    public void should_compare_the_same_cutoffs_without_counting_missing_outcomes_as_sales()
    {
        var fixture = _source.Calibration!;
        var book = _source.Books.Single(book => book.Sample == fixture.Sample).Book;
        var outcomes = FixtureReplay.Run(fixture, book.Market, book.Item);
        var scorecard = FixtureReplay.Score(outcomes);
        (scorecard.Paired + scorecard.WarmingUp + scorecard.Unfilled + scorecard.MissingRealized).ShouldEqual(scorecard.Cutoffs);
        (scorecard.MissingRealized > 0 && scorecard.Unfilled > 0 && scorecard.WarmingUp > 0).ShouldBeTrue();
        scorecard.Improves.ShouldBeTrue();
        FixtureReplay.Score(outcomes.Where(row => row.Status == "Paired").Take(WalkForward.MinimumEvaluatedForVerdict - 1).ToArray())
            .Improves.ShouldBeFalse();
    }

    [Fact]
    public void should_use_the_current_book_to_buy_and_not_the_future_label_to_predict()
    {
        const int index = 12;
        var fixture = _source.Calibration!;
        var book = _source.Books.Single(book => book.Sample == fixture.Sample).Book;
        var before = FixtureReplay.Run(fixture, book.Market, book.Item)[index];
        var changed = fixture.Books.ToArray();
        changed[index + 1] = changed[index + 1] with { PriorPositionUnitsSold = 0 };
        var after = FixtureReplay.Run(fixture with { Books = changed }, book.Market, book.Item)[index];

        before.AcquiredUnits.ShouldEqual((long?)40);
        before.CostCopper.ShouldEqual((long?)320_000);
        var beforePair = before.SellThrough!;
        var afterPair = after.SellThrough!;
        beforePair.V1.ShouldEqual(afterPair.V1);
        beforePair.Replay.ShouldEqual(afterPair.Replay);
        afterPair.Actual.ShouldEqual(0m);
    }
}
