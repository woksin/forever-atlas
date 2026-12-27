using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.SupplyDrives.Closing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record CloseSupplyDrive(WorkspaceId WorkspaceId, SupplyDriveId DriveId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyDriveClosed[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        return drive.Closed ? Array.Empty<SupplyDriveClosed>() : new[] { new SupplyDriveClosed(WorkspaceId, DriveId) };
    }
}

public class CloseSupplyDriveValidator : CommandValidator<CloseSupplyDrive>
{
    public CloseSupplyDriveValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-drive-closed")]
public record SupplyDriveClosed(WorkspaceId WorkspaceId, SupplyDriveId DriveId);
