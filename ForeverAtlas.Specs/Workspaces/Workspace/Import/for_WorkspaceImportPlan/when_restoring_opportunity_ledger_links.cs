using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_restoring_opportunity_ledger_links : Specification
{
    static readonly DateTimeOffset _at = new(2026, 8, 10, 0, 0, 0, TimeSpan.Zero);
    static readonly Guid _source = Guid.NewGuid();
    static readonly string _flow = CashFlowKeys.Gdkp(_source);
    static readonly MarketKey _market = MarketKey.For("eu", "classic", "example");
    static readonly string _candidate = $"{MarketItemId.For(_market, 123).Value:D}~Research";
    static readonly OpportunityPlanExport _plan = new(_candidate, new(_market, "Research", 123, "generic-v1", _at),
        null, [], 0, _at, OpportunityPlanState.Completed, false, null);
    static readonly GdkpCashExport _cash = new(_source, null, "Raid", "2026-08-10", CashDirection.Income, 500);

    // The restore of the links (both ends present, warning when one is unavailable) and the refusal of a twice-claimed cash flow
    // moved to for_OpportunityLedgerLinksSection; what stays here is the merge comparison the plan keeps central.
    static WorkspaceExport Holding<T>(string section, T[] rows)
    {
        var export = new WorkspaceExport(2, false, []);
        export.FeatureSections.Add(section, JsonSerializer.SerializeToElement(rows, BackupJson.Options));
        return export;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_only_merge_a_link_to_an_unclaimed_target_flow(bool alreadyClaimed)
    {
        var workspace = WorkspaceId.New();
        var existing = Holding(WorkspaceImportSections.OpportunityPlans, new[] { _plan });
        var file = Holding(WorkspaceImportSections.OpportunityLedgerLinks, new[] { new OpportunityLedgerLinkExport(_candidate, _flow) });
        var targets = OpportunityLinkTargets.Empty;
        targets.Cash.Add(_flow);
        if (alreadyClaimed) targets.Claimed.Add(_flow, $"{MarketItemId.For(_market, 124).Value:D}~Research");
        var merge = new WorkspaceMerge(workspace, new(file, [], "fixture") { Translators = [.. BackupOwnerCatalog.Owners()], Json = BackupJson.Options }, existing, new WorkspaceContents(workspace, false, [], []),
            null, null, BackupJson.Options, FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>(), targets,
            preloads: new Dictionary<string, object?> { [WorkspaceImportSections.OpportunityLedgerLinks] = targets });
        var result = merge.Plan(new Dictionary<string, WorkspaceMergeChoice>
        {
            [WorkspaceImportSections.OpportunityLedgerLinks] = WorkspaceMergeChoice.AddNew
        }, null, out _);

        (result?.Events.Any(entry => entry.Event is OpportunityPlanLedgerLinked) == true).ShouldEqual(!alreadyClaimed);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("amount", false)]
    [InlineData("time", false)]
    [InlineData("direction", false)]
    [InlineData("kind", false)]
    [InlineData("amount", true)]
    public void should_only_merge_a_farm_link_when_the_original_cash_fact_matches(string? difference, bool sameStream)
    {
        var workspace = WorkspaceId.New();
        var character = Guid.NewGuid();
        var sourceKey = CashFlowKeys.Farm(_source, 0);
        var stream = sameStream ? _source : Guid.NewGuid();
        var targetKey = CashFlowKeys.Farm(stream, 0);
        var session = new FarmSessionExport(_source, character, _at, FarmSessionSource.Manual, [new(_at, new FarmRawGoldRecorded(new(500)))]);
        var file = Holding(WorkspaceImportSections.FarmSessions, new[] { session });
        file.FeatureSections.Add(WorkspaceImportSections.OpportunityLedgerLinks,
            JsonSerializer.SerializeToElement(new[] { new OpportunityLedgerLinkExport(_candidate, sourceKey) }, BackupJson.Options));
        var existing = Holding(WorkspaceImportSections.OpportunityPlans, new[] { _plan });
        var cash = new FarmCashLine(difference == "kind" ? FarmCashKind.Sale : FarmCashKind.RawGold,
            new(difference == "amount" ? 501 : 500), difference == "time" ? _at.AddSeconds(1) : _at);
        var line = new LedgerLine(targetKey, LedgerOrigin.FarmSession, stream, new CharacterId(character), cash.At,
            difference == "direction" ? CashDirection.Expense : CashDirection.Income, LedgerCategory.RawGold, cash.Amount.Value, null) { FarmCash = cash };
        var targets = OpportunityLinkTargets.Empty;
        targets.Cash.Add(targetKey);
        targets.MatchFarmCash([session], [line], new Dictionary<Guid, Guid> { [stream] = _source });
        var merge = new WorkspaceMerge(workspace, new(file, [], "fixture") { Translators = [.. BackupOwnerCatalog.Owners()], Json = BackupJson.Options }, existing, new WorkspaceContents(workspace, false, [], []),
            null, null, BackupJson.Options, FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>(), targets,
            preloads: new Dictionary<string, object?> { [WorkspaceImportSections.OpportunityLedgerLinks] = targets });
        var choices = new Dictionary<string, WorkspaceMergeChoice> { [WorkspaceImportSections.OpportunityLedgerLinks] = WorkspaceMergeChoice.AddNew };

        if (difference is null)
        {
            var linked = merge.Plan(choices, null, out _)!.Events.Select(entry => entry.Event).OfType<OpportunityPlanLedgerLinked>().Single();
            linked.LedgerEntryId.ShouldEqual(targetKey);
        }
        else
        {
            var section = merge.Read(choices, null).Sections.Single(section => section.Section == WorkspaceImportSections.OpportunityLedgerLinks);
            section.LeftOut.ShouldEqual(1);
        }
    }

}
