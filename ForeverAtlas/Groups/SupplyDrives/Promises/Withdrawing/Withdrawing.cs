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

namespace ForeverAtlas.Groups.SupplyDrives.Promises.Withdrawing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record WithdrawSupplyPromise(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyEntryId EntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyPromiseWithdrawn[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        return SupplyDriveInput.Withdraw(drive, EntryId, SupplyEntryKind.Promise, new SupplyPromiseWithdrawn(WorkspaceId, DriveId, EntryId));
    }
}

public class WithdrawSupplyPromiseValidator : CommandValidator<WithdrawSupplyPromise>
{
    public WithdrawSupplyPromiseValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.EntryId).NotNull().NotEqual(SupplyEntryId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-promise-withdrawn")]
public record SupplyPromiseWithdrawn(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyEntryId EntryId);
