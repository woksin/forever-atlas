using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.Sessions.Journal.for_FarmSessionMath;

public class when_reading_running_yield : Specification
{
    [Fact]
    public void should_add_recorded_net_cash_and_only_the_priced_unsold_loot()
    {
        var session = Session() with
        {
            Loot = [new(900001, "Coarse Cloth", 3, 1), new(900010, "Grey Trinket", 1, 0), new(900011, "Bound Relic", 1, 0)],
            Cash =
            [
                new(FarmCashKind.RawGold, 10000, DateTimeOffset.UnixEpoch),
                new(FarmCashKind.Sale, 600, DateTimeOffset.UnixEpoch),
                new(FarmCashKind.Cost, 1000, DateTimeOffset.UnixEpoch)
            ]
        };

        FarmSessionMath.ToView(session).RunningYield.ShouldEqual(new RunningFarmYield(12517, true, true, 60));
    }

    [Fact]
    public void should_not_treat_unpriced_loot_as_a_zero_gain()
    {
        var session = Session() with { Loot = [new(900011, "Bound Relic", 1, 0)] };

        FarmSessionMath.ToView(session).RunningYield.ShouldEqual(new RunningFarmYield(null, false, true, 60));
    }

    [Fact]
    public void should_not_show_a_running_estimate_for_a_finished_session()
    {
        var session = Session() with { State = FarmSessionState.Ended, EndedAt = DateTimeOffset.UnixEpoch.AddMinutes(2) };

        FarmSessionMath.ToView(session).RunningYield.ShouldBeNull();
    }

    static FarmSession Session() => new(FarmSessionId.New(), WorkspaceId.New(), null, null, FarmSessionSource.Manual,
        FarmSessionState.Active, DateTimeOffset.UnixEpoch, null, null, 0, [], [], []);
}
