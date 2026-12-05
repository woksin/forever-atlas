using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.MailRouting.Defining;

/// <summary>
/// Adds a rule that routes matching items to one character by mail. Atlas ships no item categories or ids:
/// the player names the items, or points at the reagents of a saved production plan.
/// </summary>
/// <param name="ItemIds">One id for <see cref="MailRoutingMatch.Item"/>, the entered list for <see cref="MailRoutingMatch.ItemList"/>, otherwise empty.</param>
/// <param name="PlanId">The saved production plan for <see cref="MailRoutingMatch.SavedPlanInputs"/>, otherwise null.</param>
/// <param name="KeepOnSource">Units of each matched item every other character keeps for itself.</param>
/// <param name="Priority">When several rules match an item, the highest priority decides where it goes.</param>
[Command]
public record DefineMailRoutingRule(
    WorkspaceId WorkspaceId,
    string? Name,
    MailRoutingMatch Match,
    int[]? ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority)
{
    // The event is addressed explicitly: the command names a workspace, not the new rule.
    public (MailRoutingRuleId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] MailRoutingRuleId id) =>
        (id, [new(id, new MailRoutingRuleDefined(WorkspaceId, Name?.Trim() ?? string.Empty, Match,
            Match == MailRoutingMatch.SavedPlanInputs ? [] : [.. (ItemIds ?? []).Distinct().Order()],
            Match == MailRoutingMatch.SavedPlanInputs ? PlanId : null,
            DestinationId, KeepOnSource, Priority))]);
}

public class DefineMailRoutingRuleValidator : CommandValidator<DefineMailRoutingRule>
{
    public DefineMailRoutingRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Name).MaximumLength(MailRoutingLimits.MaxNameLength);
        RuleFor(command => command.Match).IsInEnum();
        RuleFor(command => command.ItemIds)
            .Must(ids => ids is { Length: 1 } && ids[0] > 0)
            .When(command => command.Match == MailRoutingMatch.Item)
            .WithMessage("Enter one item ID.");
        RuleFor(command => command.ItemIds)
            .Must(ids => ids is { Length: >= 1 and <= MailRoutingLimits.MaxItemsPerRule } && ids.All(id => id > 0))
            .When(command => command.Match == MailRoutingMatch.ItemList)
            .WithMessage($"Enter 1 to {MailRoutingLimits.MaxItemsPerRule} item IDs.");
        RuleFor(command => command.PlanId)
            .Must(planId => planId is not null && planId.Value != Guid.Empty)
            .When(command => command.Match == MailRoutingMatch.SavedPlanInputs)
            .WithMessage("Choose the saved production plan whose reagents the rule routes.");
        RuleFor(command => command.DestinationId).NotNull().NotEqual(CharacterId.NotSet)
            .WithMessage("Choose the character the items are mailed to.");
        RuleFor(command => command.KeepOnSource).InclusiveBetween(0, MailRoutingLimits.MaxKeepOnSource);
        RuleFor(command => command.Priority).InclusiveBetween(0, MailRoutingLimits.MaxPriority);
    }
}

/// <summary>
/// A player chose where matching items should be mailed. Whether the destination and the plan still exist is
/// judged when the mail plan is read.
/// </summary>
[EventType("mail-routing-rule-defined")]
public record MailRoutingRuleDefined(
    WorkspaceId WorkspaceId,
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority);
