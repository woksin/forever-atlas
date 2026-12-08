using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.MailRouting;

/// <summary>
/// What the player enters for a routing rule, whether adding or editing it.
/// </summary>
public interface IMailRoutingRuleInput
{
    MailRoutingRuleName? Name { get; }
    MailRoutingMatch Match { get; }
    int[]? ItemIds { get; }
    PlanId? PlanId { get; }
    CharacterId DestinationId { get; }
    MailRoutingKeepOnSource KeepOnSource { get; }
    MailRoutingPriority Priority { get; }
}

static class MailRoutingRuleInputs
{
    internal static string NameOf(this IMailRoutingRuleInput input) => input.Name?.Value.Trim() ?? string.Empty;

    /// <summary>The entered ids, distinct and ordered. Empty for a plan rule, which follows the plan instead.</summary>
    internal static int[] ItemIdsOf(this IMailRoutingRuleInput input) =>
        input.Match == MailRoutingMatch.SavedPlanInputs ? [] : [.. (input.ItemIds ?? []).Distinct().Order()];

    internal static PlanId? PlanIdOf(this IMailRoutingRuleInput input) =>
        input.Match == MailRoutingMatch.SavedPlanInputs ? input.PlanId : null;

    internal static async Task<ValidationResult?> CheckWorkspace(
        this IMailRoutingRuleInput input, WorkspaceId workspaceId, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        // The original explicit membership read was required for every rule, before checking for a plan.
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        if (!await new CheckWorkspaceCharacterMembership(workspaceId, input.DestinationId).IsMember(pipeline, cancellationToken))
            return ValidationResult.Error("Character not found in this workspace.", [nameof(IMailRoutingRuleInput.DestinationId)]);
        if (input.PlanIdOf() is { } planId && !await new CheckWorkshopPlanLink(planId, workspaceId).IsAllowed(pipeline, cancellationToken))
            return ValidationResult.Error("Plan not found in this workspace.", [nameof(IMailRoutingRuleInput.PlanId)]);
        return null;
    }

    internal static void RequireRuleInput<TCommand>(this CommandValidator<TCommand> validator)
        where TCommand : IMailRoutingRuleInput
    {
        validator.RuleFor(command => command.Name == null ? null : command.Name.Value)
            .MaximumLength(MailRoutingLimits.MaxNameLength)
            .OverridePropertyName(nameof(IMailRoutingRuleInput.Name));
        validator.RuleFor(command => command.Match).IsInEnum();
        validator.RuleFor(command => command.ItemIds)
            .Must(ids => ids is { Length: 1 } && ids[0] > 0)
            .When(command => command.Match == MailRoutingMatch.Item)
            .WithMessage("Enter one item ID.");
        validator.RuleFor(command => command.ItemIds)
            .Must(ids => ids is { Length: >= 1 and <= MailRoutingLimits.MaxItemsPerRule } && ids.All(id => id > 0))
            .When(command => command.Match == MailRoutingMatch.ItemList)
            .WithMessage($"Enter 1 to {MailRoutingLimits.MaxItemsPerRule} item IDs.");
        validator.RuleFor<PlanId?>(command => command.PlanId)
            .Must(planId => planId is not null && planId.Value != Guid.Empty)
            .When(command => command.Match == MailRoutingMatch.SavedPlanInputs)
            .WithMessage("Choose the saved production plan whose reagents the rule routes.");
        validator.RuleFor(command => command.DestinationId).NotNull().NotEqual(CharacterId.NotSet)
            .WithMessage("Choose the character the items are mailed to.");
        validator.RuleFor(command => command.KeepOnSource == null ? 0 : command.KeepOnSource.Value)
            .InclusiveBetween(0, MailRoutingLimits.MaxKeepOnSource)
            .OverridePropertyName(nameof(IMailRoutingRuleInput.KeepOnSource));
        validator.RuleFor(command => command.Priority == null ? 0 : command.Priority.Value)
            .InclusiveBetween(0, MailRoutingLimits.MaxPriority)
            .OverridePropertyName(nameof(IMailRoutingRuleInput.Priority));
    }
}
