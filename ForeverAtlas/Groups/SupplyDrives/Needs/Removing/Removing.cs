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

namespace ForeverAtlas.Groups.SupplyDrives.Needs.Removing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RemoveSupplyNeed(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyNeedRemoved[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        if (drive.RemovedNeeds.Contains(NeedId)) return Array.Empty<SupplyNeedRemoved>();
        if (drive.Needs.All(need => need.Id != NeedId)) return SupplyDriveInput.MissingNeed();
        if (drive.Closed) return SupplyDriveInput.Closed();
        if (drive.Entries.Any(entry => entry.NeedId == NeedId && !entry.Withdrawn))
            return ValidationResult.Error("Withdraw the promises and hand-ins on this line first.", [nameof(NeedId)]);
        return new[] { new SupplyNeedRemoved(WorkspaceId, DriveId, NeedId) };
    }
}

public class RemoveSupplyNeedValidator : CommandValidator<RemoveSupplyNeed>
{
    public RemoveSupplyNeedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.NeedId).NotNull().NotEqual(SupplyNeedId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-need-removed")]
public record SupplyNeedRemoved(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId);
