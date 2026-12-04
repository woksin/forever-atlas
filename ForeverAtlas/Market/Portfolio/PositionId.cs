using System.Globalization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Portfolio;

/// <summary>
/// Identity of one position: a workspace's holding of one item in one market scope. The stream of its manual trades.
/// </summary>
public record PositionId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly PositionId NotSet = new(Guid.Empty);

    public static PositionId For(WorkspaceId workspaceId, MarketKey marketKey, int itemId) =>
        new(MarketIdentifier.For("position", workspaceId.Value.ToString("N"), marketKey.Value, itemId.ToString(CultureInfo.InvariantCulture)));

    public static implicit operator PositionId(Guid value) => new(value);
}
