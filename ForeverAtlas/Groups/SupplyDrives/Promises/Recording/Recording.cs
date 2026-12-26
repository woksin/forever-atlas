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

namespace ForeverAtlas.Groups.SupplyDrives.Promises.Recording;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record PromiseSupply(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, SupplyEntryId EntryId, GroupMemberId MemberId, int Amount) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    // GroupMembersCommandScope holds the member lock until commit, so the member cannot be forgotten in between.
    public Task<Result<SupplyPromised[], ValidationResult>> Handle(WorkspaceContents? workspace, SupplyDriveBook? book, GroupMembersStore members,
        TimeProvider clock, ICommandContextAccessor context)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal)
            return Task.FromResult<Result<SupplyPromised[], ValidationResult>>(refusal);
        return GroupMembersCommandScope.Decide(context.Current, workspace, () => SupplyDriveInput.Record(book!, drive,
            new(EntryId, NeedId, MemberId, SupplyEntryKind.Promise, Amount, false), members, clock,
            new SupplyPromised(WorkspaceId, DriveId, NeedId, EntryId, MemberId, Amount)));
    }
}

public class PromiseSupplyValidator : CommandValidator<PromiseSupply>
{
    public PromiseSupplyValidator()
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
[EventType("supply-promised")]
public record SupplyPromised(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, SupplyEntryId EntryId, GroupMemberId MemberId, int Amount);
