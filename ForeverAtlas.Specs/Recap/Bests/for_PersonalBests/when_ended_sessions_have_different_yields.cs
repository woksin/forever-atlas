using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_ended_sessions_have_different_yields : Specification
{
    static readonly DateTimeOffset _ended = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly FarmSessionId _winner = FarmSessionId.New();
    FarmRateBest[] _records = [];

    void Because() => _records = PersonalBests.BestFarmRates([
        Session(_winner, _ended, 1_500),
        Session(FarmSessionId.New(), _ended.AddDays(1), 2_000, hours: 2),
        Session(FarmSessionId.New(), _ended.AddDays(2), 4_000, sample: true),
        Session(FarmSessionId.New(), null, 5_000)
    ], _ended.AddDays(2));

    [Fact] void should_keep_the_best_real_ended_rate_with_its_end_date() =>
        _records.Single().ShouldEqual(new FarmRateBest(_winner, null, _ended, 1_500));

    FarmSessionView Session(FarmSessionId id, DateTimeOffset? end, long copper, int hours = 1, bool sample = false) =>
        FarmSessionMath.ToView(new(id, _workspace, null, null, FarmSessionSource.Manual,
            end is null ? FarmSessionState.Active : FarmSessionState.Ended, (end ?? _ended).AddHours(-hours), end, null, 0,
            [], [new(FarmCashKind.RawGold, copper, end ?? _ended)], [], IsSample: sample));
}
