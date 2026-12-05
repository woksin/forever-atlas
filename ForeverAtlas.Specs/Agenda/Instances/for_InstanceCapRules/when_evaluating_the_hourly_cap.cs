using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.Instances.for_InstanceCapRules;

public class when_evaluating_the_hourly_cap : Specification
{
    static readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    static readonly WorkspaceId _workspace = new(new Guid("fcd1e883-abd4-42ee-80a0-e2c3b378d347"));
    static readonly CharacterId _character = new(new Guid("0b0d3a52-2d1b-4c7a-8f33-1d1d3f3a7a10"));

    static InstanceEntryLog LogOf(int? cap, params int[] minutesAgo) => new(
        InstanceTrackerId.For(_workspace), _workspace, cap, minutesAgo.Select(minutes => new LoggedInstanceEntry(_character, "Deadmines", _now.AddMinutes(-minutes))));

    [Fact]
    public void should_open_the_next_slot_when_the_oldest_counted_entry_ages_out() =>
        InstanceCapRules.Evaluate(_workspace, LogOf(null, 50, 40, 30, 20, 10), _now).NextSlotAt.ShouldEqual(_now.AddMinutes(10));

    [Fact]
    public void should_not_count_entries_older_than_an_hour() =>
        InstanceCapRules.Evaluate(_workspace, LogOf(null, 61, 60, 59), _now).EntriesInLastHour.ShouldEqual(1);

    [Fact]
    public void should_use_the_labelled_default_until_a_cap_is_set() =>
        InstanceCapRules.Evaluate(_workspace, LogOf(null, 5), _now).IsDefaultCap.ShouldBeTrue();

    [Fact]
    public void should_follow_the_players_cap_and_have_no_wait_below_it() =>
        InstanceCapRules.Evaluate(_workspace, LogOf(10, 50, 40, 30, 20, 10), _now).NextSlotAt.ShouldBeNull();
}
