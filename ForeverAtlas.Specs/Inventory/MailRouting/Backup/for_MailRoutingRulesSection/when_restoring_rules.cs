using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Backup.for_MailRoutingRulesSection;

public class when_restoring_rules : Specification
{
    static readonly Guid Banker = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid Missing = new("0b0b0b0b-0000-4000-8000-000000000002");
    readonly MailRoutingRulesSection _section = new(null!);
    BackupSectionPlan _restore = null!;

    // One rule that lands, one that needs a saved plan, two whose destination is not in the file.
    void Establish() { }

    void Because() => _restore = _section.Restore(JsonDocument.Parse($$"""
        [{"id":"1a1a1a1a-0000-4000-8000-000000000001","name":"Herbs","match":0,"itemIds":[13463],"destinationId":"{{Banker:D}}","keepOnSource":0,"priority":10,"definedAt":"2031-05-04T00:00:00+00:00"},
         {"id":"1a1a1a1a-0000-4000-8000-000000000002","name":"Plan","match":2,"itemIds":[],"planId":"2a2a2a2a-0000-4000-8000-000000000001","destinationId":"{{Banker:D}}","keepOnSource":0,"priority":1,"definedAt":"2031-05-04T00:00:00+00:00"},
         {"id":"1a1a1a1a-0000-4000-8000-000000000003","name":"Ore","match":0,"itemIds":[2770],"destinationId":"{{Missing:D}}","keepOnSource":0,"priority":1,"definedAt":"2031-05-04T00:00:00+00:00"},
         {"id":"1a1a1a1a-0000-4000-8000-000000000004","name":"Bars","match":0,"itemIds":[2771],"destinationId":"{{Missing:D}}","keepOnSource":0,"priority":1,"definedAt":"2031-05-04T00:00:00+00:00"}]
        """).RootElement, new BackupRestoreContext
    {
        Workspace = WorkspaceId.New(),
        Character = id => id == Banker ? CharacterId.New() : null
    });

    [Fact]
    public void should_define_the_rule_that_lands() => _restore.Events.Count.ShouldEqual(1);

    [Fact]
    public void should_report_one_row_with_the_logical_counts() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("mailRoutingRules", 1, 3));

    [Fact]
    public void should_count_each_skip_reason_under_its_own_code() =>
        _restore.Warnings.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => (pair.Key, pair.Value))
            .ShouldEqualInOrder((WorkspaceImportWarnings.MailDestinationNotFound, 2), (WorkspaceImportWarnings.MailRuleNeedsSavedPlan, 1));
}
