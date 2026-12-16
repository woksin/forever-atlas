using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes.Ranking;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.Routes.for_FarmRouteLearning;

public class when_ranking_a_routes_measured_paces : Specification
{
    const string RouteId = "sample-hollow-mine-loop";

    [Fact]
    public void should_show_interpolated_observed_quartiles_from_four_rated_sessions()
    {
        var ranking = RankRoute(Session(700_000), Session(100_000), Session(1_100_000),
            Session(null) with { RealizedCopperPerHour = 300_000 });

        ranking.PaceRange.ShouldEqual(new FarmRoutePaceRange(250_000, 500_000, 800_000));
    }

    [Fact]
    public void should_keep_only_the_blended_estimate_below_four_qualifying_sessions()
    {
        var ranking = RankRoute(Session(700_000), Session(100_000), Session(300_000),
            Session(900_000) with { RouteId = "sample-marsh-herb-circuit" },
            Session(900_000) with { State = FarmSessionState.Active, EndedAt = null },
            Session(900_000) with { ActiveSeconds = 599 },
            Session(900_000) with { IsSample = true },
            Session(null) with { RealizedCopperPerHour = null });

        (ranking.PaceRange, ranking.EstimateCopperPerHour).ShouldEqual(((FarmRoutePaceRange?)null, 252_000L));
    }

    static FarmRouteRanking RankRoute(params FarmSessionView[] sessions) =>
        FarmRouteLearning.Rank(sessions).Single(route => route.RouteId.Value == RouteId);

    static FarmSessionView Session(long? expected) => new(
        FarmSessionId.New(), WorkspaceId.NotSet, null, RouteId, null, FarmSessionSource.Manual, FarmSessionState.Ended,
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddMinutes(10), null, 0, 600, [], [], [],
        RawGoldCopper: 0, SalesCopper: 0, CostsCopper: 0, RealizedNetCopper: 0, ProvisionalLootCopper: null,
        UnpricedLootLines: 0, ValuedAtEndCopper: null, ValuedAtEndAt: null, LatestValuedAt: null,
        PriceTableVersion: null, RealizedCopperPerHour: 0, ExpectedCopperPerHour: expected);
}
