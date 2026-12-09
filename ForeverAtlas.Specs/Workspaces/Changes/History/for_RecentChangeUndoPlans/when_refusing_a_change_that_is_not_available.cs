using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeUndoPlans;

/// <summary>
/// The legacy undo of the notes and the GDKP cash changes refused a superseded or changed entry with a reason code the
/// screen translates; every other stream change had the same words without a code. A contributed change keeps whichever its kind had.
/// </summary>
public class when_refusing_a_change_that_is_not_available : Specification
{
    static readonly DateTimeOffset _now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    readonly Plan _plan = new();
    RecentChangeRefusal? _codedSuperseded;
    RecentChangeRefusal? _codedChanged;
    RecentChangeRefusal? _codedTouched;
    RecentChangeRefusal? _plainSuperseded;
    RecentChangeRefusal? _goalSuperseded;
    RecentChangeRefusal? _codedExpired;

    async Task Because()
    {
        _codedSuperseded = await Refusal(UndoAvailability.Superseded, RecentChangeRefusals.Coded);
        _codedChanged = await Refusal(UndoAvailability.TargetGone, RecentChangeRefusals.Coded);
        _codedTouched = await Refusal(UndoAvailability.Available, RecentChangeRefusals.Coded, superseded: true);
        _plainSuperseded = await Refusal(UndoAvailability.Superseded, null);
        _goalSuperseded = await Refusal(UndoAvailability.Superseded, RecentChangeRefusals.GoalsAndWantedItems);
        _codedExpired = await Refusal(UndoAvailability.Expired, RecentChangeRefusals.Coded);
    }

    async Task<RecentChangeRefusal?> Refusal(UndoAvailability availability, RecentChangeRefusals? refusals, bool superseded = false)
    {
        var change = new ContributedChange(new(Guid.NewGuid()), 7, _now, "key", null, null, null, false, null, _ => availability, Refusals: refusals);
        return (await RecentChangeUndoPlans.Decide(new(_plan, change), _now, superseded)).Refusal;
    }

    [Fact]
    public void should_refuse_a_superseded_change_with_the_legacy_code() => _codedSuperseded!.Code.ShouldEqual("undoSuperseded");

    [Fact]
    public void should_refuse_a_changed_target_with_the_legacy_code() => _codedChanged!.Code.ShouldEqual("undoStateChanged");

    [Fact]
    public void should_refuse_a_change_a_later_one_touched_as_superseded() => _codedTouched!.Code.ShouldEqual("undoSuperseded");

    [Fact]
    public void should_refuse_without_a_code_when_the_kind_had_none() => _plainSuperseded.ShouldEqual(new RecentChangeRefusal(_codedSuperseded!.Message));

    [Fact]
    public void should_refuse_a_goal_change_without_a_code() => _goalSuperseded!.Code.ShouldBeNull();

    [Fact]
    public void should_refuse_an_expired_change_without_a_code_as_the_legacy_undo_did() => _codedExpired!.Code.ShouldBeNull();

    [Fact]
    public void should_never_ask_the_source_to_decide() => _plan.Decisions.ShouldEqual(0);

    sealed class Plan : IRecentChangeUndo
    {
        public int Decisions { get; private set; }

        public Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) => Task.FromResult<IEnumerable<ContributedChange>>([]);

        public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
        {
            Decisions++;
            return Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(([], null));
        }

        public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
        {
        }
    }
}
