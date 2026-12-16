using ForeverAtlas.Settings.Addons.Loadout;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Settings.Addons.Loadout.for_ReportAddonLoadout;

public class when_reporting_a_character_outside_the_workspace : Specification
{
    [Fact]
    public void should_refuse_to_record_the_report()
    {
        var owner = WorkspaceId.New();
        var workspace = new WorkspaceContents(owner, false, [Guid.NewGuid()], []);
        var report = new AddonLoadoutReport([], [new(Guid.NewGuid(), DateTimeOffset.UnixEpoch, 0, [])]);

        var result = new ReportAddonLoadout(owner, report).Handle(workspace, null);

        (result.TryGetError(out var refusal) && refusal.Members.Contains(nameof(ReportAddonLoadout.Report), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }
}
