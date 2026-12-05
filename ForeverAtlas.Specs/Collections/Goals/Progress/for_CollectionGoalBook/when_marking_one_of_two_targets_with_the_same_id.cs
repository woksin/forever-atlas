using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Collections.Goals.Progress.for_CollectionGoalBook;

public class when_marking_one_of_two_targets_with_the_same_id : Specification
{
    readonly WorkspaceId _id = WorkspaceId.New();
    readonly ReadModelScenario<CollectionGoalBook> _scenario = new();
    readonly DateTimeOffset _at = DateTimeOffset.UnixEpoch;
    CollectionGoalBook _book = null!;

    async Task Because()
    {
        await _scenario.ProcessAppendedEvents([
            Appended(new WorkspaceCreated("Fixture workspace", false), 0),
            Appended(new CollectionGoalSet(CollectionKind.Mount, 12, 30, null), 1),
            Appended(new CollectionGoalSet(CollectionKind.Pet, 12, 15, null), 2),
            Appended(new CollectionProgressMarked(CollectionKind.Pet, 12, true), 3)
        ]);
        _book = _scenario.InstanceForEventSourceId(_id)!;
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_remember_when_the_pet_was_marked_manually() =>
        _book.Targets.Single(target => target.Kind == CollectionKind.Pet).ManuallyAcquiredAt.ShouldEqual(_at);

    [Fact]
    public void should_not_mark_the_mount_with_the_same_numeric_id() =>
        _book.Targets.Single(target => target.Kind == CollectionKind.Mount).ManuallyAcquiredAt.ShouldBeNull();

    AppendedEvent Appended(object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(_id) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
        SequenceNumber = sequence,
        Occurred = _at
    }, fact);
}
