using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Instances.Capping;

/// <summary>
/// Sets the player's unverified hourly instance-entry cap for comparison.
/// </summary>
[Command]
public record SetInstanceEntryCap(WorkspaceId WorkspaceId, HourlyInstanceEntryCap EntriesPerHour) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && WorkspaceId != WorkspaceId.NotSet
        ? InstanceTrackerId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public InstanceEntryCapSet Handle() => new(WorkspaceId, EntriesPerHour.Value);
}

public class SetInstanceEntryCapValidator : CommandValidator<SetInstanceEntryCap>
{
    public SetInstanceEntryCapValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntriesPerHour == null ? 0 : command.EntriesPerHour.Value)
            .InclusiveBetween(1, 100)
            .OverridePropertyName(nameof(SetInstanceEntryCap.EntriesPerHour));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("instance-entry-cap-set")]
public record InstanceEntryCapSet(WorkspaceId WorkspaceId, int EntriesPerHour);
