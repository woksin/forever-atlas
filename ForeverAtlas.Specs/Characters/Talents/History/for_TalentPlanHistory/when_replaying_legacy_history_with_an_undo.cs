using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.History;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.RenamingBuild;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Characters.Talents.History.for_TalentPlanHistory;

public class when_replaying_legacy_history_with_an_undo
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly TalentBuild frost = new(new(Guid.NewGuid()), new("Frost"), [new(1, "Frost", 1, "Improved Frostbolt", 1, 2, 5, 5)]);

    readonly StreamChanges _legacy;
    readonly TalentPlanHistory _history;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    public when_replaying_legacy_history_with_an_undo()
    {
        // Renaming an unknown build and choosing the same target again record nothing; deleting the target build clears
        // the target too, and the restore with its marker undoes that.
        var renamed = frost with { Name = new("Deep frost") };
        (object Event, ulong Sequence)[] stored =
        [
            (new TalentBuildRenamed(workspace, new(Guid.NewGuid()), new("Nothing")), 2),
            (new TalentBuildSaved(workspace, frost), 3),
            (new TalentBuildTargetSet(workspace, frost.Id), 4),
            (new TalentBuildRenamed(workspace, frost.Id, renamed.Name), 5),
            (new TalentBuildTargetSet(workspace, frost.Id), 6),
            (new TalentBuildDeleted(workspace, frost.Id), 7),
            (new TalentPlanChangeRestored(workspace, frost.Id, renamed, frost.Id), 8),
            (new StreamChangeUndone(7), 9)
        ];

        StreamChanges? legacy = null;
        TalentPlanHistory? history = null;
        foreach (var (appended, sequence) in stored)
        {
            var context = At(sequence);
            (legacy, history) = appended switch
            {
                TalentBuildSaved saved => (StreamChanges.Reduce(saved, legacy, context), TalentPlanHistory.Reduce(saved, history, context)),
                TalentBuildRenamed rename => (StreamChanges.Reduce(rename, legacy, context), TalentPlanHistory.Reduce(rename, history, context)),
                TalentBuildDeleted deleted => (StreamChanges.Reduce(deleted, legacy, context), TalentPlanHistory.Reduce(deleted, history, context)),
                TalentBuildTargetSet set => (StreamChanges.Reduce(set, legacy, context), TalentPlanHistory.Reduce(set, history, context)),
                TalentPlanChangeRestored restored => (StreamChanges.Reduce(restored, legacy, context), TalentPlanHistory.Reduce(restored, history, context)),
                StreamChangeUndone undone => (StreamChanges.Reduce(undone, legacy), TalentPlanHistory.Reduce(undone, history, context)),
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
    public void should_keep_the_build_and_target_around_each_change_as_the_legacy_journal_does()
    {
        for (var index = 0; index < _legacy.Entries.Length; index++)
        {
            var expected = _legacy.Entries[index].TalentPlan!;
            var actual = _history.Entries[index];
            actual.BuildId.ShouldEqual(expected.BuildId);
            TalentBuild.Same(actual.Before, expected.Before).ShouldBeTrue();
            TalentBuild.Same(actual.After, expected.After).ShouldBeTrue();
            actual.PriorTarget.ShouldEqual(expected.PriorTarget);
            actual.NextTarget.ShouldEqual(expected.NextTarget);
        }
    }

    [Fact]
    public void should_name_the_workspace_and_stream_of_the_character() =>
        _history.ToChanges().All(row => row.StreamId.Value == character.Value && row.Workspace == workspace).ShouldBeTrue();
}
