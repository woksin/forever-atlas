using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_setting_a_malformed_date : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_report_the_paired_target_members_only_for_an_active_workspace(bool activeWorkspace)
    {
        await using var scenario = new CommandScenario<SetLevelingTarget>();
        var workspace = WorkspaceId.New();
        scenario.Clock(new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero));
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (!activeWorkspace)
            scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());

        var result = await scenario.Execute(new(workspace, CharacterId.New(), new(14), new("not-a-date")), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        var finding = result.ValidationResults.Single();
        finding.Reason.ShouldEqual(ValidationResultReason.Rule);
        string[] expectedMembers = activeWorkspace ? ["level", "date"] : ["workspaceId"];
        finding.Members.ShouldEqual(expectedMembers);
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
