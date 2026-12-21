using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Retiring;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Groups.LootRules.Listing;

public record LootRulesVersion(LootRulesVersionId Id, DateTimeOffset AgreedAt, DateTimeOffset? RetiredAt, GroupMemberId[] AgreedBy, LootRulesTerms Terms);
public record LootDecision(LootDecisionId Id, LootRulesVersionId VersionId, LootRaidId RaidId, Guid EditId, LootAward Award);

[ReadModel]
public record LootRulesBook(WorkspaceId Id, LootRulesVersion[] Versions, LootDecision[] Decisions)
{
    internal LootRulesVersion? InForce(DateTimeOffset at)
    {
        var latest = Versions.LastOrDefault(version => version.AgreedAt <= at);
        return latest is not null && (latest.RetiredAt is null || at < latest.RetiredAt) ? latest : null;
    }

    public static LootRulesBook Reduce(LootRulesAgreed agreed, LootRulesBook? current) =>
        new(agreed.WorkspaceId, [.. current?.Versions ?? [], new(agreed.VersionId, agreed.AgreedAt, null, agreed.AgreedBy, agreed.Terms)], current?.Decisions ?? []);

    public static LootRulesBook? Reduce(LootRulesRetired retired, LootRulesBook? current) => current is null ? null : current with
    {
        Versions = [.. current.Versions.Select(version => version.Id == retired.VersionId ? version with { RetiredAt = retired.RetiredAt } : version)]
    };

    public static LootRulesBook? Reduce(LootDecisionRecorded recorded, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions, recorded.Decision],
    };

    public static LootRulesBook? Reduce(LootDecisionRevised revised, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions.Select(decision => decision.Id == revised.Decision.Id ? revised.Decision : decision)],
    };

    public static LootRulesBook? Reduce(LootDecisionVoided voided, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions.Where(decision => decision.Id != voided.DecisionId)],
    };

    public static LootRulesBook? Reduce(WorkspaceDeleted deleted, LootRulesBook? current) => null;
}
