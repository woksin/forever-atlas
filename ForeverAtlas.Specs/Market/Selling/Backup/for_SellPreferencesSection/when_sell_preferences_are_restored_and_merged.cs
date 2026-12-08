using System.Text.Json;
using ForeverAtlas.Market.Selling.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Selling.Backup.for_SellPreferencesSection;

public class when_sell_preferences_are_restored_and_merged : Specification
{
    const string Rule = """{"scope":{"itemId":13463},"undercutKind":"percent","undercut":100,"floorSource":"craft","floorBasisPoints":10000,"normalUnitCopper":100,"maximumUnitCopper":1000,"durationHours":24,"stackSize":1,"postCap":1,"keepQuantity":0}""";
    const string Full = """{"thresholds":{"maxAgeHours":24,"minimumConfidence":"medium","includeFixture":false},"keepItemIds":[5,3],"postingRules":[""" + Rule + "]}";
    const string RulesOnly = """{"keepItemIds":[],"postingRules":[""" + Rule + "]}";

    readonly SellPreferencesSection _section = new(null!);

    BackupSectionPlan _full = null!;
    BackupSectionPlan _rulesOnly = null!;
    BackupEntry[] _rows = null!;
    JsonElement _merged;

    void Establish()
    {
        var context = new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() };
        _full = _section.Restore(JsonDocument.Parse(Full).RootElement, context);
        _rulesOnly = _section.Restore(JsonDocument.Parse(RulesOnly).RootElement, context);
    }

    void Because()
    {
        _rows = _section.Preview(JsonDocument.Parse(Full).RootElement, BackupPreviewSide.Empty);
        _merged = _section.Merge(_rows);
    }

    [Fact] void should_count_the_rows_the_legacy_step_counted() =>
        _full.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqual([("sellPreferences", 3, 0), ("postingRules", 1, 0)]);

    [Fact] void should_report_only_the_posting_rules_for_a_posting_only_restore() =>
        _rulesOnly.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqual([("postingRules", 1, 0)]);

    [Fact] void should_restore_thresholds_keep_items_and_rules_as_events() => _full.Events.Count.ShouldEqual(4);

    [Fact] void should_place_the_posting_rule_in_its_own_group() =>
        _rows.Where(row => row.Group == WorkspaceImportSections.PostingRules).Select(row => row.Key).ShouldEqual(["posting:13463::"]);

    [Fact] void should_key_the_sell_entries_by_kind_and_item() =>
        _rows.Where(row => row.Group is null).Select(row => row.Key).ShouldEqual(["thresholds", "5", "3"]);

    [Fact] void should_merge_the_taken_rows_back_into_the_file_shape() =>
        _section.Restore(_merged, new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() })
            .Summaries!.Select(row => (row.Section, row.Restored)).ShouldEqual([("sellPreferences", 3), ("postingRules", 1)]);

    [Fact] void should_report_the_keep_items_and_rules_over_their_limits() =>
        _section.OverLimits(JsonDocument.Parse("""{"keepItemIds":[],"postingRules":[""" + string.Join(",", Enumerable.Repeat(Rule, 101)) + "]}").RootElement)
            .Select(over => (over.Section, over.Count, over.Limit)).ShouldEqual([("postingRules", 101, 100)]);
}
