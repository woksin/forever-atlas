using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Backup;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Opportunities.Plans.Backup.for_OpportunityLedgerLinksSection;

public class when_restoring_opportunity_ledger_links : Specification
{
    static readonly MarketKey Market = MarketKey.For("eu", "classic", "example");
    static readonly string Candidate = $"{MarketItemId.For(Market, 123).Value:D}~Research";
    static readonly string Unknown = $"{MarketItemId.For(Market, 999).Value:D}~Research";
    static readonly Guid Restored = Guid.NewGuid();
    static readonly Guid Held = Guid.NewGuid();
    static readonly Guid FarmSession = Guid.NewGuid();
    static readonly Guid FarmStream = Guid.NewGuid();
    readonly OpportunityLedgerLinksSection _section = new(null!);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _restored = null!;
    BackupSectionPlan _duplicateKey = null!;
    BackupSectionPlan _badCandidate = null!;

    static JsonElement Links(params OpportunityLedgerLinkExport[] links) => JsonSerializer.SerializeToElement(links, JsonSerializerOptions.Web);

    BackupRestoreContext Context(OpportunityLinkTargets targets) => new()
    {
        Workspace = _workspace,
        Character = _ => null,
        Preload = targets,
        Published = name => name switch
        {
            "opportunityPlans" => new Dictionary<string, string> { [Candidate] = Candidate },
            // A new row and a row the workspace already holds live: only the new row is a restored cash flow.
            "gdkpCash" => new Dictionary<string, string>
            {
                [CashFlowKeys.Gdkp(Restored)] = CashFlowKeys.Gdkp(Guid.Parse("11111111-1111-4111-8111-111111111111")),
                [CashFlowKeys.Gdkp(Held)] = CashFlowKeys.Gdkp(Guid.Parse("22222222-2222-4222-8222-222222222222"))
            },
            "farmSessions" => new Dictionary<string, string> { [CashFlowKeys.Farm(FarmSession, 0)] = CashFlowKeys.Farm(FarmStream, 0) },
            _ => new Dictionary<string, string>()
        }
    };

    void Because()
    {
        var live = Guid.Parse("22222222-2222-4222-8222-222222222222");
        var targets = new OpportunityLinkTargets([CashFlowKeys.Gdkp(live)], [], []);
        targets.Aliases[CashFlowKeys.Gdkp(Held)] = CashFlowKeys.Gdkp(live);
        _restored = _section.Restore(Links(
            new(Candidate, CashFlowKeys.Gdkp(Restored)),
            new(Candidate, CashFlowKeys.Gdkp(Held)),
            new(Candidate, CashFlowKeys.Farm(FarmSession, 0)),
            new(Unknown, CashFlowKeys.Gdkp(Guid.NewGuid()))), Context(targets));
        _duplicateKey = _section.Restore(Links(new(Candidate, CashFlowKeys.Gdkp(Restored)), new(Candidate, CashFlowKeys.Gdkp(Restored))),
            Context(OpportunityLinkTargets.Empty));
        _badCandidate = _section.Restore(Links(new OpportunityLedgerLinkExport("not-a-candidate", CashFlowKeys.Gdkp(Restored))), Context(OpportunityLinkTargets.Empty));
    }

    [Fact]
    public void should_link_the_restored_gdkp_row_the_alias_of_a_row_already_held_and_the_restored_farm_cash() =>
        _restored.Events.Select(entry => ((OpportunityPlanLedgerLinked)entry.Event).LedgerEntryId).ShouldEqualInOrder(
            CashFlowKeys.Gdkp(Guid.Parse("11111111-1111-4111-8111-111111111111")),
            CashFlowKeys.Gdkp(Guid.Parse("22222222-2222-4222-8222-222222222222")),
            CashFlowKeys.Farm(FarmStream, 0));

    [Fact]
    public void should_report_rows_with_the_unavailable_link_as_skipped() =>
        (_restored.Summaries!.Single().Restored, _restored.Summaries!.Single().Skipped).ShouldEqual((3, 1));

    [Fact]
    public void should_warn_once_per_unavailable_link() =>
        _restored.Warnings.Single().ShouldEqual(new KeyValuePair<string, int>(WorkspaceImportWarnings.OpportunityLedgerLinkUnavailable, 1));

    [Fact]
    public void should_refuse_a_cash_flow_listed_twice() =>
        _duplicateKey.Refusal.ShouldEqual("The opportunity ledger links section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_a_link_to_something_that_is_not_a_candidate() =>
        _badCandidate.Refusal.ShouldEqual("The opportunity ledger links section is not something Forever Atlas would have exported, so nothing was imported.");
}
