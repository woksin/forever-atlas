using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.Reopening;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.DropAttempts.Reopening.for_ReopenDropTarget;

public class when_the_item_appears_in_multiple_workspaces : Specification
{
    [Fact]
    public async Task should_dismiss_only_the_targets_workspace_window()
    {
        await using var scenario = new CommandScenario<ReopenDropTarget>();
        var target = DropTargetId.New();
        var workspace = WorkspaceId.New();
        var other = WorkspaceId.New();
        var matching = new LootWindowId(Guid.NewGuid());
        var foreign = new LootWindowId(Guid.NewGuid());
        var observed = DateTimeOffset.UnixEpoch.AddDays(1);
        scenario.Given.ForEventSource(target).Events(new DropTargetDefined(
            workspace, 123, "Mount", AttemptBasis.FarmSession, null, new("mount-route"), null, null, null));
        scenario.Given.ForEventSource(matching).Events(ObserveWindow(workspace, observed));
        scenario.Given.ForEventSource(foreign).Events(ObserveWindow(other, observed));

        var result = await scenario.Execute(new ReopenDropTarget(target));

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ReopenDropTarget, DropTargetReopened>(target,
            reopened => reopened.DismissedLootWindowIds.SequenceEqual(new[] { matching.Value }));
    }

    static LootWindowObserved ObserveWindow(WorkspaceId workspace, DateTimeOffset observed) => new(workspace,
        new LootWindowObservation("mount", observed, null, false, [new(null, null, null, [new(123, 1)])]),
        new LootLogProvenance(ImportBatchId.For(workspace, "initial"), new("LootLog"), new("1"), new("1")));
}
