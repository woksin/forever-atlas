using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Reservations.Reserve;

/// <summary>
/// Sets how many units of an item the workspace keeps back, and what they are earmarked for.
/// A quantity of zero with no earmark clears the reserve.
/// </summary>
[Command]
public record SetItemReserve(WorkspaceId WorkspaceId, ItemKey ItemId, ItemReserveQuantity Quantity, ReserveEarmark? Earmark) : ICanProvideEventSourceId
{
    public ItemReserveQuantity Quantity { get; init; } = Quantity ?? new(0);

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : ItemReserveId.For(WorkspaceId, ItemId?.Value ?? 0);

    public IEnumerable<ItemReserveSet> Handle(ItemReserve? current)
    {
        var earmark = Earmark?.Value.Trim() ?? string.Empty;
        var unchanged = current is null
            ? Quantity.Value == 0 && earmark.Length == 0
            : current.Quantity == Quantity.Value && current.Earmark == earmark;
        return unchanged ? [] : [new(WorkspaceId, ItemId?.Value ?? 0, Quantity.Value, earmark)];
    }
}

public class SetItemReserveValidator : CommandValidator<SetItemReserve>
{
    public SetItemReserveValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => (command.ItemId == null ? (int?)null : command.ItemId.Value) ?? 0)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetItemReserve.ItemId));
        RuleFor(command => command.Quantity == null ? 0 : command.Quantity.Value)
            .InclusiveBetween(0, 1_000_000)
            .OverridePropertyName(nameof(SetItemReserve.Quantity));
        RuleFor(command => command.Earmark == null ? null : command.Earmark.Value)
            .MaximumLength(120)
            .OverridePropertyName(nameof(SetItemReserve.Earmark));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("item-reserve-set")]
public record ItemReserveSet(WorkspaceId WorkspaceId, int ItemId, int Quantity, string Earmark);
