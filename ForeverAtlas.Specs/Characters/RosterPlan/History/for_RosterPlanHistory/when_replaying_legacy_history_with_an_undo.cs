using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.History;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using Plan = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Specs.Characters.RosterPlan.History.for_RosterPlanHistory;

public class when_replaying_legacy_history_with_an_undo
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly Plan crafter = new(["Alchemy"], [], [CharacterRole.Crafter]);
    static readonly Plan banker = new([], ["Cooking"], [CharacterRole.Banker]);

    StreamChanges _legacy;
    RosterPlanHistory _history;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    public when_replaying_legacy_history_with_an_undo()
    {
        // An empty first plan and a repeated plan record nothing; the clear is undone by the restore and its marker.
        (object Event, ulong Sequence)[] stored =
        [
            (new RosterPlanSet(workspace, Plan.Empty), 2),
            (new RosterPlanSet(workspace, crafter), 3),
            (new RosterPlanSet(workspace, crafter), 4),
            (new RosterPlanSet(workspace, banker), 5),
            (new RosterPlanSet(workspace, Plan.Empty), 6),
            (new RosterPlanRestored(workspace, banker), 7),
            (new StreamChangeUndone(6), 8)
        ];

        StreamChanges? legacy = null;
        RosterPlanHistory? history = null;
        foreach (var (appended, sequence) in stored)
        {
            (legacy, history) = appended switch
            {
                RosterPlanSet set => (StreamChanges.Reduce(set, legacy, At(sequence)), RosterPlanHistory.Reduce(set, history, At(sequence))),
                RosterPlanRestored restored => (StreamChanges.Reduce(restored, legacy, At(sequence)), RosterPlanHistory.Reduce(restored, history, At(sequence))),
                StreamChangeUndone undone => (StreamChanges.Reduce(undone, legacy), RosterPlanHistory.Reduce(undone, history, At(sequence))),
                _ => (legacy, history)
            };
        }

        _legacy = legacy!;
        _history = history!;
    }

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var rows = _history.ToChanges().ToArray();

        rows.Length.ShouldEqual(_legacy.Entries.Length);
        for (var index = 0; index < _legacy.Entries.Length; index++)
        {
            var expected = _legacy.Entries[index];
            var actual = rows[index];
            actual.Id.ShouldEqual(expected.Id);
            actual.LegacyKind.ShouldEqual(expected.Kind);
            actual.OwnerId.ShouldEqual(expected.OwnerId);
            actual.Label.ShouldEqual(expected.Label);
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
            actual.BulkGroupId.ShouldEqual(expected.BulkGroupId);
            actual.AvailabilityAt(DateTimeOffset.UnixEpoch.AddHours(1)).ShouldEqual(_legacy.AvailabilityOf(expected, DateTimeOffset.UnixEpoch.AddHours(1)));
        }
    }

    [Fact]
    public void should_keep_the_plan_before_each_change_as_the_legacy_journal_does()
    {
        for (var index = 0; index < _legacy.Entries.Length; index++)
            ReferenceEquals(_history.Entries[index].Before, _legacy.Entries[index].Prior.AltPlan).ShouldBeTrue();
    }

    [Fact]
    public void should_name_the_workspace_and_stream_of_the_character() =>
        _history.ToChanges().All(row => row.StreamId.Value == character.Value && row.Workspace == workspace).ShouldBeTrue();
}
