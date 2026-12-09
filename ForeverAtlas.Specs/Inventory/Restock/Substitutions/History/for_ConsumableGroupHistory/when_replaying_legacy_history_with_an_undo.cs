using Cratis.Chronicle.Events;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.History;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Inventory.Restock.Substitutions.History.for_ConsumableGroupHistory;

public class when_replaying_legacy_history_with_an_undo
{
    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        var potions = new ConsumableGroupId(Guid.NewGuid());
        var elixirs = new ConsumableGroupId(Guid.NewGuid());
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

        RecentChanges? legacy = null;
        ConsumableGroupHistory? history = null;
        void Saved(ulong sequence, ConsumableGroup group)
        {
            legacy = RecentChanges.Reduce(new ConsumableGroupSaved(workspace, group), legacy, At(sequence));
            history = ConsumableGroupHistory.Reduce(new ConsumableGroupSaved(workspace, group), history, At(sequence));
        }

        void Removed(ulong sequence, ConsumableGroupId id)
        {
            legacy = RecentChanges.Reduce(new ConsumableGroupRemoved(workspace, id), legacy, At(sequence));
            history = ConsumableGroupHistory.Reduce(new ConsumableGroupRemoved(workspace, id), history, At(sequence));
        }

        Saved(3, new(potions, "Healing", [118, 858]));
        Saved(4, new(potions, "Healing", [118, 858]));
        Saved(5, new(potions, "Healing", [118, 858, 929]));
        Saved(6, new(elixirs, "Agility", [2457, 3390]));
        Removed(7, elixirs);
        Removed(8, elixirs);
        Saved(9, new(potions, "Healing", [118, 858]));
        legacy = RecentChanges.Reduce(new ChangeUndone(5), legacy, At(10));
        history = ConsumableGroupHistory.Reduce(new ChangeUndone(5), history, At(10));

        history!.Entries.Length.ShouldEqual(legacy!.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = history.Entries[index];
            var row = history.ToChanges().Single(change => change.Id == actual.Id);
            actual.Id.ShouldEqual(expected.Id);
            actual.GroupId.ShouldEqual(expected.Substitution!.Id);
            (actual.Before is null ? expected.Substitution.Before is null : actual.Before.SameAs(expected.Substitution.Before)).ShouldBeTrue();
            (actual.After is null ? expected.Substitution.After is null : actual.After.SameAs(expected.Substitution.After)).ShouldBeTrue();
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
            row.LegacyKind.ShouldEqual(expected.Kind);
            row.Label.ShouldEqual(expected.NoteLabel);
            row.Touches!.ShouldContainOnly(expected.Touches);
        }
    }
}
