using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Dismissing;

/// <summary>
/// Dismisses an activity: it is not suggested again until it is restored.
/// </summary>
[Command]
public record DismissActivity(WorkspaceId WorkspaceId, string ActivityKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivityDismissed Handle() => new(WorkspaceId, ActivityKey);
}

public class DismissActivityValidator : CommandValidator<DismissActivity>
{
    public DismissActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
    }
}

[EventType("activity-dismissed")]
public record ActivityDismissed(WorkspaceId WorkspaceId, string ActivityKey);
