using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

public record CharacterId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly CharacterId NotSet = new(Guid.Empty);

    public static CharacterId New() => new(Guid.NewGuid());

    public static CharacterId For(WorkspaceId workspaceId, AccountAlias accountAlias, SourceCharacterKey key) =>
        new(ObservationIdentifier.For("character", workspaceId, accountAlias.Value, key.Value));

    public static implicit operator CharacterId(Guid value) => new(value);
}
