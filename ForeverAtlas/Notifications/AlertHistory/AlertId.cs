using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Notifications.AlertHistory;

public record AlertId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly AlertId NotSet = new(Guid.Empty);

    internal static AlertId For(WorkspaceId workspaceId, string kind, AlertKey key) =>
        new(ObservationIdentifier.For("browser-alert", workspaceId, kind, key.Value));
}
