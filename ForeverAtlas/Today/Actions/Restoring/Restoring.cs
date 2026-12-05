using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Restoring;

/// <summary>
/// Brings a dismissed, snoozed or completed activity back into the suggestions. A bookmark is left as it is.
/// </summary>
[Command]
public record RestoreActivity(WorkspaceId WorkspaceId, string ActivityKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivityRestored Handle() => new(WorkspaceId, ActivityKey);
}

public class RestoreActivityValidator : CommandValidator<RestoreActivity>
{
    public RestoreActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
    }
}

[EventType("activity-restored")]
public record ActivityRestored(WorkspaceId WorkspaceId, string ActivityKey);
