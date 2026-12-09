using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.AllTheThings;

public record AttAccountId(Guid Value) : EventSourceId<Guid>(Value)
{
    internal static AttAccountId For(WorkspaceId workspaceId, string alias) =>
        new(ObservationIdentifier.For("att-collection-account", workspaceId, alias.Trim()));
}
