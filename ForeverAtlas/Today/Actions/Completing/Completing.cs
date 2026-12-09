using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Actions.Completing;

/// <summary>
/// Records that the player says an activity is done. This is the player's word, not an observed outcome; the
/// optional copper outcome is a manual figure. The occurrence names which instance was done, so the same
/// activity is suggested again when it next comes up.
/// </summary>
[Command]
public record CompleteActivity(WorkspaceId WorkspaceId, ActivityKey? ActivityKey, ActivityOccurrenceKey? OccurrenceKey, Copper? EnteredOutcomeCopper) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ActivityStateId.SourceFor(WorkspaceId, ActivityKey?.Value);

    public ActivityCompleted Handle() => new(WorkspaceId, ActivityKey!.Value, OccurrenceKey?.Value ?? string.Empty, EnteredOutcomeCopper?.Value);
}

public class CompleteActivityValidator : CommandValidator<CompleteActivity>
{
    public CompleteActivityValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ActivityKey == null ? null : command.ActivityKey.Value)
            .NotEmpty().MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(CompleteActivity.ActivityKey)).WithName("Activity Key");
        RuleFor(command => command.OccurrenceKey == null ? null : command.OccurrenceKey.Value)
            .MaximumLength(ActivityStateId.MaximumKeyLength)
            .OverridePropertyName(nameof(CompleteActivity.OccurrenceKey)).WithName("Occurrence Key");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("activity-completed")]
public record ActivityCompleted(WorkspaceId WorkspaceId, string ActivityKey, string OccurrenceKey, long? EnteredOutcomeCopper);
