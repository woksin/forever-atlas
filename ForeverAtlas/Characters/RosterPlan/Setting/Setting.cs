using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.RosterPlan.Setting;

[Command]
public record SetRosterPlan(WorkspaceId WorkspaceId, CharacterId CharacterId, RosterPlan Plan) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<RosterPlanSet>, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterRosterPlan? current)
    {
        if (!RosterPlan.CanEdit(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error(RosterPlan.CharacterUnavailable, [nameof(CharacterId)]);

        var plan = Plan.Canonical();
        return Result<IEnumerable<RosterPlanSet>, ValidationResult>.Success(plan.SameAs(current?.Plan) ? [] : [new(WorkspaceId, plan)]);
    }
}

public class SetRosterPlanValidator : CommandValidator<SetRosterPlan>
{
    public SetRosterPlanValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Plan).Must(RosterPlan.IsValid)
            .WithMessage("Choose listed roles and enter each skill only once, up to 16 skills per group and 96 characters per name.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("roster-plan-set")]
public record RosterPlanSet(WorkspaceId WorkspaceId, RosterPlan Plan);
