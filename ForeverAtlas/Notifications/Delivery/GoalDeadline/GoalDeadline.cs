using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Notifications.Delivery.GoalDeadline;

public record GoalDeadlineLeadDays(int Value) : ConceptAs<int>(Value);

/// <summary>Sets how many days before a deadline the workspace should be alerted about open goals.</summary>
[Command]
public record SetGoalDeadlineLead(WorkspaceId WorkspaceId, GoalDeadlineLeadDays LeadDays) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GoalDeadlineLeadSet, ValidationResult> Handle(WorkspaceContents? workspace) =>
        workspace is { IsDeleted: false, IsDemo: false }
            ? new GoalDeadlineLeadSet(LeadDays.Value)
            : ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
}

public class SetGoalDeadlineLeadValidator : CommandValidator<SetGoalDeadlineLead>
{
    public SetGoalDeadlineLeadValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.LeadDays == null ? 0 : command.LeadDays.Value)
            .InclusiveBetween(1, 365)
            .OverridePropertyName(nameof(SetGoalDeadlineLead.LeadDays));
    }
}

/// <summary>The player changed the workspace lead time for upcoming goal deadlines.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("goal-deadline-lead-set")]
public record GoalDeadlineLeadSet(int LeadDays);

/// <summary>The workspace override, absent when the default three days applies.</summary>
[ReadModel]
public record GoalDeadlineLead(WorkspaceId Id, int LeadDays)
{
    public static ISubject<IEnumerable<GoalDeadlineLead>> GoalDeadlineLeadForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<GoalDeadlineLead>(lead => lead.Id == workspaceId);

    public static GoalDeadlineLead Reduce(GoalDeadlineLeadSet set, GoalDeadlineLead? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.LeadDays);

    public static GoalDeadlineLead? Reduce(WorkspaceDeleted deleted, GoalDeadlineLead? current) => null;
}
