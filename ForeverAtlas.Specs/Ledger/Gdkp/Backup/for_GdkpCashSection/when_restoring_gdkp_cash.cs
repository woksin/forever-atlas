using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Gdkp.Backup;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Ledger.Gdkp.Backup.for_GdkpCashSection;

public class when_restoring_gdkp_cash : Specification
{
    static readonly Guid Active = new("0d0d0d0d-0000-4000-8000-000000000001");
    static readonly Guid Away = new("0d0d0d0d-0000-4000-8000-000000000002");
    static readonly Guid Plain = new("0d0d0d0d-0000-4000-8000-0000000000a1");
    static readonly Guid AwayRow = new("0d0d0d0d-0000-4000-8000-0000000000a2");
    static readonly Guid Indexed = new("0d0d0d0d-0000-4000-8000-0000000000a3");
    readonly GdkpCashSection _section = new(null!);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _plan = null!;
    BackupSectionPlan _empty = null!;

    JsonElement Rows() => JsonDocument.Parse($$"""
        [{"id":"{{Plain}}","characterId":"{{Active}}","raid":"Karazhan","raidDate":"2024-05-01","direction":0,"copper":100},
         {"id":"{{AwayRow}}","characterId":"{{Away}}","raid":"Karazhan","raidDate":"2024-05-01","direction":1,"copper":50},
         {"id":"{{Indexed}}","characterId":null,"raid":"Karazhan","raidDate":"2024-05-02","direction":0,"copper":10}]
        """).RootElement;

    void Because()
    {
        var active = new CharacterId(Active);
        var indexed = new HashSet<Guid> { WorkspaceImportPlan.ImportedGdkpId(_workspace, null, Indexed) };
        _plan = _section.Restore(Rows(), new BackupRestoreContext
        {
            Workspace = _workspace,
            Character = id => id == Active ? active : null,
            Entered = id => id == Active ? active : null,
            Preload = indexed
        });
        _empty = _section.Restore(JsonDocument.Parse("[]").RootElement, BackupRestoreContext.FromResolver(_workspace, _ => null));
    }

    [Fact]
    public void should_restore_only_new_rows_of_an_available_owner() => _plan.Events.Count.ShouldEqual(2);

    [Fact]
    public void should_report_restored_rows_and_the_rest_as_skipped() =>
        (_plan.Summaries!.Single().Section, _plan.Summaries!.Single().Restored, _plan.Summaries!.Single().Skipped).ShouldEqual(("gdkpCash", 1, 2));

    [Fact]
    public void should_warn_only_for_the_unavailable_owner() =>
        _plan.Warnings.Single().ShouldEqual(new KeyValuePair<string, int>(WorkspaceImportWarnings.GdkpCashCharacterUnavailable, 1));

    [Fact]
    public void should_publish_only_the_rows_it_restores_never_an_indexed_one_that_may_be_voided() =>
        _plan.Published.Keys.ShouldEqualInOrder(new[] { CashFlowKeys.Gdkp(Plain) });

    [Fact]
    public void should_report_no_summary_row_for_an_empty_array() => _empty.Summaries!.Count.ShouldEqual(0);
}
