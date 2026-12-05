using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Instances.Capping;

/// <summary>
/// Sets the player's unverified hourly instance-entry cap for comparison.
/// </summary>
[Command]
public record SetInstanceEntryCap(WorkspaceId WorkspaceId, int EntriesPerHour) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && WorkspaceId != WorkspaceId.NotSet
        ? InstanceTrackerId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public InstanceEntryCapSet Handle() => new(WorkspaceId, EntriesPerHour);
}

public class SetInstanceEntryCapValidator : CommandValidator<SetInstanceEntryCap>
{
    public SetInstanceEntryCapValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntriesPerHour).InclusiveBetween(1, 100);
    }
}

[EventType("instance-entry-cap-set")]
public record InstanceEntryCapSet(WorkspaceId WorkspaceId, int EntriesPerHour);
