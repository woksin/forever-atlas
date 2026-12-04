using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Reservations;

public record ItemReserveId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly ItemReserveId NotSet = new(Guid.Empty);

    public static ItemReserveId For(WorkspaceId workspaceId, int itemId) =>
        new(ObservationIdentifier.For("item-reserve", workspaceId, itemId.ToString(CultureInfo.InvariantCulture)));

    public static implicit operator ItemReserveId(Guid value) => new(value);
}
