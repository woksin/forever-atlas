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

namespace ForeverAtlas.Groups.LootRules.Decisions.Revising;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReviseLootDecision(WorkspaceId WorkspaceId, LootDecisionId DecisionId, LootRaidId RaidId, LootAward Award,
    [property: NotAudited] string RaidLabel, [property: NotAudited] string Reason) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(ReviseLootDecision);

    public Result<(LootDecisionRevised Fact, WritePrivateLootNote Operation), ValidationResult> Handle(
        WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.Decisions.FirstOrDefault(decision => decision.Id == DecisionId) is not { } previous) return LootRulesInput.MissingDecision();
        if (previous.Source is not null) return ValidationResult.Error("Imported awards can be voided but not revised.", [nameof(DecisionId)]);
        if (LootDecisionInput.Check(book, Award, clock, out var rules) is { } refusal) return refusal;
        if (!LootRulesPrivate.KnownMembers(members, WorkspaceId, Award.Candidates.Except(previous.Award.Candidates)))
            return ValidationResult.Error("Choose candidates from this workspace.", [nameof(Award)]);
        var revised = new LootDecision(DecisionId, rules!.Id, RaidId, Guid.NewGuid(), Award);
        return (new LootDecisionRevised(WorkspaceId, previous.EditId, revised),
            new WritePrivateLootNote(WorkspaceId, DecisionId, revised.EditId, RaidLabel.Trim(), Reason.Trim(), [.. book.Decisions.Select(entry => entry.EditId)]));
    }
}

public class ReviseLootDecisionValidator : CommandValidator<ReviseLootDecision>
{
    public ReviseLootDecisionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionId).NotNull().NotEqual(new LootDecisionId(Guid.Empty));
        RuleFor(command => command.RaidId).NotNull().NotEqual(new LootRaidId(Guid.Empty));
        RuleFor(command => command.Award).Must(LootDecisionInput.ValidAward);
        RuleFor(command => command.RaidLabel).Must(LootDecisionInput.ValidRaidLabel);
        RuleFor(command => command.Reason).Must(LootDecisionInput.ValidReason);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-decision-revised")]
public record LootDecisionRevised(WorkspaceId WorkspaceId, Guid PreviousEditId, LootDecision Decision);
