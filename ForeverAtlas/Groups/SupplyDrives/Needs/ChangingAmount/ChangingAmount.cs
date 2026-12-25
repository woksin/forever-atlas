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

namespace ForeverAtlas.Groups.SupplyDrives.Needs.ChangingAmount;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ChangeSupplyNeedAmount(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, int Amount) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyNeedAmountChanged[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (SupplyDriveInput.Find(workspace, WorkspaceId, book, DriveId, out var drive) is { } refusal) return refusal;
        if (drive.Needs.FirstOrDefault(need => need.Id == NeedId) is not { } line) return SupplyDriveInput.MissingNeed();
        if (line.Amount == Amount) return Array.Empty<SupplyNeedAmountChanged>();
        return drive.Closed ? SupplyDriveInput.Closed() : new[] { new SupplyNeedAmountChanged(WorkspaceId, DriveId, NeedId, Amount) };
    }
}

public class ChangeSupplyNeedAmountValidator : CommandValidator<ChangeSupplyNeedAmount>
{
    public ChangeSupplyNeedAmountValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.NeedId).NotNull().NotEqual(SupplyNeedId.NotSet);
        RuleFor(command => command.Amount).Must(SupplyDriveInput.ValidAmount);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-need-amount-changed")]
public record SupplyNeedAmountChanged(WorkspaceId WorkspaceId, SupplyDriveId DriveId, SupplyNeedId NeedId, int Amount);
