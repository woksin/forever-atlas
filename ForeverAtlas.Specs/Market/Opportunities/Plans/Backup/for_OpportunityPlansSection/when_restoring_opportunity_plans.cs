using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Opportunities.Plans.Backup.for_OpportunityPlansSection;

public class when_restoring_opportunity_plans : Specification
{
    static readonly DateTimeOffset At = new(2026, 8, 10, 0, 0, 0, TimeSpan.Zero);
    static readonly Guid Active = new("0a0a0a0a-0000-4000-8000-000000000001");
    static readonly Guid Inactive = new("0a0a0a0a-0000-4000-8000-000000000002");
    static readonly MarketKey Market = MarketKey.For("eu", "classic", "example");
    static readonly string Candidate = $"{MarketItemId.For(Market, 123).Value:D}~Research";
    static readonly string Other = $"{MarketItemId.For(Market, 124).Value:D}~Research";
    readonly OpportunityPlansSection _section = new(null!);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _plan = null!;
    BackupSectionPlan _duplicate = null!;
    BackupSectionPlan _empty = null!;

    static OpportunityPlanExport Plan(string candidate, int item, OpportunityPlanState state, params OpportunityItemClaim[] claims) =>
        new(candidate, new(Market, "Research", item, "generic-v1", At), null, claims, 0, At, state, false, null);

    static JsonElement Json(params OpportunityPlanExport[] plans) => JsonSerializer.SerializeToElement(plans, JsonSerializerOptions.Web);

    BackupRestoreContext Context() => new()
    {
        Workspace = _workspace,
        Character = _ => null,
        Entered = id => new CharacterId(id),
        IsActiveOwner = owner => owner.Value == Active
    };

    void Because()
    {
        var completed = Plan(Candidate, 123, OpportunityPlanState.Completed, new(1, 1, new CharacterId(Active)), new(2, 1, new CharacterId(Inactive)));
        var saved = Plan(Other, 124, OpportunityPlanState.Saved);
        _plan = _section.Restore(Json(completed, saved), Context());
        _duplicate = _section.Restore(Json(saved, saved), Context());
        _empty = _section.Restore(Json(), Context());
    }

    [Fact]
    public void should_restore_each_plan_as_history_and_report_rows_not_events() =>
        (_plan.Events.Count, _plan.Summaries!.Single().Restored, _plan.Summaries!.Single().Skipped).ShouldEqual((4, 2, 0));

    [Fact]
    public void should_publish_every_restored_candidate_key() => _plan.Published.Keys.OrderBy(key => key, StringComparer.Ordinal)
        .ShouldEqualInOrder(new[] { Candidate, Other }.OrderBy(key => key, StringComparer.Ordinal).ToArray());

    [Fact]
    public void should_warn_about_a_stale_plan_and_a_claim_whose_owner_is_not_active() =>
        _plan.Warnings.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => (pair.Key, pair.Value)).ShouldEqualInOrder(
            (WorkspaceImportWarnings.OpportunityClaimCharacterUnavailable, 1), (WorkspaceImportWarnings.OpportunityPlanRestoredStale, 1));

    [Fact]
    public void should_refuse_a_candidate_listed_twice() =>
        _duplicate.Refusal.ShouldEqual("The opportunity plans section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_report_nothing_for_an_empty_section() =>
        (_empty.Events.Count, _empty.Summaries!.Count, _empty.Warnings.Count).ShouldEqual((0, 0, 0));
}
