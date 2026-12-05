using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Workshop.Production;

namespace ForeverAtlas.Inventory.MailRouting.Updating;

/// <summary>
/// Replaces what the player entered for one routing rule. The rule keeps its identity, its workspace and the
/// time it was added, so its place among rules of the same priority does not change.
/// </summary>
[Command]
public record UpdateMailRoutingRule(
    MailRoutingRuleId RuleId,
    string? Name,
    MailRoutingMatch Match,
    int[]? ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority) : IMailRoutingRuleInput
{
    public async Task<Result<IEnumerable<MailRoutingRuleUpdated>, ValidationResult>> Handle(MailRoutingRule? rule, IDecisionReads reads)
    {
        if (rule is null)
        {
            return ValidationResult.Error("The routing rule does not exist.", [nameof(RuleId)]);
        }

        if (await this.CheckWorkspace(rule.WorkspaceId, reads) is { } problem) return problem;

        var update = new MailRoutingRuleUpdated(this.NameOf(), Match, this.ItemIdsOf(), this.PlanIdOf(), DestinationId, KeepOnSource, Priority);
        return Result<IEnumerable<MailRoutingRuleUpdated>, ValidationResult>.Success(Unchanged(rule, update) ? [] : [update]);
    }

    static bool Unchanged(MailRoutingRule rule, MailRoutingRuleUpdated update) =>
        rule.Name == update.Name && rule.Match == update.Match && rule.ItemIds.SequenceEqual(update.ItemIds) &&
        rule.PlanId == update.PlanId && rule.DestinationId == update.DestinationId &&
        rule.KeepOnSource == update.KeepOnSource && rule.Priority == update.Priority;
}

public class UpdateMailRoutingRuleValidator : CommandValidator<UpdateMailRoutingRule>
{
    public UpdateMailRoutingRuleValidator()
    {
        RuleFor(command => command.RuleId).NotNull().NotEqual(MailRoutingRuleId.NotSet);
        this.RequireRuleInput();
    }
}

/// <summary>
/// A player changed a routing rule. The event carries the whole rule as entered, not a difference.
/// </summary>
[EventType("mail-routing-rule-updated")]
public record MailRoutingRuleUpdated(
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority);
