using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.History;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.Timers.History.for_TimerHistory;

public class when_a_timer_is_set_outside_a_reconciliation : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    TimerHistory _history = null!;

    void Because()
    {
        var timer = new TimerId(Guid.NewGuid());
        var context = EventContext.EmptyWithEventSourceId(timer) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = 4 };
        _history = TimerHistory.Reduce(
            new CharacterTimerSet(_workspace, CharacterId.New(), TimerKind.Other, "Salt", null, DateTimeOffset.UnixEpoch.AddDays(3), TimerSource.Manual), null, context)!;
    }

    [Fact] void should_list_no_change() => _history.Entries.ShouldBeEmpty();
    [Fact] void should_keep_the_timer_so_a_listed_change_goes_stale() => _history.Current!.Label.ShouldEqual("Salt");
    [Fact] void should_belong_to_the_workspace() => _history.WorkspaceId.ShouldEqual(_workspace);
}
