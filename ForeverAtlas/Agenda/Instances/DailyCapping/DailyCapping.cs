using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Instances.DailyCapping;

/// <summary>Sets the player's unverified daily instance-entry cap for comparison.</summary>
[Command]
public record SetInstanceEntryDailyCap(WorkspaceId WorkspaceId, DailyInstanceEntryCap EntriesPerDay) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && WorkspaceId != WorkspaceId.NotSet
        ? InstanceTrackerId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public InstanceEntryDailyCapSet Handle() => new(WorkspaceId, EntriesPerDay.Value);
}

public class SetInstanceEntryDailyCapValidator : CommandValidator<SetInstanceEntryDailyCap>
{
    public SetInstanceEntryDailyCapValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntriesPerDay == null ? 0 : command.EntriesPerDay.Value)
            .InclusiveBetween(1, 100)
            .OverridePropertyName(nameof(SetInstanceEntryDailyCap.EntriesPerDay));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("instance-entry-daily-cap-set")]
public record InstanceEntryDailyCapSet(WorkspaceId WorkspaceId, int EntriesPerDay);
