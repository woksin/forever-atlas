using Cratis.Chronicle.Events;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.History;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Inventory.Restock.Substitutions.History.for_ConsumableGroupHistory;

public class when_asking_whether_a_change_can_be_undone
{
    static readonly DateTimeOffset _at = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly ConsumableGroupId _potions = new(Guid.NewGuid());

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = _at, SequenceNumber = sequence };

    // The events in order; the first has sequence number 1.
    static ConsumableGroupHistory After(params object[] events)
    {
        ConsumableGroupHistory? history = null;
        ulong sequence = 0;
        foreach (var appended in events)
        {
            history = appended is ConsumableGroupSaved saved
                ? ConsumableGroupHistory.Reduce(saved, history, At(++sequence))
                : ConsumableGroupHistory.Reduce((ConsumableGroupRemoved)appended, history, At(++sequence));
        }

        return history!;
    }

    static ConsumableGroupSaved Saved(ConsumableGroupId id, string name, params int[] items) => new(_workspace, new(id, name, items));

    static UndoAvailability Of(ConsumableGroupHistory history, long id, DateTimeOffset? now = null) =>
        history.ToChanges().Single(change => change.Id == id).AvailabilityAt(now ?? _at.AddMinutes(1));

    [Fact]
    public void should_offer_the_change_while_the_group_is_as_it_left_it() =>
        Of(After(Saved(_potions, "Healing", 118, 858)), 1).ShouldEqual(UndoAvailability.Available);

    [Fact]
    public void should_not_offer_a_removal_when_another_group_took_the_name()
    {
        var history = After(
            Saved(_potions, "Healing", 118, 858),
            new ConsumableGroupRemoved(_workspace, _potions),
            Saved(new(Guid.NewGuid()), "healing", 2457, 3390));

        Of(history, 2).ShouldEqual(UndoAvailability.TargetGone);
    }

    [Fact]
    public void should_not_offer_a_removal_when_another_group_took_one_of_the_items()
    {
        var history = After(
            Saved(_potions, "Healing", 118, 858),
            new ConsumableGroupRemoved(_workspace, _potions),
            Saved(new(Guid.NewGuid()), "Agility", 858, 3390));

        Of(history, 2).ShouldEqual(UndoAvailability.TargetGone);
    }

    [Fact]
    public void should_not_offer_a_removal_when_the_workspace_has_no_room_for_the_group()
    {
        var others = Enumerable.Range(0, ConsumableGroup.MaximumGroups)
            .Select(index => (object)Saved(new(Guid.NewGuid()), $"Group {index}", 1000 + (index * 2), 1001 + (index * 2)));

        var history = After([Saved(_potions, "Healing", 118, 858), new ConsumableGroupRemoved(_workspace, _potions), .. others]);

        Of(history, 2).ShouldEqual(UndoAvailability.TargetGone);
    }

    [Fact]
    public void should_not_offer_a_change_older_than_the_undo_window() =>
        Of(After(Saved(_potions, "Healing", 118, 858)), 1, _at + RecentChanges.UndoWindow + TimeSpan.FromSeconds(1)).ShouldEqual(UndoAvailability.Expired);

    [Fact]
    public void should_name_the_group_as_the_part_a_later_change_supersedes() =>
        After(Saved(_potions, "Healing", 118, 858)).ToChanges().Single().Touches!.ShouldContainOnly($"consumable-group:{_potions.Value:N}");
}
