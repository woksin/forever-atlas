using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Classifying;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Decisions.WithdrawingYield;
using ForeverAtlas.Groups.LootRules.Decisions.Yielding;
using ForeverAtlas.Groups.LootRules.Retiring;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Groups.LootRules.Listing;

public record LootRulesVersion(LootRulesVersionId Id, DateTimeOffset AgreedAt, DateTimeOffset? RetiredAt, GroupMemberId[] AgreedBy, LootRulesTerms Terms);
public record LootDecision(LootDecisionId Id, LootRulesVersionId? VersionId, LootRaidId RaidId, Guid EditId, LootAward Award,
    LootAwardSource? Source = null, string? Instance = null);
public record LootYield(LootDecisionId DecisionId, GroupMemberId MemberId);

[ReadModel]
public record LootRulesBook(WorkspaceId Id, LootRulesVersion[] Versions, LootDecision[] Decisions)
{
    // Keep import identities even after a void. Old read models have no import receipts.
    public LootDecisionId[]? ImportedIds { get; init; }

    // Members who stepped aside for an award. Old read models have none.
    public LootYield[]? Yields { get; init; }

    internal GroupMemberId[] YieldsFor(LootDecisionId decision) =>
        [.. (Yields ?? []).Where(row => row.DecisionId == decision).Select(row => row.MemberId)];

    internal LootRulesVersion? InForce(DateTimeOffset at)
    {
        var latest = Versions.LastOrDefault(version => version.AgreedAt <= at);
        return latest is not null && (latest.RetiredAt is null || at < latest.RetiredAt) ? latest : null;
    }

    public static LootRulesBook Reduce(LootRulesAgreed agreed, LootRulesBook? current) =>
        (current ?? new LootRulesBook(agreed.WorkspaceId, [], [])) with
        {
            Versions = [.. current?.Versions ?? [], new(agreed.VersionId, agreed.AgreedAt, null, agreed.AgreedBy, agreed.Terms)]
        };

    public static LootRulesBook? Reduce(LootRulesRetired retired, LootRulesBook? current) => current is null ? null : current with
    {
        Versions = [.. current.Versions.Select(version => version.Id == retired.VersionId ? version with { RetiredAt = retired.RetiredAt } : version)]
    };

    public static LootRulesBook? Reduce(LootDecisionRecorded recorded, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions, recorded.Decision],
    };

    public static LootRulesBook Reduce(LootDecisionsImported imported, LootRulesBook? current)
    {
        var book = current ?? new LootRulesBook(imported.WorkspaceId, [], []);
        var seen = (book.ImportedIds ?? []).ToHashSet();
        var fresh = imported.Awards.Where(award => seen.Add(award.Id)).ToArray();
        return book with
        {
            Decisions = [.. book.Decisions, .. fresh.Select(award => award.ToDecision())],
            ImportedIds = [.. book.ImportedIds ?? [], .. fresh.Select(award => award.Id)]
        };
    }

    public static LootRulesBook? Reduce(LootDecisionRevised revised, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions.Select(decision => decision.Id == revised.Decision.Id ? revised.Decision : decision)],
        // A member who turns out to have won did not step aside.
        Yields = [.. (current.Yields ?? []).Where(row => row != new LootYield(revised.Decision.Id, revised.Decision.Award.Winner))],
    };

    // The import already set the rules version, so a rule never changes which MS+1 counter an award belongs to.
    public static LootRulesBook? Reduce(LootAwardsClassified classified, LootRulesBook? current)
    {
        if (current is null) return null;
        var ids = classified.DecisionIds.ToHashSet();
        return current with
        {
            Decisions = [.. current.Decisions.Select(decision => decision.Source is not null && ids.Contains(decision.Id)
                ? decision with { Award = decision.Award with { Clause = classified.Clause } } : decision)],
        };
    }

    public static LootRulesBook? Reduce(LootDecisionVoided voided, LootRulesBook? current) => current is null ? null : current with
    {
        Decisions = [.. current.Decisions.Where(decision => decision.Id != voided.DecisionId)],
        Yields = [.. (current.Yields ?? []).Where(row => row.DecisionId != voided.DecisionId)],
    };

    public static LootRulesBook? Reduce(LootClaimYielded yielded, LootRulesBook? current)
    {
        // The award can be voided or won by this member between the check and the append.
        var noted = new LootYield(yielded.DecisionId, yielded.MemberId);
        return current is null || (current.Yields ?? []).Contains(noted) ||
            !current.Decisions.Any(decision => decision.Id == noted.DecisionId && decision.Award.Winner != noted.MemberId)
            ? current : current with { Yields = [.. current.Yields ?? [], noted] };
    }

    public static LootRulesBook? Reduce(LootClaimYieldWithdrawn withdrawn, LootRulesBook? current) => current is null ? null : current with
    {
        Yields = [.. (current.Yields ?? []).Where(row => row != new LootYield(withdrawn.DecisionId, withdrawn.MemberId))],
    };

    public static LootRulesBook? Reduce(WorkspaceDeleted deleted, LootRulesBook? current) => null;
}
