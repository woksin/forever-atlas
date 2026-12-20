using ForeverAtlas.Addon.FarmPace;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Specs.Addon.FarmPace.for_FarmPaceExport;

public class when_summarizing_routes : Specification
{
    static readonly DateTimeOffset _now = new(2026, 1, 12, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(" ", "\t", "")]
    [InlineData("Lake", "LAKE", "Hills")]
    public void should_omit_unnamed_routes_and_routes_with_fewer_than_three_ended_sessions(string? first, string? second, string? third)
    {
        var unfinished = Session("Lake", 100) with { State = FarmSessionState.Active, EndedAt = null };
        var unpriced = Session("Lake", 100) with { RealizedCopperPerHour = null };
        FarmPaceExportController.Calculate([Session(first, 200), Session(second, 300), Session(third, 400), unfinished, unpriced], [], _now)
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData(new[] { 100, 200, 600 }, 200, 600)]
    [InlineData(new[] { 100, 200, 600, 800 }, 400, 800)]
    public void should_merge_route_names_case_insensitively_and_summarize_realized_rates(int[] rates, int expectedMedian, int expectedBest)
    {
        var versionId = Guid.NewGuid();
        var definition = new FarmRouteDefinition("Lake", "build", "start", "end", ["zone"], [], null,
            null, null, null, null, null, null, null, null);
        var route = new AuthoredFarmRoute(Guid.NewGuid(), versionId, [new(versionId, definition)]);
        var sessions = rates.Reverse().Select((rate, index) => index == 0
            ? Session(null, rate) with { AuthoredRouteVersionId = versionId }
            : Session(index % 2 == 0 ? "lake" : "LAKE", rate));
        FarmPaceExportController.Calculate(sessions, [route], _now).ShouldContainOnly(new FarmPaceRow("Lake", expectedBest, expectedMedian));
    }

    static FarmSessionView Session(string? route, long realized) => new(
        Guid.NewGuid(), Guid.NewGuid(), null, null, route, FarmSessionSource.Manual,
        FarmSessionState.Ended, _now.AddHours(-1), _now, null, 0, 3600, [], [], [],
        realized, 0, 0, realized, 100_000, 0, null, null, null, null, realized, 100_000);
}
