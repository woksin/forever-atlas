using System.Text.Json;
using ForeverAtlas.Workshop.Production.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workshop.Production.Backup.for_ProductionPlansSection;

public class when_a_plan_is_not_something_the_workshop_could_have_saved : Specification
{
    const string Refusal = "A saved production plan is not something Forever Atlas would have exported, so nothing was imported.";
    readonly ProductionPlansSection _section = new(null!);
    BackupSectionPlan _noId = null!;
    BackupSectionPlan _tooMany = null!;
    string[] _capPaths = [];

    void Because()
    {
        _noId = _section.Restore(JsonDocument.Parse("""[{"id":"00000000-0000-0000-0000-000000000000","name":"x"}]""").RootElement,
            new BackupRestoreContext { Workspace = WorkspaceId.New(), Character = _ => null });
        _tooMany = _section.Restore(JsonDocument.Parse($"[{string.Join(',', Enumerable.Repeat("null", WorkspaceImportLimits.MaxProductionPlans + 1))}]").RootElement,
            new BackupRestoreContext { Workspace = WorkspaceId.New(), Character = _ => null });
        _capPaths = [.. _section.CapRules.Select(rule => string.Join('.', rule.Path))];
    }

    [Fact]
    public void should_refuse_a_plan_without_an_id() => _noId.Refusal.ShouldEqual(Refusal);

    [Fact]
    public void should_refuse_more_plans_than_an_import_holds() =>
        _tooMany.Refusal.ShouldEqual("The saved production plans section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_repeat_every_legacy_cap_of_the_section() =>
        _capPaths.ShouldContainOnly(
            "productionPlans", "productionPlans.*.stepInputs", "productionPlans.*.completedSteps", "productionPlans.*.snapshot.reagents",
            "productionPlans.*.snapshot.plan.craftSteps", "productionPlans.*.snapshot.plan.transfers", "productionPlans.*.snapshot.plan.shopping",
            "productionPlans.*.snapshot.plan.assumptions", "productionPlans.*.snapshot.plan.blockers");
}
