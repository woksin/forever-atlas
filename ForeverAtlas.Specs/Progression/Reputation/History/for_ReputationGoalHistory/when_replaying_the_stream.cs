using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.GoalClosing;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.History;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Reputation.History.for_ReputationGoalHistory;

public class when_replaying_the_stream
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();

    // One faction is in the catalog and one is not, so a named and an unnamed row are both compared.
    static readonly FactionKey _archivists = 9920001;
    static readonly FactionKey _unlisted = 9929999;

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_character) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static ReputationGoalHistory TwoGoals() => ReputationGoalHistory.Reduce(
        new ReputationGoalSet(_unlisted, ReputationStanding.Revered),
        ReputationGoalHistory.Reduce(new ReputationGoalSet(_archivists, ReputationStanding.Honored), null, At(3)), At(4))!;

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        StreamChanges? legacy = null;
        ReputationGoalHistory? history = null;
        void Set(ulong sequence, FactionKey faction, ReputationStanding target)
        {
            legacy = StreamChanges.Reduce(new ReputationGoalSet(faction, target), legacy, At(sequence));
            history = ReputationGoalHistory.Reduce(new ReputationGoalSet(faction, target), history, At(sequence));
        }

        void Close(ulong sequence, FactionKey faction)
        {
            legacy = StreamChanges.Reduce(new ReputationGoalClosed(faction), legacy, At(sequence));
            history = ReputationGoalHistory.Reduce(new ReputationGoalClosed(faction), history, At(sequence));
        }

        // Closing a goal that is not set changes nothing and is not a row, before and after the stream has rows.
        Close(2, _archivists);
        Set(3, _archivists, ReputationStanding.Honored);
        Set(4, _unlisted, ReputationStanding.Revered);
        Set(5, _archivists, ReputationStanding.Exalted);
        Close(6, _unlisted);
        Close(7, _unlisted);
        var restored = new ReputationGoalRestored(_archivists, history!.Find(5)!.Before);
        legacy = StreamChanges.Reduce(restored, legacy, At(8));
        history = ReputationGoalHistory.Reduce(restored, history, At(8));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(5), legacy)!;
        history = ReputationGoalHistory.Reduce(new StreamChangeUndone(5), history, At(9))!;

        history.ToChanges().ShouldRenderAs(
            legacy, new ReputationGoalChangeSource(), _workspace, new WorkspaceContents(_workspace, false, [_character.Value], []));
        history.Entries.Select(entry => (entry.Faction, entry.Before, entry.After))
            .SequenceEqual(legacy.Entries.Select(entry => (entry.Reputation!.Faction, entry.Reputation.Before, entry.Reputation.After))).ShouldBeTrue();
    }

    [Fact]
    public void should_only_take_the_entry_just_before_the_marker_as_the_undo()
    {
        // Another slice's compensation sits between the newest goal change and the marker.
        var undone = ReputationGoalHistory.Reduce(new StreamChangeUndone(3), TwoGoals(), At(9))!;

        undone.Entries.Single(entry => entry.Undone).Id.ShouldEqual(3L);
        undone.Entries.Count(entry => entry.UndoOf is not null).ShouldEqual(0);
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_for_a_marker_of_another_slice()
    {
        var history = TwoGoals();

        var after = ReputationGoalHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_forget_the_history_with_its_character() =>
        ReputationGoalHistory.Reduce(new WorkspaceItemRemoved(), TwoGoals()).ShouldBeNull();
}
