using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Adjusting;

[Command]
public record SetActivityDuration(WorkspaceId WorkspaceId, ActivityKey? ActivityKey, ActivityDurationMinutes? Minutes) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivityDurationSet Handle() => new(WorkspaceId, ActivityKey!.Value, Minutes?.Value);
}

public class SetActivityDurationValidator : CommandValidator<SetActivityDuration>
{
    public SetActivityDurationValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(SetActivityDuration.ActivityKey)).WithName("Activity Key");
        RuleFor(command => command.Minutes == null ? (int?)null : command.Minutes.Value)
            .InclusiveBetween(1, 480)
            .OverridePropertyName(nameof(SetActivityDuration.Minutes));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-duration-set")]
public record ActivityDurationSet(WorkspaceId WorkspaceId, string ActivityKey, int? Minutes);
