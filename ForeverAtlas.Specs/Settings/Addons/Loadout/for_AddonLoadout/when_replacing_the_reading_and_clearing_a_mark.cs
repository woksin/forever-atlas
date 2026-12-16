using ForeverAtlas.Settings.Addons.Loadout;
using ForeverAtlas.Settings.Addons.Loadout.Marking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Settings.Addons.Loadout.for_AddonLoadout;

public class when_replacing_the_reading_and_clearing_a_mark : Specification
{
    [Fact]
    public void should_keep_the_workspace_preference_independent_of_new_readings_until_cleared()
    {
        var workspace = WorkspaceId.New();
        var context = EventContext.EmptyWithEventSourceId(workspace);
        var first = new AddonLoadoutReport([new("Questie", null, null)], [new(Guid.NewGuid(), null, 0, [])]);
        var second = new AddonLoadoutReport([new("Details", null, null)], first.Characters);
        var initial = AddonLoadout.Reduce(new AddonLoadoutReported(first), null, context);
        var marked = AddonLoadout.Reduce(new AddonNotWantedSet("Questie", true), initial, context);

        var replaced = AddonLoadout.Reduce(new AddonLoadoutReported(second), marked, context);
        var cleared = AddonLoadout.Reduce(new AddonNotWantedSet("questie", false), replaced, context);

        replaced.Id.ShouldEqual(workspace);
        replaced.Report.ShouldEqual(second);
        replaced.NotWanted.ShouldEqual(["Questie"]);
        cleared.NotWanted.ShouldBeEmpty();
        AddonLoadout.Reduce(new WorkspaceDeleted(), cleared).ShouldBeNull();
    }
}
