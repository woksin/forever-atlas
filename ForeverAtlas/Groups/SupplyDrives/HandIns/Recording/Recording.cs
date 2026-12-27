using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record HandInSupply(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, SupplyEntryId EntryId, GroupMemberId MemberId, int Amount) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    // GroupMembersCommandScope holds the member lock until commit, so the member cannot be forgotten in between.
    public Task<Result<SupplyHandedIn[], ValidationResult>> Handle(WorkspaceContents? workspace, SupplyDriveBook? book, GroupMembersStore members,
        TimeProvider clock, ICommandContextAccessor context)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal)
            return Task.FromResult<Result<SupplyHandedIn[], ValidationResult>>(refusal);
        return GroupMembersCommandScope.Decide(context.Current, workspace, () => SupplyDriveInput.Record(book!, drive,
            new(EntryId, NeedId, MemberId, SupplyEntryKind.HandIn, Amount, false), members, clock,
            new SupplyHandedIn(WorkspaceId, DriveId, NeedId, EntryId, MemberId, Amount)));
    }
}

public class HandInSupplyValidator : CommandValidator<HandInSupply>
{
    public HandInSupplyValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.NeedId).NotNull().NotEqual(SupplyNeedId.NotSet);
        RuleFor(command => command.EntryId).NotNull().NotEqual(SupplyEntryId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
        RuleFor(command => command.Amount).Must(SupplyDriveInput.ValidAmount);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-handed-in")]
public record SupplyHandedIn(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, SupplyEntryId EntryId, GroupMemberId MemberId, int Amount);
