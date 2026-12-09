using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Restoring;

/// <summary>
/// Brings a dismissed, snoozed or completed activity back into the suggestions. A bookmark is left as it is.
/// </summary>
[Command]
public record RestoreActivity(WorkspaceId WorkspaceId, ActivityKey? ActivityKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivityRestored Handle() => new(WorkspaceId, ActivityKey!.Value);
}

public class RestoreActivityValidator : CommandValidator<RestoreActivity>
{
    public RestoreActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(RestoreActivity.ActivityKey)).WithName("Activity Key");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-restored")]
public record ActivityRestored(WorkspaceId WorkspaceId, string ActivityKey);
