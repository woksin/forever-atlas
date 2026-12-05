using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Reservations.Reserve;

/// <summary>
/// Sets how many units of an item the workspace keeps back, and what they are earmarked for.
/// A quantity of zero with no earmark clears the reserve.
/// </summary>
[Command]
public record SetItemReserve(WorkspaceId WorkspaceId, int ItemId, int Quantity, string? Earmark) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : ItemReserveId.For(WorkspaceId, ItemId);

    public IEnumerable<ItemReserveSet> Handle(ItemReserve? current)
    {
        var earmark = Earmark?.Trim() ?? string.Empty;
        var unchanged = current is null
            ? Quantity == 0 && earmark.Length == 0
            : current.Quantity == Quantity && current.Earmark == earmark;
        return unchanged ? [] : [new(WorkspaceId, ItemId, Quantity, earmark)];
    }
}

public class SetItemReserveValidator : CommandValidator<SetItemReserve>
{
    public SetItemReserveValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.Quantity).InclusiveBetween(0, 1_000_000);
        RuleFor(command => command.Earmark).MaximumLength(120);
    }
}

[EventType("item-reserve-set")]
public record ItemReserveSet(WorkspaceId WorkspaceId, int ItemId, int Quantity, string Earmark);
