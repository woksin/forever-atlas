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

namespace ForeverAtlas.Groups.LootRules.Decisions.Recording;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RecordLootDecision(WorkspaceId WorkspaceId, LootRaidId RaidId, LootAward Award,
    [property: NotAudited] string RaidLabel, [property: NotAudited] string Reason) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(RecordLootDecision);

    public Result<(LootDecisionRecorded Fact, WritePrivateLootNote Operation), ValidationResult> Handle(
        WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.Decisions.Length >= LootRulesInput.MaxDecisions)
            return ValidationResult.Error("This workspace has reached its loot decision limit.", [nameof(WorkspaceId)]);
        if (LootDecisionInput.Check(book, Award, clock, out var rules) is { } refusal) return refusal;
        if (!LootRulesPrivate.KnownMembers(members, WorkspaceId, Award.Candidates))
            return ValidationResult.Error("Choose candidates from this workspace.", [nameof(Award)]);
        var decision = new LootDecision(new(Guid.NewGuid()), rules!.Id, RaidId, Guid.NewGuid(), Award);
        return (new LootDecisionRecorded(WorkspaceId, decision),
            new WritePrivateLootNote(WorkspaceId, decision.Id, decision.EditId, RaidLabel.Trim(), Reason.Trim(), [.. book!.Decisions.Select(entry => entry.EditId)]));
    }
}

public class RecordLootDecisionValidator : CommandValidator<RecordLootDecision>
{
    public RecordLootDecisionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.RaidId).NotNull().NotEqual(new LootRaidId(Guid.Empty));
        RuleFor(command => command.Award).Must(LootDecisionInput.ValidAward);
        RuleFor(command => command.RaidLabel).Must(LootDecisionInput.ValidRaidLabel);
        RuleFor(command => command.Reason).Must(LootDecisionInput.ValidReason);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-decision-recorded")]
public record LootDecisionRecorded(WorkspaceId WorkspaceId, LootDecision Decision);
