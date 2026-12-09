using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Snoozing;

/// <summary>
/// Snoozes an activity until a moment the player chose. It comes back by itself after that.
/// </summary>
[Command]
public record SnoozeActivity(WorkspaceId WorkspaceId, ActivityKey? ActivityKey, DateTimeOffset Until) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivitySnoozed Handle() => new(WorkspaceId, ActivityKey!.Value, Until.ToUniversalTime());
}

public class SnoozeActivityValidator : CommandValidator<SnoozeActivity>
{
    public SnoozeActivityValidator(TimeProvider clock)
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(SnoozeActivity.ActivityKey)).WithName("Activity Key");
        RuleFor(command => command.Until).Must(until => until > clock.GetUtcNow()).WithMessage("The snooze has to end in the future.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-snoozed")]
public record ActivitySnoozed(WorkspaceId WorkspaceId, string ActivityKey, DateTimeOffset Until);
