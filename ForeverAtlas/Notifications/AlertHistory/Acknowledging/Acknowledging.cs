using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Notifications.AlertHistory.Acknowledging;

[Command]
public record AcknowledgeAlert(WorkspaceId WorkspaceId, AlertId AlertId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => AlertId is null ? EventSourceId.Unspecified : AlertId;

    public Result<IEnumerable<AlertAcknowledged>, ValidationResult> Handle(
        FiredAlert? alert, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || alert is null || alert.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a recorded alert in this workspace.", [nameof(AlertId)]);
        }

        return Result<IEnumerable<AlertAcknowledged>, ValidationResult>.Success(alert.AcknowledgedAt is null ? [new()] : []);
    }
}

public class AcknowledgeAlertValidator : CommandValidator<AcknowledgeAlert>
{
    public AcknowledgeAlertValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AlertId).NotNull().NotEqual(AlertId.NotSet);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("browser-alert-acknowledged")]
public record AlertAcknowledged;
