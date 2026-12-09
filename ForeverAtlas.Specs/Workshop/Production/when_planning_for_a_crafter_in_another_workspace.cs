using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production.Previewing;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Workshop.Production;

public class when_planning_for_a_crafter_in_another_workspace : Specification
{
    [Fact]
    public async Task should_not_preview_a_plan_for_a_foreign_crafter()
    {
        var (scope, crafter, models) = Scenario();

        var previews = await PlanPreview.PreviewProductionPlan(scope.Id, 1, 1, "test-market", crafter, models, TimeProvider.System, []);

        previews.ShouldBeEmpty();
    }

    [Fact]
    public async Task should_not_allow_saving_a_plan_for_a_foreign_crafter()
    {
        var (scope, crafter, models) = Scenario();
        var command = new SaveProductionPlan(scope.Id, "Craft", 1, new(1), "test-market", crafter, new string('0', 64));

        var result = await command.Provide(scope, models, TimeProvider.System, []);

        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.CrafterId), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    static (WorkspaceContents Scope, CharacterId Crafter, IReadModels Models) Scenario()
    {
        var crafter = CharacterId.New();
        var other = new WorkspaceContents(WorkspaceId.New(), false, [crafter.Value], []);
        var scope = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WorkspaceContents>(scope.Id.Value).Returns(Task.FromResult<WorkspaceContents?>(scope));
        models.GetInstanceById<WorkspaceContents>(other.Id.Value).Returns(Task.FromResult<WorkspaceContents?>(other));
        return (scope, crafter, models);
    }
}
