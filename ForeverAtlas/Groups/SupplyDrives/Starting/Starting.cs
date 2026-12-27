using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.SupplyDrives.Starting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record StartSupplyDrive(WorkspaceId WorkspaceId, SupplyDriveId DriveId, string Name, string Date) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<SupplyDriveStarted[], ValidationResult> Handle(WorkspaceContents? workspace, SupplyDriveBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        var name = Name.Trim();
        if (book?.Drives.FirstOrDefault(drive => drive.Id == DriveId) is { } started)
            return started.Name == name && started.Date == Date ? Array.Empty<SupplyDriveStarted>() : SupplyDriveInput.UsedId(nameof(DriveId));
        if (book?.Drives.Length >= SupplyDriveInput.MaxDrives)
            return ValidationResult.Error("This workspace has reached its supply drive limit.", [nameof(WorkspaceId)]);
        return new[] { new SupplyDriveStarted(WorkspaceId, DriveId, name, Date) };
    }
}

public class StartSupplyDriveValidator : CommandValidator<StartSupplyDrive>
{
    public StartSupplyDriveValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DriveId).NotNull().NotEqual(SupplyDriveId.NotSet);
        RuleFor(command => command.Name).Must(SupplyDriveInput.ValidName);
        RuleFor(command => command.Date).Must(SupplyDriveInput.ValidDate);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("supply-drive-started")]
public record SupplyDriveStarted(WorkspaceId WorkspaceId, SupplyDriveId DriveId, string Name, string Date);
