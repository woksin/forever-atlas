using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.DropAttempts.Defining;

/// <summary>
/// Starts hunting an item. The drop chance is the player's own estimate or unknown; Atlas ships no drop rates.
/// </summary>
[Command]
public record DefineDropTarget(
    WorkspaceId WorkspaceId,
    int ItemId,
    string Name,
    AttemptBasis Basis,
    string? InstanceName,
    FarmRouteId? RouteId,
    string? Area,
    double? EstimatedChance,
    DateTimeOffset? CountFrom)
{
    // The event is addressed explicitly: the command names a workspace, not the new target.
    public (DropTargetId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] DropTargetId id) =>
        (id, [new(id, new DropTargetDefined(WorkspaceId, ItemId, Name.Trim(), Basis,
            Basis == AttemptBasis.InstanceEntry ? InstanceName!.Trim() : null,
            Basis == AttemptBasis.FarmSession ? RouteId : null,
            Basis == AttemptBasis.FarmSession && RouteId is null ? Area!.Trim() : null,
            EstimatedChance, CountFrom))]);
}

public class DefineDropTargetValidator : CommandValidator<DefineDropTarget>
{
    public DefineDropTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(DropTargetLimits.MaxTextLength);
        RuleFor(command => command.Basis).IsInEnum();
        RuleFor(command => command.InstanceName).NotEmpty().MaximumLength(DropTargetLimits.MaxTextLength)
            .When(command => command.Basis == AttemptBasis.InstanceEntry)
            .WithMessage("Name the instance whose entries count as attempts.");
        RuleFor(command => command)
            .Must(command => (command.RouteId is null) != string.IsNullOrWhiteSpace(command.Area))
            .When(command => command.Basis == AttemptBasis.FarmSession)
            .WithMessage("Choose either a route or an area whose farm sessions count as attempts.");
        RuleFor(command => command.RouteId)
            .Must(routeId => routeId is null || FarmRouteCatalog.Find(routeId) is not null)
            .WithMessage("The route is not in the catalog.");
        RuleFor(command => command.Area).MaximumLength(DropTargetLimits.MaxTextLength);
        RuleFor(command => command.EstimatedChance).Must(DropChance.IsValid)
            .WithMessage("Your estimate must be above 0% and at most 100%.");
    }
}

/// <summary>
/// A player chose an item to hunt. The estimated chance is theirs; null means unknown.
/// </summary>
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
