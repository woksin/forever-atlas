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

namespace ForeverAtlas.Groups.SupplyDrives.HandIns.Voiding;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record VoidSupplyHandIn(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyEntryId EntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyHandInVoided[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        return SupplyDriveInput.Withdraw(drive, EntryId, SupplyEntryKind.HandIn, new SupplyHandInVoided(WorkspaceId, DriveId, EntryId));
    }
}

public class VoidSupplyHandInValidator : CommandValidator<VoidSupplyHandIn>
{
    public VoidSupplyHandInValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.EntryId).NotNull().NotEqual(SupplyEntryId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-hand-in-voided")]
public record SupplyHandInVoided(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyEntryId EntryId);
