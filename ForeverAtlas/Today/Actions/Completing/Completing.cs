using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions.Completing;

/// <summary>
/// Records that the player says an activity is done. This is the player's word, not an observed outcome; the
/// optional copper outcome is a manual figure. The occurrence names which instance was done, so the same
/// activity is suggested again when it next comes up.
/// </summary>
[Command]
public record CompleteActivity(WorkspaceId WorkspaceId, string ActivityKey, string OccurrenceKey, long? EnteredOutcomeCopper) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey);

    public ActivityCompleted Handle() => new(WorkspaceId, ActivityKey, OccurrenceKey ?? string.Empty, EnteredOutcomeCopper);
}

public class CompleteActivityValidator : CommandValidator<CompleteActivity>
{
    public CompleteActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey).NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength);
        RuleFor(command => command.OccurrenceKey).MaximumLength(ActivityStateId.MaximumKeyLength);
    }
}

[EventType("activity-completed")]
public record ActivityCompleted(WorkspaceId WorkspaceId, string ActivityKey, string OccurrenceKey, long? EnteredOutcomeCopper);
