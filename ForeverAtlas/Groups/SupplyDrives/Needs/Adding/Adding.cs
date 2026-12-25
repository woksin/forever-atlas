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

namespace ForeverAtlas.Groups.SupplyDrives.Needs.Adding;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AddSupplyNeed(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, int ItemId, int Amount) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyNeedAdded[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        if (drive.RemovedNeeds.Contains(NeedId) || drive.Needs.Contains(new(NeedId, ItemId, Amount))) return Array.Empty<SupplyNeedAdded>();
        if (book!.HasNeed(NeedId)) return SupplyDriveInput.UsedId(nameof(NeedId));
        if (drive.Closed) return SupplyDriveInput.Closed();
        if (drive.Needs.Length >= SupplyDriveInput.MaxNeeds)
            return ValidationResult.Error("This supply drive has reached its line limit.", [nameof(DriveId)]);
        if (drive.Needs.Any(need => need.ItemId == ItemId))
            return ValidationResult.Error("This item is already on the supply drive.", [nameof(ItemId)]);
        return new[] { new SupplyNeedAdded(WorkspaceId, DriveId, NeedId, ItemId, Amount) };
    }
}

public class AddSupplyNeedValidator : CommandValidator<AddSupplyNeed>
{
    public AddSupplyNeedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.NeedId).NotNull().NotEqual(SupplyNeedId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.Amount).Must(SupplyDriveInput.ValidAmount);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-need-added")]
public record SupplyNeedAdded(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, int ItemId, int Amount);
