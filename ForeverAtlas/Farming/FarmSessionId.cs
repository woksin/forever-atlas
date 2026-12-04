using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming;

public record FarmSessionId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<FarmSessionId>
{
    public static readonly FarmSessionId NotSet = new(Guid.Empty);

    public static FarmSessionId New() => new(Guid.NewGuid());

    /// <summary>
    /// Stable identity for a session reported by a source, so the same report is recorded once.
    /// </summary>
    /// <param name="workspaceId">Workspace the session belongs to.</param>
    /// <param name="source">Who reported the session.</param>
    /// <param name="sourceSessionKey">The source's own key for the session.</param>
    /// <returns>The same identity for the same report.</returns>
    public static FarmSessionId For(WorkspaceId workspaceId, FarmSessionSource source, string sourceSessionKey) =>
        new(ObservationIdentifier.For("farm-session", workspaceId, source.ToString(), sourceSessionKey));

    public static implicit operator FarmSessionId(Guid value) => new(value);
}
