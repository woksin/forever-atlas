using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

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

    [Unprotected("The workspace rule limit is advisory: concurrent additions may pass it by one. Workspace membership is checked by protected child commands.")]
    public async Task<Result<MailRoutingRuleRoom, ValidationResult>> Provide(
        IReadModels rm, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (await this.CheckWorkspace(WorkspaceId, pipeline, cancellationToken) is { } problem) return problem;

        var count = (await rm.Current<MailRoutingRule>(rule => rule.WorkspaceId == WorkspaceId)).Count;
        return count >= MailRoutingLimits.MaxRulesPerWorkspace
            ? ValidationResult.Error(
                $"A workspace holds at most {MailRoutingLimits.MaxRulesPerWorkspace} routing rules. Remove or edit one first.", [nameof(WorkspaceId)])
            : new MailRoutingRuleRoom(MailRoutingLimits.MaxRulesPerWorkspace - count);
    }

    // The event is addressed explicitly: the command names a workspace, not the new rule.
    public (MailRoutingRuleId, IEnumerable<EventForEventSourceId>) Handle(MailRoutingRuleRoom room, [GeneratedValue] MailRoutingRuleId id) =>
        (id, [new(id, new MailRoutingRuleDefined(WorkspaceId, this.NameOf(), Match, this.ItemIdsOf(), this.PlanIdOf(),
            DestinationId, KeepOnSource.Value, Priority.Value))]);
}

/// <summary>How many more rules the workspace may hold. Only provided when there is room for one.</summary>
public record MailRoutingRuleRoom(int Remaining);

public class DefineMailRoutingRuleValidator : CommandValidator<DefineMailRoutingRule>
{
    public DefineMailRoutingRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        this.RequireRuleInput();
    }
}

/// <summary>
/// A player chose where matching items should be mailed. Whether the destination and the plan still exist is
/// judged when the mail plan is read.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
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
