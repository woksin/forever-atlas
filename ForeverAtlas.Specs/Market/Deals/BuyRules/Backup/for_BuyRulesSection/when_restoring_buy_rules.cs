using System.Text.Json;
using ForeverAtlas.Market.Deals.BuyRules.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Deals.BuyRules.Backup.for_BuyRulesSection;

public class when_restoring_buy_rules : Specification
{
    readonly BuyRulesSection _section = new(null!);
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _duplicate = null!;
    BackupEntry[] _preview = [];

    static JsonElement Rules(params string[] rules) => JsonDocument.Parse($"[{string.Join(',', rules)}]").RootElement;

    static string Rule(int itemId) => $$"""
        {"scope":{"itemId":{{itemId}},"classId":null,"subclassId":null},"priceBasis":"fixed","maxUnitCopper":500,"maxBasisPoints":null,"minimumQuantity":5,"purpose":null}
        """;

    void Because()
    {
        var context = BackupJson.RestoreContext(WorkspaceId.New(), _ => null);
        var value = Rules(Rule(1), Rule(2));
        _valid = _section.Restore(value, context);
        _duplicate = _section.Restore(Rules(Rule(1), Rule(1)), context);
        _preview = _section.Preview(value, BackupJson.PreviewSide);
    }

    [Fact]
    public void should_report_one_row_per_rule() =>
        _valid.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("buyRules", 2, 0));

    [Fact]
    public void should_set_each_rule_once() => _valid.Events.Count.ShouldEqual(2);

    [Fact]
    public void should_refuse_a_duplicate_scope() =>
        _duplicate.Refusal.ShouldEqual("The file has invalid or duplicate deal watch buy rules.");

    [Fact]
    public void should_key_the_preview_by_scope() => _preview.Select(row => row.Key).ShouldEqualInOrder("buy:1::", "buy:2::");
}
