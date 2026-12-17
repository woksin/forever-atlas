using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.DropAttempts.Defining;

/// <summary>
/// Starts hunting an item. The drop chance is the player's own estimate or unknown; Atlas ships no drop rates.
/// </summary>
[Command]
public record DefineDropTarget(
    WorkspaceId WorkspaceId,
    ItemKey? ItemId,
    DropTargetName Name,
    AttemptBasis Basis,
    DropTargetInstanceName? InstanceName,
    FarmRouteId? RouteId,
    PlaceZone? Area,
    DropChanceEstimate? EstimatedChance,
    DateTimeOffset? CountFrom)
{
    // The event is addressed explicitly: the command names a workspace, not the new target.
    public (DropTargetId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] DropTargetId id) =>
        (id, [new(id, new DropTargetDefined(WorkspaceId, ItemId?.Value ?? 0, Name.Value.Trim(), Basis,
            Basis == AttemptBasis.InstanceEntry ? InstanceName!.Value.Trim() : null,
            Basis == AttemptBasis.FarmSession ? RouteId : null,
            Basis == AttemptBasis.FarmSession && RouteId is null ? Area!.Value.Trim() : null,
            EstimatedChance?.Value, CountFrom))]);
}

public class DefineDropTargetValidator : CommandValidator<DefineDropTarget>
{
    public DefineDropTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => (command.ItemId == null ? (int?)null : command.ItemId.Value) ?? 0)
            .GreaterThan(0)
            .OverridePropertyName(nameof(DefineDropTarget.ItemId));
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(DropTargetLimits.MaxTextLength)
            .OverridePropertyName(nameof(DefineDropTarget.Name));
        RuleFor(command => command.Basis).IsInEnum();
        RuleFor(command => command.InstanceName == null ? null : command.InstanceName.Value)
            .NotEmpty().MaximumLength(DropTargetLimits.MaxTextLength)
            .OverridePropertyName(nameof(DefineDropTarget.InstanceName))
            .When(command => command.Basis == AttemptBasis.InstanceEntry)
            .WithMessage("Name the instance whose entries count as attempts.");
        RuleFor(command => command)
            .Must(command => (command.RouteId is null) != string.IsNullOrWhiteSpace(command.Area?.Value))
            .When(command => command.Basis == AttemptBasis.FarmSession)
            .WithMessage("Choose either a route or an area whose farm sessions count as attempts.");
        RuleFor<FarmRouteId?>(command => command.RouteId)
            .Must(routeId => routeId is null || FarmRouteCatalog.Find(routeId) is not null)
            .WithMessage("The route is not in the catalog.");
        RuleFor(command => command.Area == null ? null : command.Area.Value)
            .MaximumLength(DropTargetLimits.MaxTextLength)
            .OverridePropertyName(nameof(DefineDropTarget.Area));
        RuleFor<DropChanceEstimate?>(command => command.EstimatedChance).Must(chance => DropChance.IsValid(chance?.Value))
            .WithMessage("Your estimate must be above 0% and at most 100%.");
    }
}

/// <summary>
/// A player chose an item to hunt. The estimated chance is theirs; null means unknown.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("drop-target-defined")]
public record DropTargetDefined(
    WorkspaceId WorkspaceId,
    int ItemId,
    string Name,
    AttemptBasis Basis,
    string? InstanceName,
    FarmRouteId? RouteId,
    string? Area,
    double? EstimatedChance,
    DateTimeOffset? CountFrom);
