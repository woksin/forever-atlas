using System.Text.Json;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workshop.Production.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workshop.Production.Backup.for_ProductionPlansSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid Kept = new("0d0d0d0d-0000-4000-8000-000000000001");
    static readonly Guid Unplaced = new("0d0d0d0d-0000-4000-8000-000000000002");
    static readonly Guid Crafter = new("0d0d0d0d-0000-4000-8000-0000000000ff");
    readonly ProductionPlansSection _section = new(null!);
    JsonElement _value;
    BackupEntry[] _preview = [];
    BackupSectionPlan _restore = null!;

    static string Plan(Guid id, string name, string crafter) => $$"""
        {"id":"{{id:D}}","name":"{{name}}","snapshot":{"inputs":{"recipeId":1,"quantity":2,"marketKey":"eu/classic/a","crafterId":{{crafter}}},
        "outputItemId":null,"outputName":"","outputQuantity":null,"catalogVersion":"",
        "plan":{"status":"ready","recipeId":1,"recipeName":"","quantity":2,"producerId":null,"producerName":"","producerReason":"","newSpendCopper":null,
        "knownSpendCopper":0,"economicCostCopper":null,"craftSteps":[],"transfers":[],"shopping":[],"assumptions":[],"blockers":[]},"reagents":[]},
        "stepInputs":null,"completedSteps":[],"snapshotAt":"2031-05-04T00:00:00+00:00"}
        """;

    void Establish() => _value = JsonDocument.Parse($"[{Plan(Kept, "Bolt  of Silk", "null")},{Plan(Unplaced, "Mooncloth", $"\"{Crafter:D}\"")}]").RootElement;

    void Because()
    {
        _preview = _section.Preview(_value, BackupJson.PreviewSide);
        _restore = _section.Restore(_value, new BackupRestoreContext { Json = BackupJson.Options, Workspace = WorkspaceId.New(), Character = _ => null });
    }

    [Fact]
    public void should_record_the_plan_that_names_nobody_and_index_it() =>
        _restore.Events.Select(entry => entry.Event.GetType().Name).ShouldEqualInOrder("PlanSaved", "WorkspaceProductionPlanIndexed");

    [Fact]
    public void should_report_plans_not_events_with_the_skipped_one() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("productionPlans", 1, 1));

    [Fact]
    public void should_warn_once_for_the_plan_whose_character_is_not_found() =>
        _restore.Warnings.ShouldEqual(new Dictionary<string, int> { [WorkspaceImportWarnings.ProductionPlanCharacterNotFound] = 1 });

    [Fact]
    public void should_key_the_preview_by_normalised_name_and_request() =>
        _preview.Select(row => row.Key).First().ShouldEqual("[\"BOLT OF SILK\",1,2,\"eu/classic/a\",null]");

    [Fact]
    public void should_not_report_a_nested_over_limit_for_plans_within_the_caps() =>
        _section.OverLimits(_value).ShouldBeEmpty();
}
