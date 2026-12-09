using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.History;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Reputation.TurnIns.History.for_TurnInHistory;

public class when_replaying_the_stream
{
    const int Archivists = 9920001;
    const int Wardens = 9920002;

    static readonly WorkspaceId _workspace = WorkspaceId.New();

    // One recipe names its item and one does not, so both forms of the row's label and item are compared.
    static readonly ReputationTurnInSaved _named = new(_workspace, new TurnInRecipe(Archivists, 4001, "Fixture Token", 5, 250, null));
    static readonly ReputationTurnInSaved _unnamed = new(_workspace, new TurnInRecipe(Wardens, null, null, 1, 75, null));

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static TurnInHistory TwoRecipes() => TurnInHistory.Reduce(_unnamed, TurnInHistory.Reduce(_named, null, At(3)), At(4));

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var removed = new ReputationTurnInRemoved(_workspace, Archivists);

        var legacy = StreamChanges.Reduce(_named, null, At(3));
        var history = TurnInHistory.Reduce(_named, null, At(3));
        legacy = StreamChanges.Reduce(_unnamed, legacy, At(4));
        history = TurnInHistory.Reduce(_unnamed, history, At(4));
        legacy = StreamChanges.Reduce(removed, legacy, At(5));
        history = TurnInHistory.Reduce(removed, history, At(5));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(3), legacy)!;
        history = TurnInHistory.Reduce(new StreamChangeUndone(3), history, At(6))!;

        history.ToChanges().ShouldRenderAs(legacy, new TurnInChangeSource(), _workspace, new WorkspaceContents(_workspace, false, [], []));
        history.Entries.Select(entry => (entry.Faction.Value, entry.Before, entry.After))
            .SequenceEqual(legacy.Entries.Select(entry => (entry.TurnIn!.FactionId, entry.TurnIn.Before, entry.TurnIn.After))).ShouldBeTrue();
    }

    [Fact]
    public void should_only_take_the_entry_just_before_the_marker_as_the_undo()
    {
        // Another slice's compensation sits between the newest recipe change and the marker.
        var undone = TurnInHistory.Reduce(new StreamChangeUndone(3), TwoRecipes(), At(9))!;

        undone.Entries.Single(entry => entry.Undone).Id.ShouldEqual(3L);
        undone.Entries.Count(entry => entry.UndoOf is not null).ShouldEqual(0);
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_for_a_marker_of_another_slice()
    {
        var history = TwoRecipes();

        var after = TurnInHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_forget_the_history_with_its_workspace() =>
        TurnInHistory.Reduce(new WorkspaceDeleted(), TwoRecipes()).ShouldBeNull();
}
