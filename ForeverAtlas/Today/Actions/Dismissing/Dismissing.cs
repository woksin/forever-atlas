using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Dismissing;

/// <summary>
/// Dismisses an activity: it is not suggested again until it is restored.
/// </summary>
[Command]
public record DismissActivity(WorkspaceId WorkspaceId, ActivityKey? ActivityKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivityDismissed Handle() => new(WorkspaceId, ActivityKey!.Value);
}

public class DismissActivityValidator : CommandValidator<DismissActivity>
{
    public DismissActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(DismissActivity.ActivityKey)).WithName("Activity Key");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-dismissed")]
public record ActivityDismissed(WorkspaceId WorkspaceId, string ActivityKey);
