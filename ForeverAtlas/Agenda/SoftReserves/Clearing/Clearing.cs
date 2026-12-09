using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.SoftReserves.Clearing;

[Command]
public record ClearSoftReserve(WorkspaceId WorkspaceId, [property: NotAudited] SoftReserveKey Key) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SoftReserveCleared[], ValidationResult> Handle(WorkspaceContents? workspace, SoftReserveBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (Key is null || !Key.IsValid())
            return ValidationResult.Error("Choose a saved soft reserve.", [nameof(Key)]);

        return book?.Find(Key) is { } entry ? new[] { new SoftReserveCleared(entry.Details.Key) } : Array.Empty<SoftReserveCleared>();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("soft-reserve-cleared")]
public record SoftReserveCleared(SoftReserveKey Key);
