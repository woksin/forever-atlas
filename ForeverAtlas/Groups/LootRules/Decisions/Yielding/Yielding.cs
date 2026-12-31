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

namespace ForeverAtlas.Groups.LootRules.Decisions.Yielding;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record YieldLootClaim(WorkspaceId WorkspaceId, LootDecisionId DecisionId, GroupMemberId MemberId) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LootClaimYielded, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.Decisions.FirstOrDefault(decision => decision.Id == DecisionId) is not { } decision) return LootRulesInput.MissingDecision();
        if (decision.Award.Winner == MemberId) return ValidationResult.Error("The winner did not step aside for this item.", [nameof(MemberId)]);
        if (!LootRulesPrivate.KnownMembers(members, WorkspaceId, [MemberId]))
            return ValidationResult.Error("Choose a group member from this workspace.", [nameof(MemberId)]);
        var yielded = book.YieldsFor(DecisionId);
        if (yielded.Contains(MemberId)) return ValidationResult.Error("This member is already noted.", [nameof(MemberId)]);
        if (yielded.Length >= LootRulesInput.MaxYields) return ValidationResult.Error("No more members can be noted for this award.", [nameof(MemberId)]);
        return new LootClaimYielded(WorkspaceId, DecisionId, MemberId);
    }
}

public class YieldLootClaimValidator : CommandValidator<YieldLootClaim>
{
    public YieldLootClaimValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionId).NotNull().NotEqual(new LootDecisionId(Guid.Empty));
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
    }
}

/// <summary>A member let someone else have the item, although they had a claim to it themselves.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-claim-yielded")]
public record LootClaimYielded(WorkspaceId WorkspaceId, LootDecisionId DecisionId, GroupMemberId MemberId);
