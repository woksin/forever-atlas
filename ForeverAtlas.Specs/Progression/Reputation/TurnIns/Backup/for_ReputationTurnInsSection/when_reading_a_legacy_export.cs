using System.Text.Json;
using ForeverAtlas.Progression.Reputation.TurnIns.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.Reputation.TurnIns.Backup.for_ReputationTurnInsSection;

public class when_reading_a_legacy_export : Specification
{
    const string Recipe = """{"factionId":1,"itemId":5,"itemName":null,"itemsPerHandIn":10,"reputationPerHandIn":75,"observation":null}""";
    readonly WorkspaceId _workspace = WorkspaceId.New();
    ReputationTurnInsSection _section = null!;

    void Establish() => _section = new(null!);

    BackupSectionPlan Restore(string json) => _section.Restore(JsonDocument.Parse(json).RootElement, BackupRestoreContext.FromResolver(_workspace, _ => null));

    [Fact] public void should_record_one_event_per_recipe() => Restore($"[{Recipe}]").Events.Count.ShouldEqual(1);

    [Fact] public void should_report_one_summary_row() =>
        Restore($"[{Recipe}]").Summaries!.Single().ShouldEqual(new BackupSectionSummary("reputationTurnIns", 1, 0));

    [Fact] public void should_report_nothing_for_an_empty_array() => Restore("[]").Summaries!.ShouldBeEmpty();

    [Fact] public void should_refuse_a_faction_listed_twice() =>
        Restore($"[{Recipe},{Recipe}]").Refusal.ShouldEqual("The reputation turn-ins section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_refuse_a_value_that_is_not_an_array() =>
        _section.Validate(JsonDocument.Parse("{}").RootElement, BackupValidationPhase.Shape).ShouldEqual("The reputation turn-ins section must be an array.");
}
