using Cratis.Chronicle.Events;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_AddonSetupHistory;

public class when_a_later_change_follows
{
    [Theory]
    // A later save of the same setup supersedes the first.
    [InlineData(true, false, UndoAvailability.Superseded)]
    // A later save of another setup does not.
    [InlineData(false, false, UndoAvailability.Available)]
    // A later save of the same setup that was itself undone does not.
    [InlineData(true, true, UndoAvailability.Available)]
    public void should_supersede_only_through_an_open_later_change_to_the_same_setup(bool sameSetup, bool laterUndone, UndoAvailability expected)
    {
        var workspace = WorkspaceId.New();
        var setup = Guid.NewGuid();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        AddonSetupDetails details = new("Raid", "DBM", null, null, "Main", null, null);

        var history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, setup, details, null), null, At(3));
        history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, sameSetup ? setup : Guid.NewGuid(), details, sameSetup ? 3UL : null), history, At(4));
        if (laterUndone) history = AddonSetupHistory.Reduce(new StreamChangeUndone(4), history, At(9))!;

        var first = history.ToChanges().Single(change => change.Id == 3);

        first.AvailabilityAt(DateTimeOffset.UnixEpoch).ShouldEqual(expected);
        first.Touches!.Single().ShouldEqual($"addon-setup:{setup:D}");
    }
}
