using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.MailRouting.Updating;

/// <summary>
/// Replaces what the player entered for one routing rule. The rule keeps its identity, its workspace and the
/// time it was added, so its place among rules of the same priority does not change.
/// </summary>
[Command]
public record UpdateMailRoutingRule(
    MailRoutingRuleId RuleId,
    MailRoutingRuleName? Name,
    MailRoutingMatch Match,
    ItemKey[]? ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    MailRoutingKeepOnSource KeepOnSource,
    MailRoutingPriority Priority) : IMailRoutingRuleInput
{
    public MailRoutingKeepOnSource KeepOnSource { get; init; } = KeepOnSource ?? new(0);
    public MailRoutingPriority Priority { get; init; } = Priority ?? new(0);

    int[]? IMailRoutingRuleInput.ItemIds => ItemIds?.Select(id => id?.Value ?? 0).ToArray();

    public async Task<Result<IEnumerable<MailRoutingRuleUpdated>, ValidationResult>> Handle(
        MailRoutingRule? rule, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (rule is null)
        {
            return ValidationResult.Error("The routing rule does not exist.", [nameof(RuleId)]);
        }

        if (await this.CheckWorkspace(rule.WorkspaceId, pipeline, cancellationToken) is { } problem) return problem;

        var update = new MailRoutingRuleUpdated(this.NameOf(), Match, this.ItemIdsOf(), this.PlanIdOf(), DestinationId, KeepOnSource.Value, Priority.Value);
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
[OwnedBy(EventOwnership.ViaSource)]
[EventType("mail-routing-rule-updated")]
public record MailRoutingRuleUpdated(
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority);
