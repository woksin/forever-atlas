using Cratis.Chronicle.Events;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Decisions.WithdrawingYield;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record WithdrawLootClaimYield(WorkspaceId WorkspaceId, LootDecisionId DecisionId, GroupMemberId MemberId) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LootClaimYieldWithdrawn, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.YieldsFor(DecisionId).Contains(MemberId) is not true)
            return ValidationResult.Error("This member is no longer noted.", [nameof(MemberId)]);
        return new LootClaimYieldWithdrawn(WorkspaceId, DecisionId, MemberId);
    }
}

public class WithdrawLootClaimYieldValidator : CommandValidator<WithdrawLootClaimYield>
{
    public WithdrawLootClaimYieldValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionId).NotNull().NotEqual(new LootDecisionId(Guid.Empty));
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
    }
}

/// <summary>The note that a member stepped aside was a mistake and was taken back.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-claim-yield-withdrawn")]
public record LootClaimYieldWithdrawn(WorkspaceId WorkspaceId, LootDecisionId DecisionId, GroupMemberId MemberId);
