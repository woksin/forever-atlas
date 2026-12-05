using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Snoozing;

/// <summary>
/// Snoozes an activity until a moment the player chose. It comes back by itself after that.
/// </summary>
[Command]
public record SnoozeActivity(WorkspaceId WorkspaceId, string ActivityKey, DateTimeOffset Until) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivitySnoozed Handle() => new(WorkspaceId, ActivityKey, Until.ToUniversalTime());
}

public class SnoozeActivityValidator : CommandValidator<SnoozeActivity>
{
    public SnoozeActivityValidator(TimeProvider clock)
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
        RuleFor(command => command.Until).Must(until => until > clock.GetUtcNow()).WithMessage("The snooze has to end in the future.");
    }
}

[EventType("activity-snoozed")]
public record ActivitySnoozed(WorkspaceId WorkspaceId, string ActivityKey, DateTimeOffset Until);
