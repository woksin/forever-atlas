using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Goals.Gold.Committed;

/// <summary>An estimated range in whole copper. A missing high end means the remaining cost is unknown.</summary>
public record GoldCopperRange(decimal Low, decimal? High)
{
    internal static GoldCopperRange Exactly(decimal amount) => new(amount, amount);
}

public record GoldClaimEvidence(string Source, DateTimeOffset? At);

public record GoldClaim(
    string Id, string Source, string? Name, CharacterId? CharacterId, int? ItemId, GoldGoalId? GoalId,
    GoldCopperRange? Amount, GoldClaimEvidence[] Evidence)
{
    /// <summary>The extra amount charged after shared floors have been applied; null means unpriced.</summary>
    public GoldCopperRange? Counted { get; init; } = Amount;

    internal MarketKey? FundingMarket { get; init; }
}

public record GoldCommitmentPosition(
    decimal? ObservedCopper, DateTimeOffset? OldestGoldAt, int UnknownBalances,
    GoldCopperRange Counted, GoldCopperRange Overlap, GoldCopperRange? Free, GoldCopperRange? OverCommitted, int UnpricedClaims);

public record GoldCommitmentCharacter(
    CharacterId Id, string Name, DateTimeOffset? GoldAt, SectionCompleteness Completeness, GoldCommitmentPosition Position);

/// <summary>Workspace account and character positions from stored observations and plans, not a transfer or spending decision.</summary>
[ReadModel]
public record GoldCommitment(
    WorkspaceId WorkspaceId, bool IsDemo, DateTimeOffset EvaluatedAt, GoldCommitmentPosition Account,
    GoldCommitmentCharacter[] Characters, GoldClaim[] Claims)
{
    public static async Task<GoldCommitment?> CommittedGoldInWorkspace(
        WorkspaceId workspaceId, IReadModels models, IItemPriceLookup prices, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;

        var now = clock.GetUtcNow();
        var inputs = await MailPlanInputs.Load(workspaceId, models);
        var roster = inputs.Characters.Where(character => character.RetiredAt is null && character.IsDemo == workspace.IsDemo)
            .OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(character => character.Id.Value).ToArray();
        var byId = roster.ToDictionary(character => character.Id);
        var book = await models.GetInstanceById<GoldGoalBook>(workspaceId.Value);
        var goals = book is { IsDeleted: false } ? book.Goals : [];
        var floors = CommitmentPositions.Floors(roster, goals);
        var purchases = new PurchaseClaims(workspace, prices, now);
        var restock = await purchases.ReadRestock(inputs.RestockProfiles, byId);
        var relists = await RelistClaims.Read(workspaceId, roster, models, now);
        var plans = await OpportunityPlans.Read(workspaceId, models);
        GoldClaim[] claims = [.. floors, .. restock, .. purchases.Crafts(inputs.Plans, byId),
            .. GoldClaimSources.Postage(inputs with { Characters = roster }, byId, now), .. relists, .. OpportunityBudgets(plans, now)];
        var byOwner = claims.ToLookup(claim => claim.CharacterId);
        return new(workspaceId, workspace.IsDemo, now, CommitmentPositions.For(roster, claims, now),
            [.. roster.Select(character => CharacterPosition(character, byOwner[character.Id], now))], claims);
    }

    static IEnumerable<GoldClaim> OpportunityBudgets(IEnumerable<OpportunityPlans> plans, DateTimeOffset now) => plans
        .Where(plan => plan.GoldBudgetCopper > 0 && plan.HasActiveAllocations(now)).Select(plan => new GoldClaim(
            $"opportunity:{plan.Id.Value:D}", "opportunityPlan", plan.Scenario.Strategy, null, null, null,
            GoldCopperRange.Exactly(plan.GoldBudgetCopper), [new("opportunityPlanAdopted", plan.AdoptedAt)])
        { FundingMarket = plan.Scenario.MarketKey });

    static GoldCommitmentCharacter CharacterPosition(CharacterDetail character, IEnumerable<GoldClaim> claims, DateTimeOffset now) =>
        new(character.Id, character.Name.Value, character.Currency?.ObservedAt, character.Currency?.Completeness ?? SectionCompleteness.Unknown,
            CommitmentPositions.For([character], claims, now));
}
