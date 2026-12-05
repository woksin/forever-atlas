using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Adjusting;

[Command]
public record SetActivityDuration(WorkspaceId WorkspaceId, string ActivityKey, int? Minutes) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivityDurationSet Handle() => new(WorkspaceId, ActivityKey, Minutes);
}

public class SetActivityDurationValidator : CommandValidator<SetActivityDuration>
{
    public SetActivityDurationValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
        RuleFor(command => command.Minutes).InclusiveBetween(1, 480);
    }
}

[EventType("activity-duration-set")]
public record ActivityDurationSet(WorkspaceId WorkspaceId, string ActivityKey, int? Minutes);
